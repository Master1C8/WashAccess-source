using System;
using UnityEngine;
using UnityEngine.InputSystem;
using com.gatordragongames.washnwalk.tools;
using Visit=WalkNWashSceneState.DragonState;

public sealed partial class WashAccess
{
    readonly AssistPress press=new AssistPress();
    Suggestion offered,stepNow;
    float deadlineAt,resumeAt,useAt,initialValue;
    Vector2 steering;
    bool forwardStep,crouchStep;
    Vector2 travelStep,toolMotion;
    public static float AssistPosture(float input)=>self&&self.crouchStep&&self.CanSteer()?-1:input;
    void ReleaseDirection(){
        steering=travelStep=toolMotion=default;
        forwardStep=crouchStep=false;
    }
    ToolTest usingController;
    bool usingHand;
    bool Scanning=>stepNow?.kind is Work.Scrub or Work.Rinse;
    const string ChangedStep="Ситуация изменилась. Нажмите Эф три для новой подсказки.";
    const string StopMessage="Помощь остановлена.";
    static bool ManualInput(Keyboard keyboard){
        if(keyboard==null)return true;
        foreach(var key in keyboard.allKeys)
            if(key.keyCode!=Key.F4&&(key.isPressed||key.wasPressedThisFrame))return true;
#if TEST_BUILD
        // Replays own their keyboard. Keep unrelated desktop pointer motion out of the test.
        if(fourTest&&probe)return false;
#endif
        var m=Mouse.current;
        if(m!=null&&(m.leftButton.isPressed||m.rightButton.isPressed||m.middleButton.isPressed||
            m.delta.ReadValue().sqrMagnitude>0||m.scroll.ReadValue().sqrMagnitude>0))return true;
        var pad=Gamepad.current;
        return pad!=null&&(pad.leftStick.ReadValue()!=Vector2.zero||pad.rightStick.ReadValue()!=Vector2.zero||
            pad.dpad.ReadValue()!=Vector2.zero||pad.buttonSouth.isPressed||pad.buttonEast.isPressed||
            pad.buttonNorth.isPressed||pad.buttonWest.isPressed||pad.leftTrigger.isPressed||pad.rightTrigger.isPressed);
    }
    // Recheck the hardware before the game's Update consumes the last planned frame.
    bool CanSteer(){
        var k=Keyboard.current;
        return press.Active&&(probe||Application.isFocused)&&OnFloor()&&!ManualInput(k)&&
            !k.f4Key.wasPressedThisFrame&&(!press.Chaining||k.f4Key.isPressed);
    }
    public static Vector2 AssistMove(Vector2 input)=>
        self&&(self.forwardStep||self.travelStep!=Vector2.zero)&&input==Vector2.zero&&self.CanSteer()?
            self.forwardStep?Vector2.up:self.travelStep:input;
    public static Vector2 AssistLook(Vector2 input)=>
        self&&self.steering!=Vector2.zero&&self.CanSteer()?self.steering:input;
    // The original handlers own interaction locks, tool updates and collision detection.
    // In this game version they ignore the InputAction context.
    static void ControllerEvent(MonoBehaviour component,string name){
        component.GetType().GetMethod(name,hidden).Invoke(component,new object[]{default(InputAction.CallbackContext)});
    }
    void BeginUse(bool hand){
        var controller=FindFirstObjectByType<ToolTest>();
        if(!controller){CancelAssist("Нет управления инструментом.");return;}
        usingController=controller;usingHand=hand;useAt=Now;
        ControllerEvent(controller,hand?"OnPlapStarted":"OnAttackStarted");
    }
    void EndUse(){
        var controller=usingController;
        usingController=null;
        if(!controller)return;
        var player=MenuManager.actions.Player;
        if(usingHand?!player.Plap.IsPressed():!player.Attack.IsPressed())
            ControllerEvent(controller,usingHand?"OnPlapCanceled":"OnAttackCanceled");
    }
    void CancelAssist(string message=null){
        press.Stop();stepNow=null;ReleaseDirection();
        EndUse();
        if(!string.IsNullOrEmpty(message))Say(message);
    }
    void StartStep(Suggestion next){
        if(next.kind==Work.Manual){CancelAssist(ManualOnly+next.text);return;}
#if MOVIE_BUILD && ENGLISH_BUILD
        if(lesson)MovieEvent("assist",next.kind+" "+(next.target?next.target.GetType().Name:"surface"));
#endif
        stepNow=next;deadlineAt=Now+25;
        initialValue=next.kind==Work.Rinse?soap:clean;
        if(next.target){
            landmark=next.target.transform;markName=Describe(next.target);
            Plan(LookController.GetLookPosition());
        }else radarPoint=null;
        // The water level is announced on contact. Avoid a second, stale count in a chain.
        if(press.Chaining&&next.target is InteractableWetSponge)return;
        Say("Помогаю. "+(next.target?markName:next.kind==Work.Scrub?"Мою участок":"Смываю пену"));
    }
    void FinishedStep(){
        var last=stepNow;
        stepNow=null;ReleaseDirection();EndUse();
        if(last.target is InteractableDragonWindow or InteractableDragonTalk or InteractablePhone or InteractableDismissButton){
            CancelAssist();return;
        }
        // Wait for the game to settle and distinguish a short tap from a hold.
        resumeAt=Now+.55f;
    }
    bool FourKeys(Keyboard k){
        bool query=k!=null&&(k.f1Key.wasPressedThisFrame||k.f2Key.wasPressedThisFrame||k.f3Key.wasPressedThisFrame);
        bool start=k!=null&&k.f4Key.wasPressedThisFrame;
        if(!query&&!start&&!press.Active)return false;
        try{
            if(press.Active&&(!OnFloor()||!press.Update(Now,k!=null&&k.f4Key.isPressed,start||ManualInput(k)))){
                CancelAssist(query||k==null||k.xKey.wasPressedThisFrame||!OnFloor()?null:StopMessage);
                if(!query)return start;
            }
            if(query||start){
                var screen=CurrentScreen();
                if(query){
                    if(k.f1Key.wasPressedThisFrame)Say(HelpKeys(screen),0,Cue.Guide);
                    else if(k.f2Key.wasPressedThisFrame)Say(Situation(screen),0,Cue.Guide);
                    else {
                        offered=Recommend(screen);
                        Say(offered.text+(offered.kind==Work.Manual?" Помощь только голосом.":" Эф четыре — выполнить."),0,Cue.Guide);
                    }
                    return true;
                }
                speech.Forget(Cue.Guide);
                if(ManualInput(k)){Say("Сначала отпустите остальные клавиши.");return true;}
                var next=Recommend(screen);
                bool stale=offered!=null&&!offered.Same(next);
                offered=null;
                if(next.kind==Work.Manual){Say(ManualOnly+next.text);return true;}
                if(stale){Say(ChangedStep);return true;}
                press.Begin(Now);
                StartStep(next);
            }
            if(press.Active)AssistTick();
        }catch(Exception error){
            Debug.LogWarning("[WA] assistance "+error);
            CancelAssist("Помощь недоступна. Эйч — ручное управление.");
        }
        return false;
    }
    void AssistTick(){
        ReleaseDirection();
        if(stepNow==null){
            if(Now<resumeAt)return;
            if(!press.CanContinue){CancelAssist("Шаг выполнен. Эф три — что дальше.");return;}
            StartStep(Recommend(CurrentScreen()));return;
        }
        if(Now>deadlineAt){CancelAssist("Не удалось добраться до цели. Эф — препятствия. Эф три — подсказка.");return;}
        if(stepNow.state!=WalkNWashSceneState.GetDragonState()||stepNow.tool!=ToolManager.GetCurrentTool()){
            CancelAssist();return;
        }
        if(stepNow.state==Visit.WaitingOnBeingWashed&&TalkReady()&&!(stepNow.target is InteractableDragonTalk)){
            // World.CheckTalk owns the spatial signal and the single spoken invitation.
            CancelAssist();return;
        }
        var pos=LookController.GetLookPosition();
        var rot=LookController.GetLookRotation();
        if(Scanning){AssistSurface(pos,rot);return;}
        var item=stepNow.target;
        if(FirstVisit()&&!usingController&&ReturnFromWash(pos,rot,item))return;
        if(usingController){
            if(Now-useAt<.36f)return;
            EndUse();
            if(item is InteractableWaterSource&&PlacedBucket()==underTap&&underTap&&
                ((ToolModelBucket)underTap.GetPlacedModel()).fillAmount>0)FinishedStep();
            else CancelAssist("Проверьте результат. Эф два — состояние.");
            return;
        }
        if(!Usable(item,stepNow.tool)){CancelAssist(ChangedStep);return;}
        if(landmark!=item.transform){landmark=item.transform;markName=Describe(item);Plan(pos);}
        if(Interactable.GetCachedInteractable()==item&&(!item.interactsWithHand||HandOnTarget(item,pos,rot))){
            if(item.interactsWithHand){BeginUse(true);return;}
            var source=FindFirstObjectByType<Interacter>();
            if(!source){CancelAssist("Действие недоступно.");return;}
            ControllerEvent(source,"OnAttackStarted");
            if(item is InteractableToolEquip&&ToolManager.GetCurrentTool()==stepNow.tool||
               item is InteractableWetSponge&&((float)water.GetValue(stepNow.tool.GetModel()))<=0){
                CancelAssist("Действие не выполнено. Нажмите Эф три.");return;
            }
            FinishedStep();return;
        }
        var diff=Guide(pos)-pos;
        if(turn==BlockedRoute){CancelAssist(turn+". Эф — проверить препятствия.");return;}
        Aim(diff,rot,turn!=""||diff.magnitude>1.35f);
    }
    float Aim(Vector3 diff,Quaternion rot,bool walkTo){
        if(diff.sqrMagnitude<.0001f)return 180;
        var angles=Quaternion.LookRotation(diff).eulerAngles;
        float yaw=Mathf.DeltaAngle(rot.eulerAngles.y,angles.y);
        float pitch=Mathf.DeltaAngle(rot.eulerAngles.x,angles.x);
        steering=Vector2.ClampMagnitude(new Vector2(yaw,-pitch)*.23f,180*Mathf.Min(Time.deltaTime,.05f));
        forwardStep=walkTo&&Mathf.Abs(yaw)<22;
        return Mathf.Max(Mathf.Abs(yaw),Mathf.Abs(pitch));
    }
    void AssistSurface(Vector3 pos,Quaternion rot){
        bool rinse=stepNow.kind==Work.Rinse;
        if(rinse&&waterRisk){CancelAssist("На пути струи музыкальный автомат. Смените позицию.");return;}
        bool gain=gotProgress&&(rinse?initialValue-soap:clean-initialValue)>.0001f;
        if(gain&&press.Chaining){
            initialValue=rinse?soap:clean;
            deadlineAt=Now+25;
        }
        bool change=WalkNWashSceneState.GetLevelDone()||!rinse&&WalkNWashSceneState.GetHighestPriorityEvaluation()==LevelEvaluator.Evaluation.SOAPY;
        if(change||gain&&!press.Chaining){
            FinishedStep();return;
        }
        if(!rinse&&(float)water.GetValue(stepNow.tool.GetModel())<.025f){
            if(press.Chaining){FinishedStep();return;}
            CancelAssist("Пора смочить губку. Эф три — что дальше.");return;
        }
        if(FirstVisit()){WashPass(pos,rot,rinse);return;}
        if(usingController){
            if(Now-useAt<.55f)return;
            EndUse();radarPoint=null;return;
        }
        if(!radarPoint.HasValue||Now-radarAt>.4f)return;
        var diff=approachPoint.HasValue?approachPoint.Value-pos:rinse?rot*radarAim:radarPoint.Value-pos;
        if(!approachPoint.HasValue&&!radarClear){CancelAssist(radarAdvice+". Игрек — поиск.");return;}
        bool distant=approachPoint.HasValue||radarAccess!=Access.Ready||rinse&&diff.magnitude>4;
        float error=Aim(diff,rot,distant);
        if(!distant&&error<6){
            steering=default;
            BeginUse(false);
        }
    }
}
