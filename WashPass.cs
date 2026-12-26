using UnityEngine;
using com.gatordragongames.washnwalk.tools;

public sealed partial class WashAccess
{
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
    // Use the known floor plan only for the first visit. Other rooms keep
    // the local approach supplied by the surface radar.
    static bool FirstVisit()=>WalkNWashSceneState.CurrentLevel==0;
    readonly StationTimer passTimer=new StationTimer();
    int passIndex;
    bool passRinse,passCrossing;
    float lastImprovement,passValue;
    void Travel(Vector2 diff,Quaternion rot){
        var local=Quaternion.Inverse(Quaternion.Euler(0,rot.eulerAngles.y,0))*new Vector3(diff.x,0,diff.y);
        travelStep=Vector2.ClampMagnitude(new Vector2(local.x,local.z)*3,1);
    }
    bool CrossAisle(Vector3 pos,Quaternion rot,float side){
        if(!passCrossing&&pos.x*side>-.5f)return false;
        if(pos.x*side>1.36f){passCrossing=false;return false;}
        passCrossing=crouchStep=true;
        float x=Mathf.Abs(pos.z)>.42f&&pos.x*side<-.8f?-1.72f*side:side*1.85f;
        Travel(new Vector2(x-pos.x,-.12f-pos.z),rot);
        return true;
    }
    bool ReturnFromWash(Vector3 pos,Quaternion rot,Interactable target){
        if(!target)return false;
        if(target is InteractableDragonTalk&&pos.z<1.25f){
            crouchStep=true;
            Travel(new Vector2((pos.x<0?-2.35f:2.35f)-pos.x,Mathf.Abs(pos.x)<1.4f?0:3-pos.z),rot);
            return true;
        }
        if(target is InteractableDismissButton&&pos.z> -4&&pos.x> -2.2f){
            Travel(new Vector2(-3.5f-pos.x,2.9f-pos.z),rot);return true;
        }
        if(target is InteractableWetSponge or InteractableToolEquip&&target.transform.position.x< -1.4f&&
            pos.z> -5&&pos.z<4)return CrossAisle(pos,rot,-1);
        return false;
    }
    void WashPass(Vector3 pos,Quaternion rot,bool rinse){
        if(passRinse!=rinse){
            passIndex=0;passRinse=rinse;passCrossing=false;
            passTimer.Reset();lastImprovement=Time.time;passValue=0;
        }
        float score=rinse?2-soap:clean;
        if(score>passValue+.004f){passValue=score;lastImprovement=Time.time;}
        var points=!rinse&&clean>.66f?tailPass:stops;
        var stop=points[passIndex];
        if(Mathf.Abs(stop.x)>1.3f&&CrossAisle(pos,rot,Mathf.Sign(stop.x))){
            EndUse();lastImprovement=Time.time;return;
        }
        var diff=stop*(rinse?1.52f:1)-new Vector2(pos.x,pos.z);
        bool moving=diff.magnitude>.55f;
        if(passTimer.Advanced(diff.magnitude,moving))lastImprovement=Time.time;
        if(Time.time-lastImprovement>(rinse?3.2f:2.25f)){
            EndUse();passIndex=(passIndex+1)%points.Length;
            passTimer.Reset();lastImprovement=Time.time;return;
        }
        if(moving)Travel(diff,rot);
        crouchStep=(!rinse||passIndex%2==0)&&diff.magnitude<1.5f;
        if(!radarPoint.HasValue||Now-radarAt>.4f){EndUse();return;}
        var off=(Vector2)offset.GetValue(stepNow.tool.GetModel());
        var aim=rot*Quaternion.Euler(-off.y,off.x,0);
        var point=radarPoint.Value-pos;
        var local=Quaternion.Inverse(aim)*point;
        if(rinse)local=SprayAim(local,radarPoint.Value);
        float yaw=Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg;
        float pitch=Mathf.Asin(Mathf.Clamp(local.normalized.y,-1,1))*Mathf.Rad2Deg;
        float sweep=rinse?12:points==tailPass?9:3;
        var error=new Vector2(yaw+Mathf.Sin(7*Time.time)*sweep,pitch+Mathf.Cos(5*Time.time)*sweep);
        steering=Vector2.ClampMagnitude(error*.24f,220*Mathf.Min(Time.deltaTime,.05f));
        bool use=(rinse||!moving)&&point.magnitude<(rinse?6:2.08f)&&error.magnitude<(rinse?52:26);
        if(!use){EndUse();return;}
        toolMotion=error;
        if(!usingController)BeginUse(false);
    }
}
