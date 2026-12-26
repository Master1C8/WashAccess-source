#if TEST_BUILD
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using com.gatordragongames.washnwalk.tools;
using Visit=WalkNWashSceneState.DragonState;

public sealed partial class WashAccess
{
    static readonly bool fourTest=Environment.GetEnvironmentVariable("WASH_FOUR_KEYS")=="1";
    public static bool StopAfterRyan(){
        if(!fourTest||!walk)return false;
        Debug.Log("[four] saved and stopped levelIndex="+WalkNWashSceneState.CurrentLevel);
        Application.Quit();return true;
    }
    int trial,attempts;
    bool checkedDone,checkedRinse;
    float lastTrialClean,lastTrialFoam;

    float trialAt,trialLog;
    string answer;
    void FourTrial(List<Key> keys){
        void Send(Key key,float delay=.25f){
            if(key!=Key.None)keys.Add(key);
            trial++;trialAt=Now+delay;
        }
        void Fail(string reason){Debug.LogError("[four] FAIL "+reason);Application.Quit();}
        if(speech.Current?.Kind==Cue.Invitation&&Playing()){
            if(heardOffer==null){
                heardOffer=speech.Current.Text==WindowPrompt?"window":WalkNWashSceneState.GetLevelDone()?"done":"wash";
                talkAt=Now;
                Debug.Log("[four] voice start "+heardOffer);
            }
            return;
        }
        if(heardOffer!=null){
            Debug.Log($"[four] voice idle {heardOffer} elapsed={Now-talkAt:F2}");
            heardOffer=null;
        }
        if(Now<trialAt)return;
        if(trial<4){
            // F1 and F2 must work even if the pointer cleared selection.
            // The existing menu driver restores focus with Tab before confirming.
            if(!welcomed)return;
            if(trial==1&&!lastSpeech.StartsWith(KeyGuide)){Fail("menu guide");return;}
            Send(new[]{Key.F1,Key.F2,Key.F3,Key.F4}[trial]);return;
        }
        if(trial==4){
            if(!lastSpeech.StartsWith(ManualOnly)){Fail("protected menu");return;}
            Debug.Log("[four] menu protected");Send(Key.None);return;
        }
        if(menu!="Menu_Unpaused"){Drive(keys);return;}
        if(!ToolManager.IsValid()||!look)return;
        var state=WalkNWashSceneState.GetDragonState();
        if(Now>trialLog){
            trialLog=Now+2;
            Debug.Log($"[four] trial={trial} state={state} active={press.Active} action={stepNow?.kind} site={passIndex} foam={soap:F5} pos={LookController.GetLookPosition()} steer={steering} clean={clean:F5}");
        }
        // Unity may deliver one more LateUpdate after the synchronous save.
        // The index has advanced but the first visitor is still in Exited.
        if(!VisitDeadline.RyanFrame(WalkNWashSceneState.CurrentLevel,state==Visit.Exited)){
            Fail("wrong visit");return;
        }
        if(state==Visit.Exited)return;
        if(trial==5&&state!=Visit.WaitingToBeLetIn)return;
        if(trial<=7){Send(new[]{Key.F1,Key.F2,Key.F3}[trial-5]);return;}
        if(trial==8){Send(Key.F4,.3f);return;}
        if(trial==9){
            if(!press.Active){Fail("tap lost");return;}
            Send(Key.A);return;
        }
        if(trial==10){
            if(press.Active||forwardStep||steering!=Vector2.zero){Fail("manual override");return;}
            Debug.Log("[four] manual takeover");Send(Key.F4);return;
        }
        if(trial==11){
            if(!DialogCommands.IsDialogueRunning){
                if(!press.Active&&state==Visit.WaitingToBeLetIn)Fail("window");
                return;
            }
            Send(Key.F1);return;
        }
        bool choice=selected&&selected.GetComponent<Yarn.Unity.OptionItem>()&&focus!="";
        if(trial==12){
            if(choice){answer=focus;Send(Key.F1);return;}
            Tap(keys,Key.Period,.38f);return;
        }
        if(trial==13){Send(Key.F4,.65f);return;}
        if(trial==14){
            if(!choice||focus!=answer||press.Active){Fail("choice");return;}
            Debug.Log("[four] choice protected");Send(Key.Enter,.45f);return;
        }
        if(DialogCommands.IsDialogueRunning){
            Tap(keys,choice?Key.Enter:Key.Period,.38f);return;
        }
        if(!OnFloor())return;
        if(trial==15){Send(Key.F3);return;}
        if(trial==16){Send(Key.F4);return;}
        if(trial==17){
            if(state==Visit.WaitingOnIntroDialogue&&!press.Active){Fail("gate");return;}

            if(state==Visit.WaitingOnBeingWashed)Send(Key.F2,.6f);
            return;
        }
        if(trial==18){Send(Key.F3);return;}
        if(trial==19){
            if(press.Active&&press.Chaining){Send(Key.None);return;}
            keys.Add(Key.F4);return;
        }
        if(trial==20){
            if(press.Active||usingController){Fail("hold release");return;}
            Debug.Log("[four] hold released");Send(Key.F3);return;
        }
        if(trial==21){
            if(clean>0&&soap>0&&ToolManager.GetCurrentTool().GetModel() is ToolModelSponge){
                Debug.Log($"[four] washed clean={clean:F5} foam={soap:F5}");Send(Key.None);return;
            }
            if(!press.Active&&virtualKeys.f4Key.isPressed&&!virtualKeys.f4Key.wasPressedThisFrame){Fail("chain "+lastSpeech);return;}
            keys.Add(Key.F4);return;
        }
        if(trial==22){
            if(press.Active||usingController||forwardStep||travelStep!=Vector2.zero||crouchStep){Fail("wash release");return;}
            Send(Key.F2);return;
        }
        if(state==Visit.WalkingToExit)return;
        if(state==Visit.WaitingOnBeingWashed){
            if(!checkedRinse&&WalkNWashSceneState.GetHighestPriorityEvaluation()==LevelEvaluator.Evaluation.SOAPY){
                checkedRinse=true;
                Debug.Log($"[four] rinsing clean={clean:F5} foam={soap:F5}");
            }
            if(!checkedDone&&WalkNWashSceneState.GetLevelDone()){
                checkedDone=true;
                Debug.Log($"[four] game DONE clean={clean:F5} foam={soap:F5}");
            }
            if(clean>lastTrialClean+.005f||checkedRinse&&soap<lastTrialFoam-.005f){
                attempts=0;lastTrialClean=clean;lastTrialFoam=soap;
            }
        }
        if(press.Active||virtualKeys.f4Key.wasPressedThisFrame){keys.Add(Key.F4);return;}
        if(virtualKeys.f4Key.isPressed){trialAt=Now+.3f;return;}
        if(trial==23){
            if(++attempts>8){Fail("no progress "+lastSpeech);return;}
            Send(Key.F3,.35f);return;
        }
        trial=23;
        if(offered?.kind==Work.Manual){trialAt=Now+.7f;return;}
        keys.Add(Key.F4);
    }
}
#endif
