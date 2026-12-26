#if MOVIE_BUILD
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using com.gatordragongames.washnwalk.tools;
#endif
public sealed partial class WashAccess
{
#if !MOVIE_BUILD
    static readonly bool legMovie=false;
#else
    static readonly bool legMovie=System.Environment.GetEnvironmentVariable("WASH_LEG")=="1";
    readonly List<int> legPixels=new List<int>();
    int legMissing=-1,legBest=int.MaxValue,legSite,legFoam;
    float legAt,legLog,legProgress,legFinish,legNext;
    bool rewet;
    bool readyToUse,heardDirt,heardScrub;
    float beaconUntil,strokeAt,restUntil;
    string movieTarget="";
    bool ListenToBeacon(string wanted){
        if(!recording)return false;
        if(movieTarget!=wanted){
            movieTarget=wanted;
            MovieEvent("guide",wanted=="Взять: Губка"?"turn":"bucket");
            beaconUntil=Now+4.7f;
        }
        if(Now>=beaconUntil)return false;
        moved=Now;return true;
    }
    static readonly Vector2[] legStops={
        new Vector2(-1.77f,1.13f),new Vector2(-1.65f,.02f),new Vector2(-.13f,-.12f),
        new Vector2(-1.68f,-.1f),new Vector2(-1.55f,2.15f),new Vector2(-.04f,2.35f),new Vector2(-1.58f,1.4f)
    };
    Vector3 LegPoint(int id){
        var sample=dirtSamples[id];
        int i=sample.face;
        var a=vertices[indices[i]];
        return surfaceFrame.TransformPoint(a+(vertices[indices[i+1]]-a)*sample.weights.x+(vertices[indices[i+2]]-a)*sample.weights.y);
    }
    void LegRadar(Vector3 pos,Quaternion aim){
        if(legPixels.Count==0){
            var weights=skin.sharedMesh.boneWeights;
            var hand=bones.First(t=>t&&t.name=="hand.l");
            if(hand.position.x>0)hand=bones.First(t=>t&&t.name=="hand.r");
            string side=hand.name.Substring(4);
            var limb=bones.Select(b=>b&&b.name.EndsWith(side)&&!b.name.Contains("toes")&&System.Text.RegularExpressions.Regex.IsMatch(b.name,"arm|hand|thumb|middle|ring|pinky")).ToArray();
            for(int id=0;id<dirtSamples.Count;id++){
                var s=dirtSamples[id];
                int j=s.weights.x>s.weights.y?1:2;
                if(1-s.weights.x-s.weights.y>Mathf.Max(s.weights.x,s.weights.y))j=0;
                if(limb[weights[indices[s.face+j]].boneIndex0])legPixels.Add(id);
            }
            Debug.Log($"[leg] {hand.name} {hand.position} dirty={legPixels.Count} mapped={dirtSamples.Count}");
        }
        candidates.Clear();
        var inv=Quaternion.Inverse(aim);
        legMissing=legFoam=0;
        foreach(int id in legPixels){
            var p=Sample(dirtSamples[id].tex);
            if(p.g>20){legFoam++;continue;}
            legMissing++;
            var v=LegPoint(id)-pos;
            var cell=Vector3Int.RoundToInt(v*9);
            var local=inv*v;
            float score=local.magnitude-.77f*local.z+.28f*(1-p.b/255f);
            if(!candidates.TryGetValue(cell,out var old)||old.score>score)candidates[cell]=(local,score);
        }
        float best=1000;
        radarClear=false;
        foreach(var c in candidates.Values){
            var delta=aim*c.local;
            float dist=delta.magnitude;
            bool clear=Physics.Raycast(pos+.1f*delta.normalized,delta.normalized,out var hit,dist+.12f,385)&&Mathf.Abs(hit.distance+.1f-dist)<.105f;
            float score=c.score+(clear?0:8)+(dist>2.01f?4:0);
            if(score>=best)continue;
            best=score;radarPoint=pos+delta;radarClear=clear;radarAim=c.local;radarAt=Now;
        }
        if(radarPoint.HasValue)Beacon(radarAim);
        if(legMissing<legBest){legProgress=Now;legBest=legMissing;}
    }
    bool LegWash(List<Key> keys,Vector3 pos,Quaternion rot,ToolModelSponge sponge,ref string wanted){
        float fill=(float)water.GetValue(sponge);
        if(legAt==0&&fill<.1f)return false;
        if(legAt==0){legAt=legProgress=Now;MovieEvent("leg","start");}
        if(Now-movieStart>150){Debug.Log("[leg] timeout");Application.Quit();return true;}
        if(fill<.09f&&legMissing!=0&&!rewet){
            rewet=true;movieTarget="";heardDirt=false;heardScrub=false;
            MovieEvent("guide","dry");movieWait=Now+3.3f;return true;
        }
        if(rewet&&fill>.9f){rewet=false;legProgress=Now;}
        if(rewet){
            if(pos.x> -1.38f){keys.Add(Key.LeftCtrl);MoveTo(keys,new Vector2(-1.8f-pos.x,0),rot);moved=Now;return true;}
            wanted="Смочить губку";return false;
        }
        moved=Now;
        keys.Add(Key.Y);
        if(!heardDirt){heardDirt=true;MovieEvent("guide","locate");restUntil=Now+4.3f;}
        if(Now<restUntil){if(heardScrub&&pos.x> -3)keys.Add(Key.LeftCtrl);legProgress=Now;return true;}
        if(legMissing==0&&legPixels.Count>0){
            if(legFinish==0){legFinish=Now;MovieEvent("leg","covered");}
            if(Now-legFinish>9){
                Debug.Log($"[leg] complete {legFoam}/{legPixels.Count}");Application.Quit();return true;
            }
        }else legFinish=0;
        var stop=legFinish>0?new Vector2(-2.28f,1.37f):legStops[legSite];
        var travel=stop-new Vector2(pos.x,pos.z);
        if(travel.magnitude>.35f)MoveTo(keys,travel,rot);
        if(travel.magnitude>.55f&&Now-legProgress<6)legNext=Now+1.4f;
        if(travel.magnitude<1.7f||pos.x> -1.5f)keys.Add(Key.LeftCtrl);
        var target=radarPoint??new Vector3(-.5f,.68f,1.1f);
        var diff=target-pos;
        var off=(Vector2)offset.GetValue(sponge);
        var aim=rot*Quaternion.Euler(-off.y,off.x,0);
        var angles=Quaternion.LookRotation(diff).eulerAngles;
        float yaw=Mathf.DeltaAngle(aim.eulerAngles.y,angles.y);
        float pitch=Mathf.DeltaAngle(aim.eulerAngles.x,angles.x);
        if(Mathf.Abs(yaw)>2)keys.Add(yaw>0?Key.L:Key.J);
        if(Mathf.Abs(pitch)>2)keys.Add(pitch>0?Key.K:Key.I);
        float err=Mathf.Max(Mathf.Abs(yaw),Mathf.Abs(pitch));
        bool use=legFinish==0&&radarPoint.HasValue&&diff.magnitude<2.06f&&err<27&&(travel.magnitude<.55f||radarClear);
        if(use&&!heardScrub){
            heardScrub=true;MovieEvent("guide","scrub");
            keys.Clear();keys.Add(Key.Y);keys.Add(Key.LeftCtrl);
            restUntil=Now+4;return true;
        }
        if(use){
            if(strokeAt==0)strokeAt=Now;
            if(Now-strokeAt>2.45f){
                strokeAt=0;restUntil=Now+.85f;
                keys.Clear();keys.Add(Key.Y);keys.Add(Key.LeftCtrl);return true;
            }
            keys.Add(Key.Enter);
        }else strokeAt=0;
        if(err>(use?6:19))keys.Add(Key.RightShift);
        if(Now>legLog){
            legLog=Now+1;
            Debug.Log($"[leg] t={Now-movieStart:F1} missing={legMissing} site={legSite} water={fill:F2} pos={pos} aim={target} clear={radarClear} err={err:F0} use={use} dt={Time.deltaTime:F3}");
            if(legMissing>0&&legMissing<900)Debug.Log("[remain] "+string.Join(" ",legPixels.Where(id=>Sample(dirtSamples[id].tex).g<=20).GroupBy(id=>Vector3Int.RoundToInt(LegPoint(id)*4)).OrderByDescending(g=>g.Count()).Take(8).Select(g=>$"{g.Key}:{g.Count()}")));
        }
        if(Now-legProgress>2.2f&&Now>legNext&&legFinish==0){
            legSite=(legSite+1)%legStops.Length;legNext=Now+2.5f;
        }
        return true;
    }
#endif
}
