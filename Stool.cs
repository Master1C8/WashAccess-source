using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using com.gatordragongames.washnwalk.tools;

public sealed partial class WashAccess
{
    InteractableToolEquip[] stoolPlaces=Array.Empty<InteractableToolEquip>();
    InteractableToolEquip placedStool;
    Collider stoolSupport;
    bool onStool,onStep;
    int pendingSupport,spokenSupport;
    float supportSince;
    CapsuleCollider playerCapsule;
    float nextStoolSearch;
    static string StoolPlace(InteractableToolEquip e){
        var p=e.transform.position;
        if(e.name=="FootstoolSocket_start")return "на исходном месте";
        if(p.z>3)return "перед мордой";
        return (p.z>0?"у передних лап":p.z< -2?"у задних лап":"у середины туловища")+
            (p.x<0?", со стороны крана":", напротив крана");
    }
    void FindStool(){
        stoolPlaces=FindObjectsByType<InteractableToolEquip>(FindObjectsSortMode.None)
            .Where(e=>e.GetPlacedModel() is ToolModelFootstool).ToArray();
        placedStool=stoolPlaces.FirstOrDefault(e=>e.placedModelActive);
        stoolSupport=placedStool?placedStool.GetPlacedModel().GetComponentsInChildren<Collider>()
            .FirstOrDefault(c=>c.enabled&&!c.isTrigger&&c.gameObject.layer==0):null;
    }
    bool StoolGuide(Keyboard k,Vector3 pos,Quaternion rot,bool held){
        bool guide=k.backslashKey.isPressed;
        if(held){
            if(k.backslashKey.wasPressedThisFrame)Say("Табурет в руках. Для установки удерживайте Ар");
            return false;
        }
        if(!placedStool||!placedStool.placedModelActive||!stoolSupport){
            if(!k.backslashKey.wasPressedThisFrame&&Now<nextStoolSearch)return false;
            nextStoolSearch=Now+1;
            FindStool();
        }
        if(!walker)walker=FindFirstObjectByType<LocomotionController>();
        if(!walker||!stoolSupport){
            if(k.backslashKey.wasPressedThisFrame)Say("Табурет не найден");
            return false;
        }
        var feet=walker.SurfacePosition;
        if(walker.IsGrounded){
            if(!playerCapsule)playerCapsule=walker.GetComponent<CapsuleCollider>();
            var bounds=stoolSupport.bounds;
            bool standing=false,step=false;
            if(playerCapsule&&bounds.SqrDistance(feet)<1f&&
               LocomotionRaycastTools.IsGrounded(out var depth,out _,out var ground,playerCapsule,2,129)
               &&ground==stoolSupport.transform){
                standing=playerCapsule.transform.position.y-depth>=bounds.max.y-.18f;
                step=!standing;
            }
            onStool=standing;onStep=step;
            int support=standing?2:step?1:0;
            if(support!=pendingSupport){pendingSupport=support;supportSince=Now;}
            if(support!=spokenSupport&&(support==0||Now-supportSince>.13f)){
                spokenSupport=support;
                Say(standing?"Вы на табурете":step?"Ступенька табурета":"Вы сошли с табурета");
            }
        }else supportSince=Now;
        if((onStool||onStep)&&k.rightBracketKey.wasPressedThisFrame){
            Say(!walker.IsGrounded?"В воздухе":onStep?"Ступенька табурета":"Опора — табурет");return true;
        }
        if(!guide)return false;
        var diff=stoolSupport.bounds.center-feet;diff.y=0;
        var local=Quaternion.Inverse(Quaternion.Euler(0,rot.eulerAngles.y,0))*diff;
        if(!onStool)Beacon(local);
        if(k.backslashKey.wasPressedThisFrame||k.oKey.wasPressedThisFrame)
            Say(onStool?"Вы на табурете":"Табурет "+StoolPlace(placedStool)+". "+AimHint(local));
        else if(!onStool&&walker.IsGrounded&&diff.magnitude<1.45f&&local.normalized.z>.9f&&Now>jumpSpeech){
            Say("К табурету. Прыжок вперёд");jumpSpeech=Now+3;
        }
        return true;
    }
}
