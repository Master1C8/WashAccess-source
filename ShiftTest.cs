#if TEST_BUILD
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using com.gatordragongames.washnwalk.tools;
using Step=WalkNWashSceneState.DragonState;

public sealed partial class WashAccess
{
    float beganWash,nextReport,stalled,high,lastGain;
    bool changeAngle;
    float followUntil;
    Vector2 followStop;
    readonly StationTimer approach=new StationTimer();
    float highWaterMark,bestFoam;
    bool departed,registered,finalExitLogged;
    int station;
    int bucketStep;
    bool crossing;
    int around;
    bool done;
    bool tailApproach,onBack;
    float backSince;
    bool BackWash(List<Key> keys,Vector3 pos,Quaternion rot,bool rinse){
        if(!aboard&&onBack)tailApproach=onBack=false;
        if(!onBack&&aboard&&walker.HasMount&&walker.SurfacePosition.y>2.9f&&Mathf.Abs(pos.z)<.85f){
            onBack=true;backSince=Now;
            Debug.Log($"[shift] on back {pos} rinse={rinse}");
        }
        if(!onBack){
            if(!aboard&&!tailApproach){
                if(pos.z> -4.6f){
                    MoveTo(keys,new Vector2(-3.1f-pos.x,-5.6f-pos.z),rot);
                    return true;
                }
                tailApproach=true;
            }
            TryClimb(keys,rot);
            return true;
        }
        keys.Add(Key.LeftCtrl);
        if((itemLevel==8||itemLevel==11||itemLevel==14&&Now-beganWash>34)&&pos.z<1.3f){
            float center=itemLevel==14?-.22f:0;
            MoveTo(keys,new Vector2(center-pos.x,1.6f-pos.z),rot);
            if(walker.IsGrounded&&pos.z>.65f&&walker.LinearVelocity.magnitude<.3f&&Now>jumpAt){
                keys.Add(Key.Space);jumpAt=Now+.9f;
            }
        }else if(Now>backSince+5&&radarPoint.HasValue){
            var d=radarPoint.Value-pos;
            if(new Vector2(d.x,d.z).magnitude>1.0f&&d.y> -2.5f)MoveTo(keys,new Vector2(d.x,d.z),rot);
        }
        return false;
    }
    void MoveTo(List<Key> keys,Vector2 travel,Quaternion rot){
        var local=Quaternion.Inverse(Quaternion.Euler(0,rot.eulerAngles.y,0))*new Vector3(travel.x,0,travel.y).normalized;
        if(Mathf.Abs(local.z)>.42f)keys.Add(local.z>0?Key.W:Key.S);
        if(Mathf.Abs(local.x)>.42f)keys.Add(local.x>0?Key.D:Key.A);
    }
    bool Cross(List<Key> keys,Vector3 pos,Quaternion rot,float end,bool refill=false){
        float sign=Mathf.Sign(end);
        if(shiftTest&&itemLevel>0&&(itemLevel%3!=0||washed||refill&&pos.z>.6f||around>0)){
            crossing=false;
            if(around==0){
                if(pos.x*sign>-.5f)return false;
                around=1;
            }
            var point=new Vector2(pos.x,pos.z);
            while(around<=3){
                var target=around==1?new Vector2(-sign*2.95f,Mathf.Clamp(pos.z,-2,3)):
                    new Vector2((around==2?-sign:sign)*2.95f,4.6f);
                if((target-point).magnitude<.55f){around++;continue;}
                MoveTo(keys,target-point,rot);
                moved=Now;
                if(Now>nextReport){Debug.Log($"[shift] around {around} pos={pos} target={target}");nextReport=Now+2;}
                return true;
            }
            around=0;
            return false;
        }
        if(!crossing&&pos.x*sign>-.5f)return false;
        if(pos.x*sign>1.36f){crossing=false;return false;}
        crossing=true;
        float x=Mathf.Abs(pos.z)>.42f&&pos.x*sign<-.8f?-1.72f*sign:sign*1.85f;
        keys.Add(Key.LeftCtrl);
        MoveTo(keys,new Vector2(x-pos.x,-.12f-pos.z),rot);
        if(Now>nextReport){
            Debug.Log($"[shift] cross pos={pos} end={end} clean={clean:F3}");
            nextReport=Now+1;
        }
        return true;
    }
    static readonly Vector2[] stops={
        new Vector2(-1.62f,1.3f),new Vector2(-1.8f,-1.6f),
        new Vector2(-1.6f,0),new Vector2(0,0),new Vector2(1.7f,0),
        new Vector2(1.7f,-1.55f),new Vector2(1.65f,1.2f),new Vector2(0,2.5f),
        new Vector2(0,0),new Vector2(-1.65f,-.5f)
    };
    // When the body pass stalls, approach the tail from each side.
    // Passing through the centre line while crouching keeps it in reach.
    static readonly Vector2[] tailPass={
        new Vector2(-1.8f,-1.35f),new Vector2(-1.35f,-2.6f),new Vector2(-.75f,-3.6f),
        new Vector2(.65f,-3.9f),new Vector2(1.55f,-3),new Vector2(1.6f,-1.85f),
        new Vector2(1.4f,-.45f),new Vector2(1.3f,1.2f),new Vector2(0,1.8f),new Vector2(-1.4f,1.35f)
    };
    static readonly Vector2[] perimeter={
        new Vector2(-1.9f,1.2f),new Vector2(-1.9f,-1.6f),new Vector2(-1.9f,0),
        new Vector2(-1.7f,2.6f),new Vector2(2,1.5f),new Vector2(2,-1.55f),
        new Vector2(2,0),new Vector2(2.5f,-2.4f),new Vector2(1.8f,2.6f),new Vector2(-1.6f,-2.4f)
    };
    // Reach the elevated neck in a standing pass and the end of the tail
    // in a crouch. The ordinary perimeter never approaches either end.
    static readonly Vector2[] bandageWash=perimeter.Take(4).Concat(new[]{
        new Vector2(-1.25f,2.85f),new Vector2(-.65f,3.45f),new Vector2(.55f,3.55f),new Vector2(1.4f,2.75f)
    }).Concat(perimeter.Skip(4)).Concat(new[]{
        new Vector2(-1.3f,-3.2f),new Vector2(-.85f,-4.05f),new Vector2(.75f,-4.05f)
    }).ToArray();
    static readonly Vector2[] smallSpots={
        new Vector2(-1.9f,-1.35f),new Vector2(-1.9f,-.3f),new Vector2(-1.7f,0),
        new Vector2(1.9f,2.4f),new Vector2(2.05f,1.7f),new Vector2(1.95f,-.25f),
        new Vector2(2.7f,.25f),new Vector2(3.9f,-1.9f),new Vector2(4.15f,-4.2f),
        new Vector2(3.5f,-1.95f),new Vector2(1.65f,-.4f),new Vector2(-1.7f,-2.4f)
    };
    static readonly Vector2[] markers={
        new Vector2(-1.55f,1.3f),new Vector2(-1.4f,-2.65f),new Vector2(-1.5f,-3.65f),
        new Vector2(-1.6f,0),new Vector2(0,0),new Vector2(.08f,-1.2f),
        new Vector2(1.55f,0),new Vector2(1.4f,-2.6f),new Vector2(1.3f,-3.7f),
        new Vector2(1.7f,1.3f),new Vector2(.8f,2.9f),new Vector2(0,3.65f),
        new Vector2(-.85f,2.6f),new Vector2(-1.6f,1.4f),
        new Vector2(-1.6f,-.4f),new Vector2(-1.65f,-1.8f),
        new Vector2(1.65f,-1.8f),new Vector2(1.65f,0),new Vector2(1.5f,1.5f)
    };
    static readonly Vector2[] upperBody={
        new Vector2(-1.8f,1.25f),new Vector2(-1.78f,-1.35f),
        new Vector2(-1.55f,-.5f),new Vector2(-1.5f,.3f),
        new Vector2(1.85f,1.1f),new Vector2(1.65f,.3f),new Vector2(1.65f,-.65f),
        new Vector2(1.8f,-1.35f),new Vector2(2.2f,0),new Vector2(-1.7f,0)
    };
    static readonly Vector2[] front={
        new Vector2(-1.6f,0),new Vector2(-1.6f,-1.4f),new Vector2(-1.4f,1.3f),
        new Vector2(-1.15f,2.9f),new Vector2(0,3.45f),new Vector2(.9f,3.1f),
        new Vector2(1.4f,1.5f),new Vector2(1.6f,0),new Vector2(1.6f,-1.4f),
        new Vector2(1.2f,2.2f),new Vector2(0,2.1f),new Vector2(-1,2)
    };
    // After the standing neck pass, approach both sides of the inner legs
    // from a crouch. The perimeter alone leaves the centre occluded.
    static readonly Vector2[] innerLegs=new[]{
        new Vector2(-1.46f,.99f),new Vector2(-1.55f,-.35f),new Vector2(-1.48f,.96f),
        new Vector2(-1.15f,3.15f),new Vector2(0,3.45f),new Vector2(1.1f,3.1f),
        new Vector2(1.4f,1.5f),new Vector2(1.65f,0),new Vector2(1.6f,-1.4f),
        new Vector2(1.35f,-.65f),new Vector2(.85f,-.1f),new Vector2(.3f,-.35f),
        new Vector2(0,-.85f),new Vector2(-.35f,-.45f),new Vector2(-.9f,-.12f),
        new Vector2(-1.45f,-.65f)
    };
    static readonly Vector2[] neck={
        new Vector2(-1.8f,1.6f),new Vector2(-1.45f,2.25f),new Vector2(-1.2f,3.1f),
        new Vector2(-.65f,3.55f),new Vector2(0,3.6f),new Vector2(.7f,3.5f),
        new Vector2(1.4f,2.65f),new Vector2(1.7f,1.9f),new Vector2(1.8f,1.25f)
    };
    static readonly Vector2[] faceAndLegs=neck.Concat(new[]{
        new Vector2(2.4f,0),new Vector2(2.1f,-.8f),new Vector2(-2,-1.4f),new Vector2(-2,-.4f)
    }).ToArray();
    static readonly Vector2[] lastWash=neck.Concat(new[]{
        new Vector2(2.15f,-.8f),new Vector2(2.4f,-1.8f),new Vector2(3.6f,-2.4f),
        new Vector2(3.3f,-3.4f),new Vector2(1.9f,-4.55f),new Vector2(-2,-1.8f),
        new Vector2(-1.4f,-2.6f),new Vector2(-.65f,-2.65f),new Vector2(-.45f,-2.3f),
        new Vector2(-1.4f,-3.35f),new Vector2(-1.75f,-.35f),new Vector2(-1.75f,1.35f),
        new Vector2(-1.35f,2.75f),new Vector2(-.6f,3.1f),new Vector2(.5f,3.2f),
        new Vector2(2.05f,1.3f),new Vector2(1.85f,.4f),new Vector2(1.65f,-1.45f),
        new Vector2(2.6f,-1.45f),new Vector2(4.9f,-1.55f),new Vector2(4.5f,-3.3f),
        new Vector2(2.25f,-4.9f),new Vector2(1.25f,-4.85f),new Vector2(-1.4f,-3.15f)
    }).ToArray();
    bool HighVisit=>itemLevel==5||itemLevel==8||itemLevel==11||itemLevel==14;
    bool Shift(List<Key> keys,Step step,Tool tool,ToolModelSponge sponge,bool rinse,Vector3 pos,Quaternion rot,ref string wanted){
        if(!registered){
            registered=true;
            WalkNWashSceneState.dragonStateChanged+=s=>{if(s==Step.Exited)departed=true;};
        }
        if(step==Step.WaitingOnExitButton){
            wanted=campaign&&rinse?"Вернуть: Распылитель":"Кнопка ворот";
            if(pos.z> -4&&pos.x> -2.2f){
                MoveTo(keys,new Vector2(-3.5f-pos.x,2.9f-pos.z),rot);
                moved=Now;
                return true;
            }
            return false;
        }
        if(step!=Step.WaitingOnBeingWashed||!gotProgress)return false;
        if(rackTest){
            // Revisit the approach that failed after the wash. The keyboard
            // driver must obtain and return the actual tool through E.
            if(rackPhase==0&&!rinse){wanted="Взять: Распылитель";return false;}
            if(rackPhase==0){rackPhase=1;Debug.Log("[rack] equipped");}
            if(rackPhase==1){
                Vector2 delta=new Vector2(-3.02f-pos.x,2.01f-pos.z);
                if(delta.magnitude>.22f){MoveTo(keys,delta,rot);moved=Now;return true;}
                rackPhase=2;Debug.Log($"[rack] approach {pos}");
            }
            if(!rinse){
                if(tool==ToolManager.GetEmptyTool())Debug.Log("[rack] returned");
                else Debug.LogError("[rack] unexpected tool");
                Application.Quit();return true;
            }
            wanted="Вернуть: Распылитель";
            return false;
        }
        if(bucketStep==5&&sponge&&(float)water.GetValue(sponge)<(campaign&&beganWash==0?1f:.12f)&&landmark&&
            landmark.GetComponent<InteractableWetSponge>() is InteractableWetSponge dip&&dip.bucket.fillAmount<.001f){
            Debug.Log("[shift] refill empty bucket");
            bucketStep=0;landmark=null;moved=Now;
        }
        if(bucketStep<5){
            if(sponge){
                if(Cross(keys,pos,rot,-1.8f,true))return true;
                wanted="Вернуть: Губка";return false;
            }
            var bucket=tool.GetModel() as ToolModelBucket;
            if(bucketStep==0&&bucket)bucketStep++;
            if(bucketStep==1&&!bucket)bucketStep++;
            if(bucketStep==2&&FindObjectsByType<InteractableWetSponge>(FindObjectsSortMode.None).Any(x=>x.bucket.fillAmount>.95f))bucketStep++;
            if(bucketStep==3&&bucket)bucketStep++;
            if(bucketStep==4&&!bucket)bucketStep++;
            if(bucketStep<5){
                wanted=new[]{"Взять: Ведро","Вернуть: Ведро под краном","Набрать воду","Взять: Ведро под краном","Вернуть: Ведро"}[bucketStep];
                return false;
            }
        }
        if(WalkNWashSceneState.GetLevelDone()){
            if(!done){
                Debug.Log($"[shift] game DONE clean={clean:F4} foam={soap:F4}");
                done=true;
            }
            if(pos.z<1.25f){
                float x=pos.x<0?-2.35f:2.35f;
                MoveTo(keys,new Vector2(x-pos.x,Mathf.Abs(pos.x)<1.4f?0:3-pos.z),rot);
                keys.Add(Key.LeftCtrl);
                moved=Now;
                return true;
            }
            wanted="Поговорить";
            return false;
        }
        if(WalkNWashSceneState.GetHighestPriorityEvaluation()==LevelEvaluator.Evaluation.SOAPY&&!washed){
            washed=true;station=0;approach.Reset();stalled=Time.time;lastGain=Now;bestFoam=soap;high=0;
            Debug.Log($"[shift] rinsing clean={clean:F4} foam={soap:F4}");
        }
        if(WalkNWashSceneState.GetHighestPriorityEvaluation()==LevelEvaluator.Evaluation.NEED_HAND_JOB){
            moved=Now;
            if(rinse){
                if(Cross(keys,pos,rot,-1.8f))return true;
                wanted="Вернуть: Распылитель";return false;
            }
            if(!manualDone)TryManual(keys,pos,rot);
            return true;
        }
        if(HighVisit&&aboard&&walker.SurfacePosition.y>1.3f&&((washed&&!rinse)||(sponge&&(float)water.GetValue(sponge)<.12f))){
            MoveTo(keys,new Vector2(-1,0),rot);moved=Now;tailApproach=false;return true;
        }
        if(washed&&!rinse){
            if(Cross(keys,pos,rot,-1.8f))return true;
            wanted=sponge?"Вернуть: Губка":"Взять: Распылитель";return false;
        }
        if(!sponge&&!rinse)return false;
        // A returned sponge retains water across visitors. Start the next
        // wash from a real dip so the approach and first pass are repeatable.
        if(sponge&&(float)water.GetValue(sponge)<(campaign&&beganWash==0?1f:itemLevel>0?.12f:.025f)){
            tailApproach=onBack=false;
            wanted="Смочить губку";
            stalled=Time.time;
            if(Cross(keys,pos,rot,-1.8f,true)){moved=Now;return true;}
            return false;
        }
        moved=Now;
        Scrub(keys,pos,rot,sponge);
        return true;
    }
    void ReportMap(){
        var zones=new Dictionary<Vector3Int,int>();
        for(int i=0;i<vertices.Count;i++){
            if(State(uv[i])!=2)continue;
            var p=Vector3Int.FloorToInt(surfaceFrame.TransformPoint(vertices[i]));
            zones.TryGetValue(p,out int count);
            zones[p]=count+1;
        }
        foreach(var pair in zones.OrderByDescending(p=>p.Value).Take(60))
            Debug.Log($"[shift] dirt {pair.Key} {pair.Value}");
        Debug.Log($"[shift] bounds {skin.bounds} cam={LookController.GetLookPosition()}");
    }
    void Scrub(List<Key> keys,Vector3 pos,Quaternion rot,ToolModelSponge sponge){
        if(beganWash==0){
            beganWash=lastGain=Now;followUntil=0;approach.Reset();stalled=Time.time;changeAngle=false;
            if(sponge)Debug.Log($"[shift] start index={itemLevel} water={(float)water.GetValue(sponge):F3} pos={pos}");
            ReportMap();
        }
        bool rinse=!sponge;
        bool back=!rinse&&(itemLevel switch {
            5=>clean<.63f,8=>clean<.15f&&Now-beganWash<60,11=>clean<.57f,14=>clean<.18f&&Now-beganWash<110,_=>false
        });
        if(back&&BackWash(keys,pos,rot,rinse))return;
        keys.Add(Key.Y);
        float progress=rinse?2-soap:clean;
        if(progress>high+.004f){high=progress;stalled=Time.time;}
        if(!rinse&&clean>highWaterMark+.004f){highWaterMark=clean;lastGain=Now;}
        if(rinse&&soap<bestFoam-.004f){bestFoam=soap;lastGain=Now;}
        if(!rinse&&!changeAngle&&clean>.60f&&Now-lastGain>18){
            changeAngle=true;
            Debug.Log($"[shift] vary approach after {Now-lastGain:F1}s at {clean:F4}");
        }
        var route=(itemLevel,rinse) switch {
            (0,false) when clean>.66f=>tailPass,
            (0,_)=>stops,(2,false)=>smallSpots,(3,false) or (6,false)=>markers,(3,true) or (6,true)=>stops,
            (4,false)=>bandageWash,(5,false)=>upperBody,(8,false)=>faceAndLegs,(11,false)=>neck,(14,false)=>lastWash,
            (13,false)=>innerLegs,(10,_)=>front,(12,false)=>markers,(12,true)=>stops,_=>perimeter
        };
        var stop=route[station];
        bool vary=changeAngle&&!rinse&&!back&&!(route==innerLegs&&station<3);
        if(vary){
            // Shift the approach along and across the body on subsequent passes.
            float phase=(Now-beganWash)*.19f;
            stop+=new Vector2(.32f*Mathf.Sin(phase),.45f*Mathf.Cos(phase));
        }
        // A distant elevated patch can remain after the perimeter is clean.
        // Follow the same temporary Y waypoint as the player, then test the
        // nearby head stations instead of circling back to the tail.
        bool elevated=route==markers&&radarPoint.HasValue&&radarPoint.Value.y>2.8f&&
                      !crossing&&around==0&&Now-radarAt<.4f;
        if(elevated&&approachPoint.HasValue&&Now>followUntil){
            var p=approachPoint.Value;
            followStop=new Vector2(p.x,p.z);
            followUntil=Now+3;
            Debug.Log($"[shift] follow Y waypoint {p}");
        }
        bool following=elevated&&Now<followUntil&&radarAccess!=Access.Ready;
        if(following){
            stop=followStop;
            if(Vector2.Distance(stop,new Vector2(pos.x,pos.z))<.52f)followUntil=0;
        }else if(elevated&&(station<10||station>12)){
            station=pos.x<0?12:10;
            stop=route[station];approach.Reset();stalled=Time.time;
        }
        if(!back&&!following&&Mathf.Abs(stop.x)>1.3f&&Cross(keys,pos,rot,stop.x)){stalled=Time.time;return;}
        if(rinse)stop*=1.52f;
        Vector2 travel=stop-new Vector2(pos.x,pos.z);
        var off=(Vector2)offset.GetValue(ToolManager.GetCurrentTool().GetModel());
        var aim=rot*Quaternion.Euler(-off.y,off.x,0);
        Vector3 diff=(radarPoint??Vector3.zero)-pos;
        bool moving=!back&&travel.magnitude>(route==smallSpots?.32f:route==lastWash?.78f:.55f);
        if(route==lastWash&&station>=27&&moving&&travel.magnitude<2.2f&&diff.magnitude<1.92f&&radarClear&&Time.time-stalled<1.7f)
            moving=false;
        if(vary&&radarPoint.HasValue&&radarClear&&diff.magnitude<1.8f&&travel.magnitude<1.4f&&Time.time-stalled<1.35f)
            moving=false;
        if(elevated&&radarAccess==Access.Ready&&Time.time-stalled<1.65f)moving=false;
        if(!back&&approach.Advanced(travel.magnitude,moving))stalled=Time.time;
        if(Time.time-stalled>(rinse?3.2f:2.25f)){
            station=(station+1)%route.Length;
            approach.Reset();
            stalled=Time.time;
            return;
        }
        if(moving)MoveTo(keys,travel,rot);
        bool mixed=route==faceAndLegs||route==lastWash;
        bool head=route==innerLegs&&station>=3&&station<6||route==bandageWash&&station>=4&&station<8||(route==neck||mixed&&(station<neck.Length||station>=21&&station<24))&&!back||route==markers&&station>=10&&station<=12;
        bool crouch=route==bandageWash?!head:route==markers?station<10:route==smallSpots?station==0||station==6||station>=8:
            mixed?station>=neck.Length&&station<21||station>=24:route==neck?false:route==front||route==innerLegs?station<3||station>=6:route==upperBody?station<2:!rinse||station%2==0;
        if(vary&&radarPoint.HasValue&&!moving){
            crouch=radarPoint.Value.y<1.6f&&Mathf.Sin((Now-beganWash)*1.7f)>-.3f;
            head=diff.y>1.1f;
        }
        if(elevated){crouch=false;head=travel.magnitude<1.5f;}
        if(crouch&&!back&&(route==innerLegs||!moving||travel.magnitude<1.5f||route==lastWash&&travel.magnitude<2.5f))keys.Add(Key.LeftCtrl);
        if((head||route==upperBody&&!crouch)&&!moving&&diff.y>1.1f&&walker&&walker.LinearVelocity.magnitude<.4f&&Now>jumpAt){keys.Add(Key.Space);jumpAt=Now+1.1f;}
        var a=Quaternion.LookRotation(diff).eulerAngles;
        float yaw=Mathf.DeltaAngle(aim.eulerAngles.y,a.y);
        float pitch=Mathf.DeltaAngle(aim.eulerAngles.x,a.x);
        if(rinse&&radarPoint.HasValue){
            var v=SprayAim(Quaternion.Inverse(aim)*diff,radarPoint.Value);
            yaw=Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg+Mathf.Sin(5*Now)*13;
            pitch=-Mathf.Asin(v.normalized.y)*Mathf.Rad2Deg+Mathf.Cos(3*Now)*12;
        }
        if(!rinse&&(route==innerLegs||route==tailPass||route==bandageWash||route==smallSpots||route==markers||route==upperBody||route==front||route==neck||mixed)&&diff.magnitude<2.1f){
            float amplitude=vary?4:9;
            yaw+=Mathf.Sin(7*Now)*amplitude;pitch+=Mathf.Cos(5*Now)*amplitude;
        }
        if(Mathf.Abs(yaw)>2)keys.Add(yaw>0?Key.L:Key.J);
        if(Mathf.Abs(pitch)>2)keys.Add(pitch>0?Key.K:Key.I);
        float error=Mathf.Max(Mathf.Abs(yaw),Mathf.Abs(pitch));
        bool use=(rinse||!moving||route==lastWash&&station>=27&&radarClear)&&diff.magnitude<(rinse?6:2.08f)&&error<(rinse?55:26)&&radarPoint.HasValue;
        if(use)keys.Add(Key.Enter);
        if(error>(rinse?50:use?5:15))keys.Add(Key.RightShift);
        if(Now>nextReport){
            Debug.Log($"[shift] t={Now-beganWash:F1} clean={clean:F3} soap={soap:F3} water={(rinse?0:(float)water.GetValue(sponge)):F2} site={station} pos={pos} dest={radarPoint} aim={yaw:F0}/{pitch:F0} off={off} {surfaceText}");
            nextReport=Now+1;
        }
        float scrubBudget=itemLevel==14?785:HighVisit?310:220;
        float idle=campaign&&highWaterMark>0?Now-lastGain:float.PositiveInfinity;
        if(!washed&&VisitDeadline.OutOfTime(Now-beganWash,scrubBudget,idle)){
            Debug.LogError($"[watchdog] scrub index={itemLevel} elapsed={Now-beganWash:F1} clean={clean:F4} soap={soap:F4}");
            ReportMap();Application.Quit();
        }
    }
}
#endif
