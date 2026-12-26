#if TEST_BUILD
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using com.gatordragongames.washnwalk.tools;
using Step=WalkNWashSceneState.DragonState;

public sealed partial class WashAccess
{
    Keyboard virtualKeys;
    float pressAt,logAt,holdUntil;
    bool washed;
    static readonly bool campaign=Environment.GetEnvironmentVariable("WASH_CAMPAIGN")=="1";
    static readonly bool rackTest=Environment.GetEnvironmentVariable("WASH_RACK")=="1";
    int rackPhase;
    static readonly bool bucketTest=Environment.GetEnvironmentVariable("WASH_BUCKET")=="1";
    static readonly bool spongeTest=Environment.GetEnvironmentVariable("WASH_SPONGE")=="1";
    bool askedBucketTarget;
    float nextArrivalReport,arrivalGameTime,arrivalWallTime;
    bool ranDry,askedContact,askedReach;
    bool askedForecast,askedSplash;
    static readonly bool stoolTest=Environment.GetEnvironmentVariable("WASH_STOOL")=="1";
    bool listedStools;
    bool inventoryLogged;
    static readonly bool settingsTrial=Environment.GetEnvironmentVariable("WASH_SAVE_TEST")=="1";
    static readonly bool soundTest=Environment.GetEnvironmentVariable("WASH_SOUND")=="1";
    float soundStart;
    bool soundMuted;
    int soundPhase;
    readonly float[] soundSamples=new float[1024];
    float breathPeak,chestPeak,tailTravel;
    Vector3 tailOrigin;
    static readonly bool spinnerTest=Environment.GetEnvironmentVariable("WASH_SPINNER")=="1";
    bool sawSpinner,removalScan;
    bool checkedBasket,scannedFood;
    bool stationReport;
    float spinTime;
    static readonly bool inventoryTest=Environment.GetEnvironmentVariable("WASH_INVENTORY")=="1";
    void LogInventory(){
        inventoryLogged=true;
        Debug.Log($"[inventory] index={WalkNWashSceneState.CurrentLevel} tools="+string.Join(",",Resources.FindObjectsOfTypeAll<Tool>().Select(t=>t.name).Distinct()));
        var flow=(LevelFlow)typeof(WalkNWashSceneState).GetField("levelFlow",hidden).GetValue(FindFirstObjectByType<WalkNWashSceneState>());
        for(int i=0;i<flow.GetLevelCount();i++)Debug.Log($"[inventory] shift={i+1} flags="+string.Join(",",flow.GetSetFlags(i)??Array.Empty<string>()));
        foreach(var a in FindObjectsByType<Interactable>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
            if(a is InteractableToolEquip e){
                var name=NameOf((Tool)equipped.GetValue(e));
                Debug.Log($"[inventory] {name} {e.name} {e.transform.position} active={e.isActiveAndEnabled} placed={e.placedModelActive} flag={placeFlag.GetValue(e)} trash={typeof(InteractableToolEquip).GetField("eatsPlacedTools",hidden).GetValue(e)}");
            }else Debug.Log($"[inventory] {a.GetType().Name} {a.name} {a.transform.position} active={a.isActiveAndEnabled}");
        }
    }
    int kitPhase;
    float kitAt;
    static readonly bool jukeTest=Environment.GetEnvironmentVariable("WASH_JUKE")=="1";
    static readonly bool deliveryTest=Environment.GetEnvironmentVariable("WASH_DELIVERY")=="1";
    bool loggedShipment;
    static readonly bool insertFirst=Environment.GetEnvironmentVariable("WASH_INSERT_FIRST")=="1";
    bool putBackEarly,scannedCrate;
    int switches;
    bool waterOff;
    float jukeAt;
    static readonly bool phoneTest=Environment.GetEnvironmentVariable("WASH_PHONE")=="1";
    bool phoneListed,phoneAnswered;
    float phoneAimAt;
    int stoolPhase;
    float stoolAt;
    bool listedBuckets;
    readonly HashSet<InteractableToolEquip> heardPlaces=new HashSet<InteractableToolEquip>();
    float fullSince;
    float surveyStarted;
    bool checkedBucket;
    static readonly bool replayEnd=Environment.GetEnvironmentVariable("WASH_REPLAY_END")=="1";
    static bool mountTest=>campaign||phoneTest?itemLevel==7:singleMount;
    static readonly bool singleMount=Environment.GetEnvironmentVariable("WASH_MOUNT")=="1";
    static readonly bool checkDenial=Environment.GetEnvironmentVariable("WASH_DENIAL")=="1";
    bool nextVisitor,removedStation;
    bool stationChecked;
    static readonly bool climbTest=Environment.GetEnvironmentVariable("WASH_CLIMB")=="1";
    int climbPhase;
    float jumpAt,climbAt;
    void TryClimb(List<Key> keys,Quaternion rot){
        keys.Add(Key.LeftBracket);
        if(!walker||lowPoint<0)return;
        var feet=walker.SurfacePosition;
        var diff=climbPoint-feet;diff.y=0;
        if(Now>logAt){
            Debug.Log($"[climb] phase={climbPhase} feet={feet} goal={climbPoint} mount={walker.HasMount} ground={walker.IsGrounded}");
            logAt=Now+.6f;
        }
        if(aboard&&climbPhase==0){climbPhase=1;keys.Add(Key.RightBracket);}
        if(climbTest&&aboard&&climbPhase==1&&feet.y>2.6f&&atCenter&&walker.HasMount&&walker.IsGrounded){
            Debug.Log("[climb] reached back");climbPhase=2;climbAt=Now;keys.Add(Key.RightBracket);
        }
        if(climbPhase==2){
            if(Now<climbAt+1)return;
            keys.Add(Key.RightShift);
            if(aboard&&walker.HasMount&&feet.z< -3){
                Debug.Log("[climb] returned to tail");climbPhase=3;
            }
            if(!aboard)climbPhase=1;
        }
        if(climbPhase==3){
            if(!aboard&&walker.IsGrounded){Debug.Log("[climb] landed");Application.Quit();return;}
            MoveTo(keys,new Vector2(-1,0),rot);
            return;
        }
        var travel=new Vector2(diff.x,diff.z);
        var speed=walker.LinearVelocity;
        if(!walker.IsGrounded)travel-=new Vector2(speed.x,speed.z)*.25f;
        if(travel.magnitude>.12f)MoveTo(keys,travel,rot);
        if(walker.IsGrounded&&Now>jumpAt&&(aboard?climbPoint.y-feet.y>.38f:diff.magnitude<(HighVisit?1.7f:1.35f))){
            keys.Add(Key.Space);jumpAt=Now+.8f;
        }
    }
    static readonly bool resumeVisit=campaign&&Environment.GetEnvironmentVariable("WASH_RESUME_VISIT")!=null;
    static int itemLevel=campaign?(resumeVisit?int.Parse(Environment.GetEnvironmentVariable("WASH_RESUME_VISIT")):0):int.Parse(Environment.GetEnvironmentVariable("WASH_ITEMS")??"-1");
    static bool itemTest=>itemLevel==1||itemLevel==4||itemLevel==5;
    bool itemsFinished;
    static readonly bool manualTest=Environment.GetEnvironmentVariable("WASH_MANUAL")=="1";
    bool approached,reported;
    bool reportedProgress;
    void TryManual(List<Key> keys,Vector3 pos,Quaternion rot){
        if(!taskModel)return;
        if(!TaskAvailable()){Debug.Log("[manual] unavailable");Application.Quit();return;}
        if(manualDone){
            if(!manualPending&&taskModel.GetCummed()){
                Debug.Log("[manual] sequence finished");
                Application.Quit();
            }
            return;
        }
        if(!manualSelected){keys.Add(Key.LeftShift);Tap(keys,Key.Comma,.2f);return;}
        keys.Add(Key.Slash);
        var point=taskPoint;
        var diff=point-pos;
        var angle=Quaternion.LookRotation(diff).eulerAngles;
        float yaw=Mathf.DeltaAngle(rot.eulerAngles.y,angle.y),pitch=Mathf.DeltaAngle(rot.eulerAngles.x,angle.x);
        if(Now>logAt){
            TaskRay(pos,rot*Vector3.forward,out var hit);
            Debug.Log($"[manual] pos={pos} target={point} clear={taskClear} ready={ready} contact={manualContact} ray={hit.collider} {hit.point}");logAt=Now+2;
        }
        if(!approached){
            var travel=new Vector2(-2.5f-pos.x,-.1f-pos.z);
            if(travel.magnitude>.33f){MoveTo(keys,travel,rot);return;}
            approached=true;
        }
        keys.Add(Key.LeftCtrl);
        if(manualContact){
            keys.Add(Key.E);
            if(!reported&&TaskCharge()>.2f){keys.Add(Key.P);reported=true;}
            if(!reportedProgress&&ManualProgress()>.25f){keys.Add(Key.P);reportedProgress=true;}
            return;
        }
        if(ready){keys.Add(Key.E);return;}
        if(!taskClear&&diff.magnitude>.65f&&Mathf.Abs(yaw)<15)keys.Add(Key.W);
        if(Mathf.Abs(yaw)<10&&Mathf.Abs(pitch)<10)keys.Add(Key.LeftAlt);
        if(Mathf.Abs(yaw)>1)keys.Add(yaw>0?Key.L:Key.J);
        if(Mathf.Abs(pitch)>1)keys.Add(pitch>0?Key.K:Key.I);
    }
    static readonly bool poseTest=Environment.GetEnvironmentVariable("WASH_POSE")=="1";
    static readonly bool petTest=Environment.GetEnvironmentVariable("WASH_PET")=="1";
    static readonly bool sprayTest=Environment.GetEnvironmentVariable("WASH_SPRAY")=="1";
    static readonly bool singlePicnic=Environment.GetEnvironmentVariable("WASH_PICNIC")=="1";
    static bool picnicTest=>campaign?itemLevel==9:singlePicnic;
    readonly HashSet<string> fed=new HashSet<string>();
    string previousFood;
    int mealsStarted,mealsEnded;
    void CheckEgg(DragonBarker owner,DragonBark from,DragonBark to){
        if(to is DragonBarkOviposition)mealsStarted++;
        if(from is DragonBarkOviposition)mealsEnded++;
    }
    DragonBarkFeaturePlapResponse faceSpray;
    float sprayUntil;
    void TrySpray(List<Key> keys,Vector3 pos,Quaternion rot,Tool tool){
        if(!poseOwner)return;
        if(!faceSpray){
            faceSpray=poseOwner.GetDragonDescriptor().GetComponentsInChildren<DragonBarkFeaturePlapResponse>().First(z=>PoseId(z)=="Sputter");
            DragonBarkMachine.barkTransitionFromTo+=(owner,from,to)=>{
                if(owner==poseOwner&&PoseId(to)=="ShakeWater")sprayUntil=Now+1;
            };
        }
        if(sprayUntil>0){
            if(Now>sprayUntil)Application.Quit();
            else if(Now>sprayUntil-.5f){keys.Add(Key.RightShift);keys.Add(Key.V);}
            return;
        }
        var travel=new Vector2(-.4f-pos.x,5.3f-pos.z);
        if(pos.z<3)travel.x=-3.2f-pos.x;
        if(travel.magnitude>.55f){MoveTo(keys,travel,rot);return;}
        var p=faceSpray.Anchors[0].transform.position;
        var off=(Vector2)offset.GetValue(tool.GetModel());
        var aim=rot*Quaternion.Euler(-off.y,off.x,0);
        var v=SprayAim(Quaternion.Inverse(aim)*(p-pos),p);
        float yaw=Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg,pitch=-Mathf.Asin(v.normalized.y)*Mathf.Rad2Deg;
        if(Mathf.Abs(yaw)>1)keys.Add(yaw>0?Key.L:Key.J);
        if(Mathf.Abs(pitch)>1)keys.Add(pitch>0?Key.K:Key.I);
        if(Mathf.Abs(yaw)<12&&Mathf.Abs(pitch)<12)keys.Add(Key.Enter);
        if(Now>logAt){Debug.Log($"[spray] {pos} -> {p} {yaw:F1}/{pitch:F1}");logAt=Now+1;}
    }
    float petUntil;
    bool petSucceeded;
    void TryPet(List<Key> keys,Vector3 pos,Quaternion rot){
        if(!headRub||chosen!=headRub){Tap(keys,Key.Comma,.16f);return;}
        keys.Add(Key.Slash);
        ClosestZone(pos,out var point,headRub);
        var diff=point-pos;
        var angle=Quaternion.LookRotation(diff).eulerAngles;
        float yaw=Mathf.DeltaAngle(rot.eulerAngles.y,angle.y),pitch=Mathf.DeltaAngle(rot.eulerAngles.x,angle.x);
        if(Now>logAt){Debug.Log($"[pet] pos={pos} target={point} ready={ready} contact={touchingHead} hearts={heartSeen}");logAt=Now+1;}
        petSucceeded|=heartSeen;
        if(petSucceeded&&Now>petUntil){
            if(!touchingHead)Application.Quit();
            return;
        }
        if(Now<petUntil){
            keys.Add(Key.E);
            keys.Add(Key.LeftAlt);
            keys.Add(Mathf.Sin(Now*9)>0?Key.J:Key.L);
            return;
        }
        if(ready&&Now>pressAt){
            keys.Add(Key.E);petUntil=Now+2;pressAt=petUntil+.6f;return;
        }
        if(diff.magnitude>1.8f&&Mathf.Abs(yaw)<20)keys.Add(Key.W);
        if(Mathf.Abs(yaw)<10&&Mathf.Abs(pitch)<10)keys.Add(Key.LeftAlt);
        if(Mathf.Abs(yaw)>1)keys.Add(yaw>0?Key.L:Key.J);
        if(Mathf.Abs(pitch)>1)keys.Add(pitch>0?Key.K:Key.I);
    }
    int posePhase;
    bool poseEnded,poseStarted;
    static readonly bool allPoses=Environment.GetEnvironmentVariable("WASH_ALL_POSES")=="1";
    static readonly (string id,float x,float z)[] poseRoute={
        ("footraise/LeftFront",-1.72f,1),("Kneel",-1.25f,2.6f),
        ("footraise/LeftBack",-1.7f,-1.25f),("TailRaise",-1.6f,-2.2f),
        ("rollover",-1.6f,0),("footraise/RightFront",1.7f,1.25f),
        ("footraise/RightBack",1.7f,-1.25f),("SitDown",0,-.5f)
    };
    float poseWait;
    void ObservePose(DragonBarker owner,DragonBark from,DragonBark to){
        if(owner==poseOwner&&PoseId(to)==poseRoute[posePhase/2].id)poseStarted=true;
        if(owner==poseOwner&&PoseId(from)==poseRoute[posePhase/2].id)
            poseEnded=true;
    }
    void TryPose(List<Key> keys,Vector3 pos,Quaternion rot){
        if(petTest&&posePhase==3){TryPet(keys,pos,rot);return;}
        if(petTest&&posePhase==0&&pos.z>.7f)posePhase=2;
        if(posePhase%2!=0){
            if(!poseEnded&&Now<poseWait+(poseStarted?60:2))return;
            DragonBarkMachine.barkTransitionFromTo-=ObservePose;
            if(!poseStarted){posePhase--;poseWait=Now+.4f;return;}
            if(!poseEnded){Debug.Log("[pose] missed "+poseRoute[posePhase/2].id);Application.Quit();return;}
            posePhase++;
            poseWait=Now+.5f;
            if(posePhase==(allPoses?poseRoute.Length*2:4)){Debug.Log("[pose] finished "+posePhase/2);Application.Quit();}
            return;
        }
        var goal=poseRoute[posePhase/2];
        var dest=new Vector2(goal.x,goal.z);
        if(posePhase==0&&pos.z<-.5f)dest.x=-2.65f;
        if(goal.x>0&&Cross(keys,pos,rot,goal.x))return;
        var travel=dest-new Vector2(pos.x,pos.z);
        if(Now>logAt&&travel.magnitude>.25f){Debug.Log($"[pose] {goal.id} moving {pos}");logAt=Now+2;}
        bool sit=goal.id=="SitDown";
        if(sit){
            if(!aboard&&pos.z> -3.5f){MoveTo(keys,new Vector2(2.6f-pos.x,-5-pos.z),rot);return;}
            if(!aboard||walker.SurfacePosition.y<2.6f||pos.z< -1.25f){TryClimb(keys,rot);return;}
        }else if(travel.magnitude>.25f){
            MoveTo(keys,travel,rot);
            return;
        }
        if(!chosen||PoseId(chosen)!=goal.id){
            Tap(keys,Key.Comma,.15f);return;
        }
        keys.Add(Key.Slash);
        if(sit||goal.id.StartsWith("footraise"))keys.Add(Key.LeftCtrl);
        var point=poseAim;
        var angle=Quaternion.LookRotation(point-pos).eulerAngles;
        float yaw=Mathf.DeltaAngle(rot.eulerAngles.y,angle.y),pitch=Mathf.DeltaAngle(rot.eulerAngles.x,angle.x);
        if(Now>logAt){Debug.Log($"[pose] pos={pos} point={point} yaw={yaw} pitch={pitch} ready={ready}");logAt=Now+1;}
        if(ready&&Now>pressAt&&Mathf.Abs(yaw)<6){
            poseWait=Now;
            poseStarted=poseEnded=false;
            DragonBarkMachine.barkTransitionFromTo+=ObservePose;
            Debug.Log($"[pose] press {goal.id} {pos}");
            keys.Add(Key.E);holdUntil=Now+.115f;posePhase++;return;
        }
        if(Mathf.Abs(yaw)<10&&Mathf.Abs(pitch)<10)keys.Add(Key.LeftAlt);
        if(Mathf.Abs(yaw)>1)keys.Add(yaw>0?Key.L:Key.J);
        if(Mathf.Abs(pitch)>1)keys.Add(pitch>0?Key.K:Key.I);
    }
    static readonly bool singleShift=Environment.GetEnvironmentVariable("WASH_SHIFT")=="1";
    static bool shiftTest=>campaign?!mountTest&&!picnicTest:singleShift;
    float maxSoap;
    Vector3 lastPos;
    float moved;
    float headingError=180;
    Transform headingGoal;
    float visitStarted;
    readonly VisitDeadline deadline=new VisitDeadline();
    bool picnicConfirmed;
    void NextVisit(){
        Debug.Log($"[campaign] exited index={itemLevel}");
        itemLevel++;
        var saved=SaveManager.Load();
        if(!saved.HasValue||saved.Value.levelIndex!=itemLevel){
            Debug.LogError($"[campaign] unexpected save after shift {itemLevel}");
            Application.Quit();
            return;
        }
        Debug.Log($"[campaign] saved levelIndex={saved.Value.levelIndex}");
        if(resumeVisit&&System.Environment.GetEnvironmentVariable("WASH_ONE_VISIT")=="1"){
            Application.Quit();return;
        }
        departed=done=washed=crossing=tailApproach=onBack=itemsFinished=false;
        station=around=climbPhase=bucketStep=0;
        highWaterMark=high=beganWash=maxSoap=0;
        arrivalWallTime=nextArrivalReport=nextReport=jumpAt=backSince=holdUntil=pressAt=0;
        approached=reported=reportedProgress=false;
        radarPoint=null;
        radarAt=-10;
        mark=null;
        moved=Now;
        deadline.Reset();
        visitStarted=Now-started;
    }
    void WalkTick(float elapsed){
#if MOVIE_BUILD
        if(legMovie)elapsed=Mathf.Max(0,elapsed-115); // extend watchdog only
#endif
#if DEMO_BUILD
        if(!DemoTick())return;
#else
        // Under load a fresh profile can take over 105 seconds just to open the gate.
        float budget=fourTest?680:soundTest?240:phoneTest?280:replayEnd?150:shiftTest?(itemLevel>=14?980:530):
            mountTest?(checkDenial?460:350):allPoses||picnicTest?260:itemTest||manualTest?210:poseTest||climbTest?160:105;
#if MOVIE_BUILD
        if(lesson)budget=1600;
#endif
        var state=WalkNWashSceneState.GetDragonState();
        int milestone=!campaign?0:state==Step.WalkingToExit?3:state==Step.WaitingOnExitButton?2:done?1:0;
        float idle=campaign&&shiftTest&&beganWash>0&&highWaterMark>0?Now-lastGain:float.PositiveInfinity;
        if(!departed&&deadline.Expired(elapsed-visitStarted,budget,milestone,idle)){
            Debug.LogError($"[watchdog] visit index={itemLevel} elapsed={elapsed-visitStarted:F1} state={state} done={done} clean={clean:F4} soap={soap:F4}");
            Application.Quit();return;
        }
#endif
        if(virtualKeys==null){
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            virtualKeys=InputSystem.AddDevice<Keyboard>();
        }
        var keys=new List<Key>();
#if MOVIE_BUILD
        if(lesson)LessonKeys(keys);
        else if(recording&&Now<movieWait)moved=Now;
        else
#endif
#if DEMO_BUILD
        if(demoPaused||demoDone||!demoCheck&&DialogCommands.IsDialogueRunning&&(Busy()||announceAt>0)){moved=Now;}
        else
#endif
        if(fourTest)FourTrial(keys);
        else if(talkTest&&Busy())moved=Now;
        else if(uiTest)MenuTest(keys);
        else if(Now<holdUntil)keys.Add(Key.E);
        else Drive(keys);
#if MOVIE_BUILD
        MovieKeys(keys);
#endif
        InputSystem.QueueStateEvent(virtualKeys,new KeyboardState(keys.ToArray()));
    }
    void Tap(List<Key> keys,Key key,float delay=.5f){
        if(Now<pressAt)return;
        keys.Add(key);
        pressAt=Now+delay;
    }
    void Drive(List<Key> keys){
        if(campaign&&departed)NextVisit();
        if(campaign||replayEnd||shiftTest&&itemLevel==14){
            if(activeScene=="EndScene"){
                if(hintAt==0){Debug.Log("[campaign] credits");Application.Quit();}
                return;
            }
            if(activeScene.StartsWith("SexScene")){
                if(selected&&focus!=""&&selected.GetComponent<Yarn.Unity.OptionItem>()){
                    var options=Controls().OfType<Yarn.Unity.OptionItem>().ToArray();
                    Tap(keys,options.Length>1&&options[0].gameObject==selected.gameObject?Key.Tab:Key.Enter,.5f);
                }
                else if(DialogCommands.IsDialogueRunning)Tap(keys,Key.Period,.5f);
                else if(continueKey!=Key.None&&hintAt==0)keys.Add(continueKey);
                return;
            }
            if(!campaign&&departed){
                if(!finalExitLogged){Debug.Log("[shift] visitor exited");finalExitLogged=true;}
                return;
            }
            if(itemLevel>=15)return;
        }
        if(menu!="Menu_Unpaused"){
            if(listed!=menu){listed=menu;pressAt=Now+.85f;}
            if(selected&&new[]{"AcceptButton","Accept","LoadSlot1","NewGame","Continue","Play"}.Contains(selected.name))
                Tap(keys,Key.Enter,.85f);
            else if(menu=="Menu_IntroSettings"||menu=="Menu_AdultWarning"||menu=="Menu_Main"||menu=="Menu_SlotsLoad")Tap(keys,Key.Tab,.35f);
            else if(Now>logAt){Debug.Log("[walk] menu "+menu+" focus "+focus);logAt=Now+1;}
            return;
        }
        if(replayEnd)return;
        if(shiftTest&&departed){Debug.Log("[shift] visitor exited");Application.Quit();return;}
        if(picnicTest&&departed){Debug.Log("[picnic] visitor exited");Application.Quit();return;}
        if(mountTest&&departed&&!nextVisitor){
            Debug.Log("[mount] visitor exited");
            if(!checkDenial){Application.Quit();return;}
            nextVisitor=true;mark=null;moved=Now;
        }
        if(!ToolManager.IsValid()||!look||!WalkNWashSceneState.TryGetActiveDragon(out _))return;
        if(phoneTest&&!phoneListed){
            phoneListed=true;
            var flow=(LevelFlow)typeof(WalkNWashSceneState).GetField("levelFlow",hidden).GetValue(FindFirstObjectByType<WalkNWashSceneState>());
            for(int i=0;i<flow.GetLevelCount();i++)Debug.Log($"[phone] level={i} node={flow.GetPhoneDialog(i)}");
            foreach(var p in FindObjectsByType<InteractablePhone>(FindObjectsSortMode.None))
                Debug.Log($"[phone] {p.transform.position} {p.name}");
            Debug.Log($"[phone] expected={WalkNWashSceneState.GetPhoneDialog()}");
            keys.Add(Key.Quote);return;
        }
        if(DialogCommands.IsDialogueRunning){
            if(phoneTest)phoneAnswered=true;
            moved=Now;
            Tap(keys,selected&&focus!=""&&selected.GetComponent<Yarn.Unity.OptionItem>()?Key.Enter:Key.Period,.4f);
            return;
        }
        if(!MenuManager.actions.Player.enabled)return;
        if(phoneTest&&!Delivery()){
            if(phoneAnswered){
                if(!ringing&&!landmark){Debug.Log("[phone] finished");Application.Quit();}
                return;
            }
            if(!ringing){
                Time.timeScale=WalkNWashSceneState.GetDragonState()==Step.WaitingToBeLetIn?6:1;
                moved=Now;return;
            }
            Time.timeScale=1;
            if(!landmark||!landmark.GetComponent<InteractablePhone>()){Tap(keys,Key.Quote);moved=Now;return;}
        }
        var step=WalkNWashSceneState.GetDragonState();
        if((campaign||bucketTest)&&step==Step.WalkingToWindow&&Now>=nextArrivalReport){
            if(arrivalWallTime>0&&Now-arrivalWallTime>=5&&Time.time-arrivalGameTime<.05f&&Time.timeScale==1){
                Debug.LogError($"[clock] stalled wall={Now-arrivalWallTime:F2} game={Time.time-arrivalGameTime:F4} delta={Time.unscaledDeltaTime:F6}");
                Application.Quit();
                return;
            }
            arrivalWallTime=Now;
            arrivalGameTime=Time.time;
            nextArrivalReport=Now+5;
            var actor=FindFirstObjectByType<DragonCharacterController>();
            if(actor)Debug.Log($"[arrival] t={Time.time:F1} pos={actor.dragonAnimator.transform.position} scale={Time.timeScale} fps={1/Time.unscaledDeltaTime:F1}");
        }
#if MOVIE_BUILD
        if(step==Step.WaitingOnBeingWashed&&!recording)StartCoroutine(RecordGame());
        if(legMovie&&recording&&Now<movieWait){moved=Now;return;}
#endif
        if(soundTest&&step==Step.WaitingOnBeingWashed&&WalkNWashSceneState.TryGetActiveDragon(out var visitor)&&visitor.skin){
            if(soundStart==0){
                soundStart=Now;
                Debug.Log($"[sound] skin={visitor.skin} root={visitor.skin.transform.root.name} head={visitor.headTransform} descriptor={visitor.barker.GetDragonDescriptor()}");
                Debug.Log("[bones] "+string.Join(",",visitor.skin.bones.Where(b=>b).Select(b=>b.name)));
                Debug.Log("[clips] "+string.Join(",",Resources.FindObjectsOfTypeAll<AudioClip>().Select(c=>c.name).Where(n=>System.Text.RegularExpressions.Regex.IsMatch(n,"breath|inhale|exhale|snor|wing|tail|rub|slosh|scale|purr|growl|drip|splash|rustle|flap",System.Text.RegularExpressions.RegexOptions.IgnoreCase))));
                foreach(var a in visitor.barker.GetDragonDescriptor().GetComponentsInChildren<AudioSource>(true))
                    Debug.Log($"[source] {a.name} {a.clip} loop={a.loop} blend={a.spatialBlend}");
            }
            if(!air||!joints[3])return;
            if(soundPhase==0){tailOrigin=joints[3].position;soundPhase++;}
            var breath=room[(int)Layer.Breath];
            var chest=room[(int)Layer.Chest];
            float Peak(AudioSource source){
                source.GetOutputData(soundSamples,0);
                float peak=0;
                foreach(var sample in soundSamples)peak=Mathf.Max(peak,Mathf.Abs(sample));
                return peak;
            }
            breathPeak=Mathf.Max(breathPeak,Peak(breath));
            chestPeak=Mathf.Max(chestPeak,Peak(chest));
            tailTravel=Mathf.Max(tailTravel,Vector3.Distance(joints[3].position,tailOrigin));
            if(Now-soundStart>soundPhase+.3f){
                switch(soundPhase++){
                    case 1:case 2:case 3:keys.Add(Key.F6);break;
                    case 4:case 5:case 6:keys.Add(Key.F7);break;
                    case 7:
                        Debug.Log($"[acoustics] peak={echoPeak:F6} delaySamples={maxWallDelay} chestFollow={maxChestWeight:F2} closed={sawGateClosed} open={sawGateOpen} cutoff={gateFilter.cutoffFrequency:F0}");
                        Debug.Log($"[sound] peak={breathPeak:F5}/{chestPeak:F5} tail={tailTravel:F3} mode={detailMode} room={roomLevel}");
                        if(breathPeak>0&&chestPeak>0&&breath.spatialBlend==1&&joints.All(t=>t)&&
                           Vector3.Distance(breath.transform.position,joints[0].position)<.01f&&
                           detailMode==0&&roomLevel==1&&soundMuted)Debug.Log("[sound] passed");
                        if(settingsTrial)keys.Add(Key.F6);else Application.Quit();
                        break;
                    case 8:
                        Debug.Log($"[settings] leaving detail={detailMode} room={roomLevel}");
                        Application.Quit();break;
                }
            }
            if(roomLevel==0&&room.All(s=>!s.isPlaying))soundMuted=true;
            moved=Now;return;
        }
        if(!inventoryLogged&&(inventoryTest||itemTest&&step==Step.WaitingOnBeingWashed)){
            LogInventory();
            if(inventoryTest){Application.Quit();return;}
        }
        if(deliveryTest&&!loggedShipment&&Delivery()){
            loggedShipment=true;
            foreach(var c in FindObjectsByType<InteractableCrate>(FindObjectsSortMode.None)){
                Debug.Log($"[delivery] {c.name} pos={c.transform.position} hand={c.interactsWithHand}");
                foreach(var e in c.GetComponentsInChildren<InteractableToolEquip>(true))
                    Debug.Log($"[delivery] child {e.name} {NameOf((Tool)equipped.GetValue(e))}");
            }
            foreach(var e in FindObjectsByType<InteractableToolEquip>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
                string label=NameOf((Tool)equipped.GetValue(e));
                if(label is "Лом" or "Вставка станка" or "Станок" or "Рама станка")
                    Debug.Log($"[delivery] {label} {e.name} pos={e.transform.position}");
            }
        }
        if(deliveryTest&&loggedShipment&&WalkNWashSceneState.GetFlag("HasMountFrame")&&WalkNWashSceneState.GetFlag("PlacedMount")){
            if(fullSince==0)fullSince=Now;
            if(Now-fullSince>1){Debug.Log("[delivery] stored");Application.Quit();}
            return;
        }
        if(stoolTest&&!listedStools){
            listedStools=true;
            foreach(var eq in FindObjectsByType<InteractableToolEquip>(FindObjectsSortMode.None)){
                if(NameOf((Tool)equipped.GetValue(eq))!="Табурет")continue;
                Debug.Log($"[stool] {eq.name} {eq.transform.position} active={eq.placedModelActive} model={eq.GetPlacedModel()}");
                foreach(var c in eq.GetComponentsInChildren<Collider>(true))Debug.Log($"[stool] {c.name} {c.bounds} layer={c.gameObject.layer} trigger={c.isTrigger}");
            }
        }
        if(bucketTest&&!listedBuckets){
            listedBuckets=true;
            foreach(var eq in FindObjectsByType<InteractableToolEquip>(FindObjectsSortMode.None))
                if(eq.GetPlacedModel() is ToolModelBucket b)Debug.Log($"[bucket] {eq.name} pos={eq.transform.position} model={b.transform.position} placed={eq.placedModelActive}");
            foreach(var tap in FindObjectsByType<InteractableWaterSource>(FindObjectsSortMode.None))Debug.Log($"[bucket] tap {tap.transform.position}");
        }
        if(campaign&&WalkNWashSceneState.CurrentLevel!=itemLevel){
            Debug.LogError($"[campaign] unexpected level {WalkNWashSceneState.CurrentLevel}, expected {itemLevel}");
            Application.Quit();return;
        }
        if(campaign&&step==Step.WaitingOnBeingWashed&&!mountTest&&!picnicTest&&bucketStep==0&&
            FindObjectsByType<InteractableWetSponge>(FindObjectsSortMode.None).Any(x=>x.bucket.fillAmount>.12f)){
            bucketStep=5;
        }
        var tool=ToolManager.GetCurrentTool();
        var pos=LookController.GetLookPosition();
        var rot=LookController.GetLookRotation();
        if(climbTest&&step==Step.WaitingOnBeingWashed){TryClimb(keys,rot);return;}
        if(manualTest&&step==Step.WaitingOnBeingWashed){TryManual(keys,pos,rot);return;}
        if(poseTest&&step==Step.WaitingOnBeingWashed){
            TryPose(keys,pos,rot);return;
        }
        string wanted=step==Step.WaitingToBeLetIn?"Окно":step==Step.WaitingOnIntroDialogue?"Кнопка ворот":
            step==Step.WaitingOnBeingWashed?"Взять: Губка":"";
        var sponge=tool?.GetModel() as ToolModelSponge;
        if(spongeTest&&sponge){
            float fill=(float)water.GetValue(sponge);
            if(askedContact&&fill<=0&&!ranDry){
                ranDry=true;
                Debug.Log("[sponge] depleted");
            }
            if(ranDry&&fill>.95f){
                if(fullSince==0){fullSince=Now;keys.Add(Key.T);}
                if(Now-fullSince>.6f){Debug.Log("[sponge] refilled");Application.Quit();}
                return;
            }
            if(!ranDry&&fill>0&&spongeReachable&&!askedReach){
                askedReach=true;keys.Add(Key.Q);return;
            }
            if(!ranDry&&fill>0&&Now-touched<.25f){
                keys.Add(Key.Enter);
                if(!askedContact&&surfaceText.Contains("Контакт с драконом")){
                    askedContact=true;keys.Add(Key.Q);
                }
                moved=Now;return;
            }
        }
        if(bucketTest&&step==Step.WaitingOnBeingWashed&&!checkedBucket){
            checkedBucket=true;keys.Add(Key.LeftShift);keys.Add(Key.T);return;
        }
        if(bucketTest&&sponge&&(float)water.GetValue(sponge)>.95f){
            if(fullSince==0)fullSince=Now;
            if(Now-fullSince>.6f){
                if(BeaconTrial(keys))return;
                Debug.Log("[bucket] sponge full");Application.Quit();
            }
            return;
        }
        bool rinse=tool?.GetModel() is ToolModelSprayer;
        if(picnicTest&&(step==Step.WaitingOnBeingWashed||step==Step.WaitingOnExitButton)){
            if(previousFood==null)DragonBarkMachine.barkTransitionFromTo+=CheckEgg;
            string held=NameOf(tool);
            if(IsFood(previousFood)&&tool==ToolManager.GetEmptyTool()){
                fed.Add(previousFood);Debug.Log("[picnic] served "+previousFood);
            }
            previousFood=held;
        }
        if(picnicTest&&step==Step.WaitingOnExitButton){
            if(!picnicConfirmed&&fed.Count==4&&mealsStarted==4&&mealsEnded==4){
                picnicConfirmed=true;Debug.Log("[picnic] finished");
            }
            if(Shift(keys,step,tool,sponge,rinse,pos,rot,ref wanted))return;
        }else if(picnicTest&&step==Step.WaitingOnBeingWashed){
            if(!campaign&&basketReady&&fed.Count==0&&tool==ToolManager.GetEmptyTool()){
                if(!checkedBasket){checkedBasket=true;keys.Add(Key.T);return;}
                if(!scannedFood){
                    keys.Add(Key.LeftShift);keys.Add(Key.R);
                    if(heardTarget){keys.Add(Key.O);scannedFood=true;}
                    else{
                        keys.Add(Key.L);
                        float tilt=Mathf.DeltaAngle(rot.eulerAngles.x,50);
                        if(Mathf.Abs(tilt)>3)keys.Add(tilt>0?Key.K:Key.I);
                    }
                    moved=Now;return;
                }
            }
            var goal=landmark?landmark.GetComponent<InteractableToolEquip>():null;
            if(!goal||!goal.isActiveAndEnabled||!(bool)canUse.Invoke(goal,new object[]{tool})||Describe(goal)!=markName){
                if(Now>logAt){
                    Debug.Log($"[picnic] {pos} {previousFood}");logAt=Now+3;
                }
                Tap(keys,Key.Semicolon,.35f);moved=Now;return;
            }
            wanted=markName;
        }else if(spinnerTest&&step==Step.WaitingOnBeingWashed){
            if(NameOf(tool)=="Спиннер"){
                if(spinTime==0)spinTime=Now;
                if(watching)sawSpinner=true;
                if(!sawSpinner){
                    if(pos.z>5||pos.x>2){
                        MoveTo(keys,pos.x>4?new Vector2(4-pos.x,5-pos.z):new Vector2(-pos.x,4-pos.z),rot);
                    }
                    if(Now>logAt){Debug.Log($"[spinner] pos={pos} gaze={gaze} point={LookPointOfInterestSpinner.GetTransform()}");logAt=Now+2;}
                    moved=Now;return;
                }
                if(!landmark||!markName.StartsWith("Вернуть: Спиннер")){Tap(keys,Key.Semicolon,.4f);return;}
                wanted="Вернуть: Спиннер";
            }else if(sawSpinner){Debug.Log("[spinner] returned");Application.Quit();return;}
            else wanted="Взять: Спиннер";
        }else if(jukeTest&&step==Step.WaitingOnBeingWashed){
            if(!rinse)wanted="Взять: Распылитель";
            else if(!landmark||!landmark.GetComponent<InteractableJukebox>()){
                keys.Add(Key.LeftShift);keys.Add(Key.M);moved=Now;
                Debug.Log("[music] pos="+FindFirstObjectByType<InteractableJukebox>().transform.position);
                return;
            }else{
                if(waterOff){Debug.Log("[music] sprayed");Application.Quit();return;}
                if(Time.time<musicReady+.15f){moved=Now;return;}
                wanted="Музыкальный автомат";
                if(switches>=2&&MusicManager.GetMusicEnabled()){
                    if(!nozzle)return;
                    var goalPoint=landmark.position;
                    foreach(var box in FindObjectsByType<HitboxTrigger>(FindObjectsSortMode.None)){
                        if(Vector3.Distance(box.transform.position,landmark.position)>2||!box.TryGetComponent<Collider>(out var shape))continue;
                        goalPoint=shape.bounds.center;
                        if(Now>logAt)Debug.Log($"[music] trigger {box.name} {shape.bounds}");
                    }
                    var correction=SprayCorrection(goalPoint);
                    float h=Mathf.Atan2(correction.x,correction.z)*Mathf.Rad2Deg;
                    float v=Mathf.Asin(correction.normalized.y)*Mathf.Rad2Deg;
                    if(Mathf.Abs(h)>1)keys.Add(h>0?Key.L:Key.J);
                    if(Mathf.Abs(v)>1)keys.Add(v>0?Key.I:Key.K);
                    if(Mathf.Abs(h)+Mathf.Abs(v)<12)keys.Add(Key.LeftAlt);
                    keys.Add(Key.Enter);
                    if(Now>logAt){Debug.Log($"[music] spray pos={pos} target={goalPoint} angle={h}/{v}");logAt=Now+1;}
                    return;
                }
                if(Interactable.GetCachedInteractable() is InteractableJukebox){
                    if(jukeAt==0){keys.Add(Key.Q);jukeAt=Now;return;}
                    if(Now-jukeAt<.45f)return;
                }
            }
        }else if(phoneTest&&!Delivery()){
            wanted="Телефон";
        }else if(stoolTest&&step==Step.WaitingOnBeingWashed){
            if(NameOf(tool)=="Табурет"){
                if(stoolPhase==0){Debug.Log("[stool] picked");stoolPhase=1;}
                if(stoolPhase==2&&Now-stoolAt<.35f)return;
                keys.Add(Key.R);
                if(!heardPlace||StoolPlace(heardPlace)!="перед мордой"){keys.Add(Key.L);return;}
                var targetPos=heardPlace.transform.position-pos;
                var aim=Quaternion.LookRotation(targetPos).eulerAngles;
                float h=Mathf.DeltaAngle(rot.eulerAngles.y,aim.y),v=Mathf.DeltaAngle(rot.eulerAngles.x,aim.x);
                if(Mathf.Abs(h)>2)keys.Add(h>0?Key.L:Key.J);
                if(Mathf.Abs(v)>2)keys.Add(v>0?Key.K:Key.I);
                if(Mathf.Abs(h)<10)keys.Add(Key.LeftAlt);
                if(Interactable.GetCachedInteractable()==heardPlace){
                    if(stoolPhase==1){keys.Clear();keys.Add(Key.Q);stoolPhase=2;stoolAt=Now;}
                    else Tap(keys,Key.E);
                }else if(Mathf.Abs(h)<15)keys.Add(Key.W);
                return;
            }
            if(stoolPhase>=2){
                if(!placedStool||!stoolSupport||!walker)return;
                if(stoolPhase==2){stoolAt=Now;stoolPhase=3;}
                if(Now-stoolAt<.5f)return;
                var feet=walker.SurfacePosition;
                var toSeat=stoolSupport.bounds.center-feet;
                if(Now>logAt){
                    Debug.Log($"[stool] feet={feet} support={stoolSupport.bounds} ground={walker.IsGrounded}");
                    logAt=Now+.6f;
                }
                if(onStool&&stoolPhase==3){
                    if(spokenSupport==2){keys.Add(Key.RightBracket);stoolPhase=4;stoolAt=Now;}
                    return;
                }
                if(stoolPhase==4){
                    if(!onStool&&!onStep&&walker.IsGrounded&&feet.y<.65f){Debug.Log("[stool] landed");Application.Quit();return;}
                    MoveTo(keys,new Vector2(1,0),rot);return;
                }
                keys.Add(Key.Backslash);
                var travel=new Vector2(toSeat.x,toSeat.z);
                if(!walker.IsGrounded)travel-=new Vector2(walker.LinearVelocity.x,walker.LinearVelocity.z)*.23f;
                if(travel.magnitude>.1f)MoveTo(keys,travel,rot);
                if(walker.IsGrounded&&travel.magnitude<1.35f&&Now>jumpAt&&feet.y<stoolSupport.bounds.max.y-.2f){keys.Add(Key.Space);jumpAt=Now+.8f;}
                return;
            }
            wanted="Взять: Табурет";
        }else if(sprayTest&&step==Step.WaitingOnBeingWashed){
            if(rinse){TrySpray(keys,pos,rot,tool);return;}
            wanted="Взять: Распылитель";
        }else if(mountTest&&(step==Step.WaitingOnExitButton||step==Step.WalkingToExit)){
            if(Shift(keys,step,tool,sponge,rinse,pos,rot,ref wanted))return;
        }else if(mountTest&&(Delivery()||step==Step.WaitingOnBeingWashed)){
            if(!campaign&&!stationReport&&!Delivery()&&NameOf(tool)=="Станок"){
                keys.Add(Key.T);stationReport=true;return;
            }
            if(nextVisitor){
                if(StationDenied()&&!UsingStation()){
                    if(NameOf(tool)=="Станок")removedStation=true;
                    if(removedStation&&WalkNWashSceneState.GetFlag("PlacedMount")&&tool==ToolManager.GetEmptyTool()){
                        Debug.Log("[mount] returned after refusal");Application.Quit();return;
                    }
                }
                if(StationDone()){Debug.Log("[mount] unexpected completion");Application.Quit();return;}
            }
            if(StationDone()&&!DragonPerformanceTriggerDragonMount.GetDoingPerformance()){
                moved=Now;
                if(!stationChecked){Debug.Log("[mount] finished");keys.Add(Key.P);stationChecked=true;return;}
                if(!manualDone)TryManual(keys,pos,rot);
                return;
            }
            if(UsingStation()||StationDone()){moved=Now;return;}
            var goal=landmark?landmark.GetComponent<Interactable>():null;
            if(deliveryTest&&NameOf(tool)=="Лом"&&OpenCount<2){
                if(!scannedCrate){
                    keys.Add(Key.R);keys.Add(Key.LeftShift);
                    if(heardTarget is InteractableCrate){
                        keys.Add(Key.O);scannedCrate=true;
                    }else{
                        keys.Add(Key.L);
                        float delta=Mathf.DeltaAngle(rot.eulerAngles.x,33);
                        if(Mathf.Abs(delta)>2)keys.Add(delta>0?Key.K:Key.I);
                    }
                    moved=Now;return;
                }
                if(insertFirst&&OpenCount==0&&goal==frameBox){
                    Tap(keys,Key.Semicolon,.3f);moved=Now;return;
                }
                if(insertFirst&&insertOpen&&!putBackEarly&&(!goal||markName!="Вернуть: Лом")){
                    Tap(keys,Key.N,.14f);moved=Now;return;
                }
            }
            if(deliveryTest&&insertOpen&&!frameOpen&&tool==ToolManager.GetEmptyTool())putBackEarly=true;
            if(!goal||!goal.isActiveAndEnabled||!(bool)canUse.Invoke(goal,new object[]{tool})||Describe(goal)!=markName||goal is InteractableDismissButton||goal is InteractableDragonWindow){
                if(Now>logAt){
                    Debug.Log($"[mount] pos={pos} {step} held={NameOf(tool)} goal={markName} choices="+string.Join(", ",FindObjectsByType<Interactable>(FindObjectsSortMode.None).Where(x=>(bool)canUse.Invoke(x,new object[]{tool})).Select(Describe)));logAt=Now+2;
                }
                Tap(keys,Key.Semicolon,.35f);moved=Now;return;
            }
            wanted=markName;
        }else if(itemTest&&!itemsFinished&&step==Step.WaitingOnBeingWashed){
            if(slots.Length==0)return;
            bool empty=tool==ToolManager.GetEmptyTool();
            if(!shiftTest&&itemLevel!=4&&!removalScan&&empty&&itemCount>0){
                keys.Add(Key.LeftShift);keys.Add(Key.R);
                if(heardTarget){keys.Add(Key.O);removalScan=true;}
                else keys.Add(Key.L);
                moved=Now;return;
            }
            if(itemLevel==4&&!shiftTest&&itemCount==0){
                if(kitPhase==1&&empty){kitPhase=2;kitAt=Now;return;}
                if(kitPhase==2&&Now-kitAt<.55f)return;
                if(NameOf(tool)=="Повязка"){
                    if(toolName!="Повязка")return;
                    if(kitPhase==0){
                        if(Interactable.GetCachedInteractable() is InteractableToolEquip eq&&Describe(eq).StartsWith("Вернуть повязку")&&Now>=pressAt){
                            Tap(keys,Key.E);kitPhase=1;
                        }
                        return;
                    }
                    if(kitPhase==1)return;
                    if(kitPhase==2){keys.Add(Key.T);kitPhase=3;return;}
                    if(kitPhase==3){
                        keys.Add(Key.R);
                        if(!heardTarget){keys.Add(Key.L);if(rot.eulerAngles.x>12&&rot.eulerAngles.x<90)keys.Add(Key.I);return;}
                        keys.Add(Key.O);kitPhase=4;kitAt=Now;return;
                    }
                    if(Now-kitAt<.4f)return;
                }
            }
            if(!shiftTest&&itemLevel==5&&itemCount==0&&(empty||NameOf(tool)=="Перо феникса")&&!WalkNWashSceneState.GetFlag("HasPhoenixFeather")){
                wanted=empty?"Взять: Перо":"Положить перо";
                if(!landmark||!markName.StartsWith(wanted)){Tap(keys,Key.Semicolon,.35f);moved=Now;return;}
            }else if(itemCount==(itemLevel==4?5:0)&&empty&&WalkNWashSceneState.GetHighestPriorityEvaluation()!=LevelEvaluator.Evaluation.DEBRISY&&WalkNWashSceneState.GetHighestPriorityEvaluation()!=LevelEvaluator.Evaluation.BOOTSY){
                Debug.Log($"[item] finished {slots.Length} {WalkNWashSceneState.GetHighestPriorityEvaluation()}");
                if(!shiftTest)Application.Quit();
                itemsFinished=true;mark=null;moved=Now;return;
            }
            if(wanted!="Взять: Перо"&&wanted!="Положить перо")
                wanted=itemLevel==4?(empty?"Взять":NameOf(tool)=="Аптечка"?"Поставить":"Наложить"):empty?"Снять":"Контейнер";
            if(!landmark||!markName.StartsWith(wanted)){
                Tap(keys,Key.Semicolon,.28f);moved=Now;return;
            }
        }else if(shiftTest){
            if(Shift(keys,step,tool,sponge,rinse,pos,rot,ref wanted))return;
        }else{
            if(washed)wanted=sponge?"Вернуть: Губка":rinse?"Пена":"Взять: Распылитель";
            else if(sponge)wanted=(float)water.GetValue(sponge)<(spongeTest?.00001f:.1f)?"Смочить губку":"Грязь";
        }
#if MOVIE_BUILD
        if(legMovie&&sponge&&recording&&LegWash(keys,pos,rot,sponge,ref wanted))return;
#endif
        if(wanted==""){moved=Now;return;}
        if(shiftTest&&tool.GetModel() is ToolModelBucket){
            keys.Add(Key.R);
            if(bucketTest&&bucketStep==1&&heardPlaces.Count<5){
                if(surveyStarted==0)surveyStarted=Now;
                if(Now-surveyStarted>25){Debug.Log("[bucket] incomplete survey");Application.Quit();return;}
                if(heardPlace&&heardPlaces.Add(heardPlace)){
                    keys.Add(Key.O);
                    Debug.Log($"[bucket] heard {PlaceName(heardPlace)}");
                }
                float pitchGoal=Now-surveyStarted<6?12:38;
                float change=Mathf.DeltaAngle(rot.eulerAngles.x,pitchGoal);
                if(Mathf.Abs(change)>2)keys.Add(change>0?Key.K:Key.I);
                keys.Add(Key.L);
                return;
            }
            bool match=heardPlace&&(bucketStep==1?heardPlace==underTap:
                heardPlace.transform.position.z>1&&heardPlace.transform.position.x<0);
            if(!match){
                keys.Add(Key.L);
                float tilt=Mathf.DeltaAngle(rot.eulerAngles.x,14);
                if(Mathf.Abs(tilt)>2)keys.Add(tilt>0?Key.K:Key.I);
                moved=Now;
                return;
            }
            var delta=heardPlace.transform.position-pos;
            var a=Quaternion.LookRotation(delta).eulerAngles;
            float h=Mathf.DeltaAngle(rot.eulerAngles.y,a.y),v=Mathf.DeltaAngle(rot.eulerAngles.x,a.x);
            if(Mathf.Abs(h)>2)keys.Add(h>0?Key.L:Key.J);
            if(Mathf.Abs(v)>2)keys.Add(v>0?Key.K:Key.I);
            if(Mathf.Abs(h)<10)keys.Add(Key.LeftAlt);
            if(Interactable.GetCachedInteractable()==heardPlace){
                if(bucketTest&&!askedBucketTarget){
                    askedBucketTarget=true;
                    keys.Add(Key.Q);
                    Debug.Log("[bucket] query while holding R");
                    return;
                }
                if(bucketTest)Debug.Log($"[bucket] ready {PlaceName(heardPlace)}");
                Tap(keys,Key.E);
            }else if(Mathf.Abs(h)<18&&delta.magnitude>1.3f)keys.Add(Key.W);
            moved=Now;
            return;
        }
        bool wash=wanted=="Грязь"||wanted=="Пена";
        if(washed)maxSoap=Mathf.Max(maxSoap,soap);
        if(!shiftTest&&rinse&&askedSplash&&maxSoap>0&&soap<maxSoap*.85f){
#if MOVIE_BUILD
            if(fullSince==0)fullSince=Now;
            if(Now-fullSince<3.5f){moved=Now;return;}
#endif
            Debug.Log($"[walk] rinsed soap={maxSoap:F4} -> {soap:F4} clean={clean:F4}");
#if DEMO_BUILD
            FinishDemo("Показ завершён. Губка и распылитель проверены.");
#else
            Application.Quit();
#endif
            return;
        }
        if(wash){
            keys.Add(Key.Y);
            if(!radarPoint.HasValue||Now-radarAt>.4f)return;
        }else if(!landmark||!markName.StartsWith(wanted)||(sponge&&landmark.position.x>0)){
            Tap(keys,Key.N,legMovie?.97f:.12f);return;
        }
        if(!wash)keys.Add(Key.R);
#if MOVIE_BUILD
        if(legMovie&&ListenToBeacon(wanted))return;
        if(recording&&wanted=="Взять: Губка"&&Now-movieStart<1.25f){moved=Now;return;}
#endif
        Vector3 diff=(wash?radarPoint.Value:Guide(pos))-pos;
        if(!wash&&turn==BlockedRoute){
            if(Now>logAt){Debug.Log($"[walk] blocked {wanted} pos={pos}");logAt=Now+1;}
            if(Now-moved>8){Debug.LogError("[walk] stuck "+wanted);Application.Quit();}
            return;
        }
        if(Vector3.Distance(pos,lastPos)>.4f){lastPos=pos;moved=Now;headingError=180;}
        // A stationary turn is real progress. Credit only a new best
        // bearing for this landmark, so oscillation cannot buy extra time.
        if(!wash&&landmark&&diff.sqrMagnitude>.001f){
            if(headingGoal!=landmark){headingGoal=landmark;headingError=180;}
            float angle=Vector3.Angle(rot*Vector3.forward,diff);
            if(angle<headingError-12){headingError=angle;moved=Now;}
        }
        if(Now-moved>(demo||itemTest||mountTest?20:8)){
            Debug.Log("[walk] stuck "+Obstacles(pos,rot));
#if DEMO_BUILD
            FinishDemo("Маршрут прерван. Перезапустите демонстрацию.");return;
#else
            Application.Quit();
#endif
        }
        float distance=diff.magnitude;
        var angles=Quaternion.LookRotation(diff).eulerAngles;
        float yaw=Mathf.DeltaAngle(rot.eulerAngles.y,angles.y);
        float pitch=Mathf.DeltaAngle(rot.eulerAngles.x,angles.x);
        float error=Mathf.Max(Mathf.Abs(yaw),Mathf.Abs(pitch));
        if(error<10)keys.Add(Key.LeftAlt);
        if(((itemTest||mountTest||picnicTest)&&error>30)||
           (shiftTest&&error>45&&step==Step.WaitingOnBeingWashed))keys.Add(Key.RightShift);
        if(Mathf.Abs(yaw)>1)keys.Add(yaw>0?Key.L:Key.J);
        if(Mathf.Abs(pitch)>1)keys.Add(pitch>0?Key.K:Key.I);
        var item=Interactable.GetCachedInteractable();
        var target=Target(item,pos,rot);
        if(wash){
            target=surfaceText;
            if(distance>(rinse?3:1.85f)&&Mathf.Abs(yaw)<23)keys.Add(Key.W);
            if(rinse&&!shiftTest&&!askedForecast){
                if(!item&&surfaceText.StartsWith("По расчёту струя попадёт в дракона")){
                    keys.Clear();keys.Add(Key.Q);askedForecast=true;
                }
            }else if(distance<=(rinse?5:2.1f)&&error<19&&(!spongeTest||askedReach))keys.Add(Key.Enter);
            if(rinse&&!shiftTest&&streamOnBody&&!askedSplash){
                keys.Add(Key.Q);askedSplash=true;
            }
            if(!spongeTest&&!washed&&Now-touched<.3f&&soap>0&&clean>0){
#if MOVIE_BUILD
                if(!askedContact){keys.Add(Key.Q);askedContact=true;}
                if(movieScrub==0)movieScrub=Now;
                if(Now-movieScrub<1.3f)return;
#endif
                Debug.Log($"[walk] washed clean={clean:F4} soap={soap:F4}");
                washed=true;
#if MOVIE_BUILD
                movieWait=Now+2.4f;
#endif
            }
        }else if(item&&item.transform==landmark&&(!item.interactsWithHand||target.Contains("В прицеле"))){
#if MOVIE_BUILD
            if(legMovie&&recording&&Now>=pressAt){
                keys.Clear();
                if(!readyToUse){
                    readyToUse=true;
                    MovieEvent("guide",sponge?"dip":"pick");
                    movieWait=Now+3.7f;
                    return;
                }
                readyToUse=false;
            }
#endif
            if(phoneTest&&item is InteractablePhone){
                if(phoneAimAt==0){phoneAimAt=Now;keys.Clear();keys.Add(Key.Q);return;}
                if(Now-phoneAimAt<.5f){keys.Clear();return;}
            }
            if(item.interactsWithHand&&Now>=pressAt){
                holdUntil=Now+.32f;
                pressAt=Now+.7f;
                keys.Clear();
                keys.Add(Key.E);
            }else if(!item.interactsWithHand)Tap(keys,Key.E);
        }else if((turn!=""||distance>1.35f)&&Mathf.Abs(yaw)<22)keys.Add(Key.W);
        if(Now>logAt){
            Debug.Log($"[walk] {step} {wanted} pos={pos} dist={distance:F1} yaw={yaw:F1} pitch={pitch:F1} target={target} keys={string.Join(",",keys)}");
            logAt=Now+.7f;
        }
    }
}
#endif
