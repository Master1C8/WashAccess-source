#if MOVIE_BUILD && ENGLISH_BUILD
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using com.gatordragongames.washnwalk.tools;
using Visit=WalkNWashSceneState.DragonState;

public sealed partial class WashAccess
{
    // A staged keyboard demonstration. The route reads game state for timing,
    // targeting and recovery. It is not a listening-only test.
    Suggestion keyboardStep;
    readonly HashSet<string> explained=new HashSet<string>();
    float keyboardAt,keyboardDeadline,handUntil,progressAt;
    bool travelling,scanningByHand,aimAsked,checkedWash,heardWindow;
    int directions;
    string ActionName(Suggestion next){
        if(next.kind!=Work.Use)return next.kind.ToString();
        var item=next.target;
        if(item is InteractableDragonWindow)return "Window";
        if(item is InteractableDragonTalk)return WalkNWashSceneState.GetLevelDone()?"Goodbye":"Talk";
        if(item is InteractableDismissButton)return next.state==Visit.WaitingOnExitButton?"Exit":"Gate";
        if(item is InteractableWaterSource)return "Tap";
        if(item is InteractableWetSponge)return "Dip";
        if(item is InteractableToolEquip rack){
            if(next.tool.GetModel() is ToolModelBucket)return "Place";
            if(next.tool.GetModel() is ToolModelSponge)return "Return";
            return NameOf((Tool)equipped.GetValue(rack)) switch {
                "Ведро"=>"Bucket","Распылитель"=>"Sprayer",_=>"Sponge"
            };
        }
        return "Other";
    }
    void KeyboardLesson(List<Key> keys,Visit state){
        if(press.Active||usingController||stepNow!=null){LessonFail("Assistance in guided lesson");return;}
        if(state is Visit.WaitingToAppear or Visit.WalkingToWindow)return;
        if(Now<handUntil){keys.Add(Key.E);return;}
        if(Now<lessonNext||Now<keyboardAt)return;
        bool quiet=Now>=quietUntil;
        if(!heardWindow||state==Visit.WaitingOnBeingWashed&&!checkedWash){
            if(!quiet||!heardWindow&&Now<movieStart+13)return;
            if(heardWindow)checkedWash=true;
            heardWindow=true;
            keys.Add(Key.F2);MovieEvent("guide","status");keyboardAt=Now+2;
            return;
        }
        var next=Recommend(Screen.Floor);
        if(next.kind==Work.Manual){keyboardStep=null;return;}
        if(keyboardStep==null||!keyboardStep.Same(next)){
            keyboardStep=null;
            if(!quiet)return;
            var action=ActionName(next);
            keyboardStep=next;
            MovieEvent("task",action);
            keyboardDeadline=Now+135;
            travelling=scanningByHand=aimAsked=false;
            if(explained.Add(action)||action=="Sponge"){
                keys.Add(Key.F3);MovieEvent("guide","next");keyboardAt=Now+2;
                return;
            }
        }
        if(!travelling&&!quiet&&!scanningByHand)return;
        var pos=LookController.GetLookPosition();
        var rot=LookController.GetLookRotation();
        if(next.kind is Work.Scrub or Work.Rinse){
            if(next.kind==Work.Rinse&&!washed){
                washed=true;station=0;approach.Reset();stalled=Time.time;
                lastGain=Now;bestFoam=soap;high=0;
            }
            if(!travelling){
                // Keep the radar held while it speaks. Releasing it clears
                // the current point and causes the same hint on every retry.
                scanningByHand=true;
                keys.Add(Key.Y);
                if(!aimAsked&&directions<(washed?2:1)&&Now<keyboardDeadline-100){
                    if(!quiet||!radarPoint.HasValue||Now-radarAt>=.4f)return;
                    aimAsked=true;directions++;keys.Add(Key.O);progressAt=Now+2;
                    return;
                }
                if(aimAsked&&(Now<progressAt||!quiet))return;
                travelling=true;
                return;
            }
            Scrub(keys,pos,rot,next.tool.GetModel() as ToolModelSponge);
            return;
        }
        var target=next.target;
        if(Now>keyboardDeadline){LessonFail("Cannot reach "+ActionName(next)+" "+pos+" "+markName);return;}
        bool placing=next.tool.GetModel() is ToolModelBucket;
        if(!placing&&landmark!=target.transform){
            travelling=false;
            if(quiet){
                // Cycle real landmarks. The wet sponge and sprayer are near
                // the end of the list. Shift+N goes backwards.
                if(target is InteractableWetSponge||ActionName(next)=="Sprayer")keys.Add(Key.LeftShift);
                keys.Add(Key.N);keyboardAt=Now+1;
            }
            return;
        }
        travelling=true;
        keys.Add(Key.R);
        if(target is InteractableDragonTalk&&pos.z<1.25f){
            keys.Add(Key.LeftCtrl);
            MoveTo(keys,new Vector2((pos.x<0?-2.35f:2.35f)-pos.x,Mathf.Abs(pos.x)<1.4f?0:3-pos.z),rot);
            return;
        }
        if(target is InteractableDismissButton&&state==Visit.WaitingOnExitButton&&pos.z> -4&&pos.x> -2.2f){
            MoveTo(keys,new Vector2(-3.5f-pos.x,2.9f-pos.z),rot);return;
        }
        if(target is InteractableWetSponge or InteractableToolEquip&&target.transform.position.x< -1.4f&&
           pos.z> -5&&pos.z<4&&Cross(keys,pos,rot,-1.8f,true))return;
        if(Interactable.GetCachedInteractable()==target&&(!target.interactsWithHand||HandOnTarget(target,pos,rot))){
            if(!quiet||virtualKeys.eKey.isPressed)return;
            keys.Clear();keys.Add(Key.E);
            if(target.interactsWithHand)handUntil=Now+.36f;
            keyboardAt=Now+1.3f;
            return;
        }
        var d=(placing?target.transform.position:Guide(pos))-pos;
        if(d.sqrMagnitude<.0001f)return;
        var angles=Quaternion.LookRotation(d).eulerAngles;
        float yaw=Mathf.DeltaAngle(rot.eulerAngles.y,angles.y);
        float pitch=Mathf.DeltaAngle(rot.eulerAngles.x,angles.x);
        if(Mathf.Abs(yaw)>1)keys.Add(yaw>0?Key.L:Key.J);
        if(Mathf.Abs(pitch)>1)keys.Add(pitch>0?Key.K:Key.I);
        float error=Mathf.Max(Mathf.Abs(yaw),Mathf.Abs(pitch));
        if(error<10)keys.Add(Key.LeftAlt);
        if(error>45)keys.Add(Key.RightShift);
        if((!placing&&turn!=""||d.magnitude>1.35f)&&Mathf.Abs(yaw)<22)keys.Add(Key.W);
        if(Now>nextReport){
            Debug.Log($"[keyboard] {ActionName(next)} pos={pos} distance={d.magnitude:F2} yaw={yaw:F1} pitch={pitch:F1} target={Interactable.GetCachedInteractable()}");
            nextReport=Now+2;
        }
    }
}
#endif
