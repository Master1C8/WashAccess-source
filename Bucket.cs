using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using com.gatordragongames.washnwalk.tools;

public sealed partial class WashAccess
{
    static readonly System.Reflection.FieldInfo tapSocket=typeof(InteractableWaterSource).GetField("toolEquip",hidden);
    InteractableToolEquip[] bucketPlaces=Array.Empty<InteractableToolEquip>();
    InteractableToolEquip underTap,heardPlace,announcedPlace;
    float bucketPingAt,placeSince;
    AudioClip tapSound;

    void BucketPlaces(){
        bucketPlaces=FindObjectsByType<InteractableToolEquip>(FindObjectsSortMode.None)
            .Where(e=>e.GetPlacedModel() is ToolModelBucket).ToArray();
        var tap=FindFirstObjectByType<InteractableWaterSource>();
        underTap=tap?tapSocket?.GetValue(tap) as InteractableToolEquip:null;
    }
    string PlaceName(InteractableToolEquip e){
        if(e.GetPlacedModel() is ToolModelFootstool)return StoolPlace(e);
        if(e==underTap)return "под краном";
        var p=e.transform.position;
        if(p.x>0)return "у задних лап, напротив крана";
        if(p.z>0)return "у головы, со стороны крана";
        return p.z< -3?"у хвоста, со стороны крана":"у задних лап, со стороны крана";
    }
    InteractableToolEquip PlacedBucket(){
        BucketPlaces();
        return bucketPlaces.FirstOrDefault(e=>e.placedModelActive);
    }
    string LocateBucket(Vector3 pos,Quaternion rot){
        var e=PlacedBucket();
        if(!e)return "Ведро не найдено";
        var yaw=Quaternion.Euler(0,rot.eulerAngles.y,0);
        return $"Ведро {PlaceName(e)}. {BucketWater((ToolModelBucket)e.GetPlacedModel())}. "+
            Direction(Quaternion.Inverse(yaw)*(e.transform.position-pos));
    }
    void BucketTone(Vector3 local,bool tap){
        if(Now<bucketPingAt)return;
        if(tap&&!tapSound){
            var samples=new float[9600];
            for(int i=0;i<samples.Length;i++){
                int n=i%5280;
                if(n<3600)samples[i]=Mathf.Sin(n*2*Mathf.PI*660/48000)*Mathf.Sin(Mathf.PI*n/3600);
            }
            tapSound=AudioClip.Create("BucketTap",samples.Length,1,48000,false);
            tapSound.SetData(samples,0);
        }
        ping.panStereo=Mathf.Clamp(local.normalized.x*1.7f,-1,1);
        ping.pitch=local.normalized.z>.998f?1.8f:Mathf.Pow(2,local.normalized.y*.8f);
        ping.PlayOneShot(tap?tapSound:ping.clip);
        bucketPingAt=Now+Mathf.Clamp(.14f+.07f*local.magnitude,tap?.4f:.23f,.8f);
    }
    void ScanPlaces(Keyboard k,Tool tool,Vector3 pos,Quaternion rot,bool stool){
        if(k.rKey.wasPressedThisFrame||(stool?stoolPlaces:bucketPlaces).Length==0){
            if(stool)FindStool();else BucketPlaces();
            heardPlace=announcedPlace=null;
            bucketPingAt=0;
        }
        var yaw=Quaternion.Inverse(Quaternion.Euler(0,rot.eulerAngles.y,0));
        var forward=rot*Vector3.forward;
        InteractableToolEquip best=null;
        float score=float.PositiveInfinity;
        foreach(var e in stool?stoolPlaces:bucketPlaces){
            if(!e||!e.isActiveAndEnabled||e.placedModelActive)continue;
            var v=yaw*(e.transform.position-pos);
            float angle=Mathf.Abs(Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg);
            if(angle>45||v.magnitude>10)continue;
            // In a row of sockets, lifting the view selects the farther one.
            float cost=Vector3.Angle(forward,e.transform.position-pos)+v.magnitude*.65f-(e==heardPlace?2:0);
            if(cost>=score||!(bool)canUse.Invoke(e,new object[]{tool}))continue;
            best=e;score=cost;
        }
        if(best!=heardPlace){heardPlace=best;placeSince=Now;}
        if(!best){
            announcedPlace=null;
            if(k.oKey.wasPressedThisFrame)Say("Впереди мест нет. Повернитесь или подойдите ближе");
            return;
        }
        var diff=best.transform.position-pos;
        var local=Quaternion.Inverse(rot)*diff;
        BucketTone(local,best==underTap);
        bool ask=k.oKey.wasPressedThisFrame;
        if(ask||best!=announcedPlace&&Now-placeSince>.2f&&!Busy()&&!DialogCommands.IsDialogueRunning&&
                 Interactable.GetCachedInteractable()!=best){
            string prefix=ask?"":stool?"Поставить табурет ":"Место ";
            string suffix=". "+(ask?AimHint(local):Direction(yaw*diff));
            SayLive(()=>heardPlace==best&&CurrentTool(tool)&&Usable(best,tool)&&!best.placedModelActive?
                prefix+PlaceName(best)+suffix:null);
            announcedPlace=best;
        }
    }
}
