#if MOVIE_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using com.gatordragongames.washnwalk.tools;
using Visit=WalkNWashSceneState.DragonState;

public sealed partial class WashAccess
{
    static readonly bool lessonRequested=Environment.GetEnvironmentVariable("WASH_RYAN_LESSON")=="1";
    static bool lesson=>lessonRequested&&fourTest&&walk&&fixedFrames;
    FileStream lessonAudio;
    string lessonPath;
    int lessonFrames,lessonStage,lessonAttempts;
    float lessonNext,lessonLine,lessonProgress;
    bool lessonWait,lessonContact,lessonHeld;
    Visit? lessonState;
#if !ENGLISH_BUILD
    int lessonAnswers;
    bool lessonChoice;
#endif
#if ENGLISH_BUILD
    static readonly string lessonMode=Environment.GetEnvironmentVariable("WASH_LESSON_MODE")??"mixed";
    int replyMoves;
    bool submitted;
    float quietUntil;
#endif
    void LessonSpeech(Cue kind,string text){
        if(kind==Cue.Dialogue){
            MovieEvent("line",text);
            lessonLine=Now+Mathf.Clamp(1.2f+text.Length/17f,2.6f,5.6f);
        }
        if(kind==Cue.Invitation){
            MovieEvent("invite",WalkNWashSceneState.GetDragonState()==Visit.WaitingToBeLetIn?"window":WalkNWashSceneState.GetLevelDone()?"done":"wash");
            lessonNext=Mathf.Max(lessonNext,Now+5.6f);
            lessonWait=false;
        }
    }
    void LessonKeys(List<Key> keys){
        if(!recording){
            if(activeScene!="PlayGame"){Drive(keys);return;}
            StartCoroutine(RecordLesson());
            lessonNext=Now+2.8f;
        }
        if(!ToolManager.IsValid()||!look)return;
        Visit state=WalkNWashSceneState.GetDragonState();
        if(state!=lessonState){
            lessonState=state;
            MovieEvent("state",state.ToString());
            lessonWait=false;
            if(state is Visit.WaitingOnBeingWashed or Visit.WaitingOnExitButton)lessonNext=Now+1;
        }
        if(state==Visit.Exited)return;
        if(WalkNWashSceneState.CurrentLevel!=0){LessonFail("unexpected visitor");return;}
        if(gotProgress&&Now>=lessonProgress){
            MovieEvent("meter",Mathf.RoundToInt(clean*10000)+" "+Mathf.RoundToInt(soap*10000));
            lessonProgress=Now+.25f;
        }
#if ENGLISH_BUILD
        if(Busy()||announceAt>0)quietUntil=Now+.95f;
        if(DialogCommands.IsDialogueRunning){
            lessonHeld=lessonWait=false;
            var options=Controls().OfType<Yarn.Unity.OptionItem>().ToArray();
            if(options.Length==0){replyMoves=0;submitted=false;}
            if(Now<quietUntil||Now<lessonLine||submitted)return;
            if(options.Length>0){
                if(!selected||!options.Any(o=>o.gameObject==selected)||focus==""){
                    keys.Add(Key.Tab);lessonLine=Now+1;return;
                }
                MovieEvent("choice",focus);
                if(options.Length>1&&replyMoves<options.Length){
                    keys.Add(Key.Tab);replyMoves++;
                }else{
                    keys.Add(Key.Enter);submitted=true;
                }
            }else keys.Add(Key.Period);
            lessonLine=Now+1.4f;lessonNext=Now+2;return;
        }
        submitted=false;replyMoves=0;
#else
        if(DialogCommands.IsDialogueRunning){
            lessonHeld=lessonWait=false;
            bool option=selected&&focus!=""&&selected.GetComponent<Yarn.Unity.OptionItem>();
            if(option&&!lessonChoice){
                lessonChoice=true;
                MovieEvent("choice",focus);
                lessonLine=Now+(lessonAnswers==0?6:3.4f);
            }
            if(Now<lessonLine)return;
            if(option){
                lessonChoice=false;lessonAnswers++;
                keys.Add(Key.Enter);
            }else keys.Add(Key.Period);
            lessonLine=Now+1.2f;lessonNext=Now+1.7f;return;
        }
#endif
        if(!OnFloor()||state is Visit.WalkingToWash or Visit.WalkingToExit)return;
#if !ENGLISH_BUILD
        if(lessonHeld&&!lessonContact&&gotProgress&&clean>.045f&&soap>0&&
            ToolManager.GetCurrentTool()?.GetModel() is ToolModelSponge){
            lessonContact=true;lessonHeld=false;lessonNext=Now+1.6f;
            MovieEvent("guide","release");return;
        }
#endif
#if ENGLISH_BUILD
        if(lessonMode=="guided"){KeyboardLesson(keys,state);return;}
#endif
        if(press.Active||virtualKeys.f4Key.wasPressedThisFrame){
            if(lessonHeld)keys.Add(Key.F4);
            return;
        }
        if(virtualKeys.f4Key.isPressed){lessonHeld=false;return;}
#if ENGLISH_BUILD
        if(lessonMode=="mixed"&&!lessonContact&&lessonStage==3&&ToolManager.GetCurrentTool()?.GetModel() is ToolModelSponge manual&&
           (legAt>0||(float)water.GetValue(manual)>.1f&&Now>=quietUntil)){
            if(press.Active||usingController){LessonFail("Assist during manual scan");return;}
            var pos=LookController.GetLookPosition();
            var rot=LookController.GetLookRotation();
            string target="";
            if(Now<movieWait)return;
            if(!LegWash(keys,pos,rot,manual,ref target)&&target!="")RefillByHand(keys,pos,rot);
            return;
        }
        if(Now<quietUntil)return;
#endif
        if(Now<lessonNext)return;
        void Press(Key k,string id,float pause){
            keys.Add(k);MovieEvent("guide",id);lessonNext=Now+pause;
        }
        if(lessonStage==0){Press(Key.F1,"help",13);lessonStage++;return;}
        if(state is Visit.WaitingToAppear or Visit.WalkingToWindow)return;
        if(lessonStage==1){Press(Key.F2,"status",6);lessonStage++;return;}
        if(state==Visit.WaitingOnBeingWashed&&lessonStage==2){Press(Key.F2,"floor",5.8f);lessonStage++;return;}
        if(lessonStage==3&&lessonContact){Press(Key.F2,"progress",6.4f);lessonStage++;return;}
        if(!lessonWait){
            if(++lessonAttempts>55){LessonFail("too many attempts");return;}
            Press(Key.F3,"next",5.7f);lessonWait=true;return;
        }
        lessonWait=false;
        if(offered==null||offered.kind==Work.Manual)return;
        lessonHeld=state==Visit.WaitingOnBeingWashed&&!(offered.target is InteractableDragonTalk);
#if ENGLISH_BUILD
        // A single pickup and a single dip. No chaining until the manual leg is done.
        if(lessonMode=="mixed"&&!lessonContact)lessonHeld=false;
        if(lessonMode=="mixed"&&lessonHeld&&firstHold){firstHold=false;MovieEvent("leg","automatic");}
#endif
        Press(Key.F4,lessonHeld?"hold":"tap",1);
    }
#if ENGLISH_BUILD
    bool firstHold=true;
    void RefillByHand(List<Key> keys,Vector3 pos,Quaternion rot){
        var bucket=PlacedBucket();
        var dip=FindObjectsByType<InteractableWetSponge>(FindObjectsSortMode.None)
            .FirstOrDefault(x=>bucket&&x.bucket==bucket.GetPlacedModel());
        if(!dip){LessonFail("Missing bucket");return;}
        if(Interactable.GetCachedInteractable()==dip){
            if(!virtualKeys.eKey.isPressed){keys.Add(Key.E);movieWait=Now+3.3f;}
            return;
        }
        var d=dip.transform.position-pos;
        var angles=Quaternion.LookRotation(d).eulerAngles;
        float yaw=Mathf.DeltaAngle(rot.eulerAngles.y,angles.y);
        float pitch=Mathf.DeltaAngle(rot.eulerAngles.x,angles.x);
        if(Mathf.Abs(yaw)>1)keys.Add(yaw>0?Key.L:Key.J);
        if(Mathf.Abs(pitch)>1)keys.Add(pitch>0?Key.K:Key.I);
        if(Mathf.Max(Mathf.Abs(yaw),Mathf.Abs(pitch))<12)keys.Add(Key.LeftAlt);
        if(d.magnitude>1.45f&&Mathf.Abs(yaw)<20)keys.Add(Key.W);
    }
    void RecordLegMask(){
        if(!lesson||!recording||legPixels.Count==0||pixels==null)return;
        int Covered(List<int> ids)=>ids.Count(id=>Sample(dirtSamples[id].tex).g>20);
        MovieEvent("legs",$"{legSide} {Covered(legPixels)} {legPixels.Count} {Covered(otherLegPixels)} {otherLegPixels.Count} {(press.Active?1:0)}");
    }
#endif
    void LessonFail(string reason){
        Debug.LogError("[lesson] FAIL "+reason);
        Application.Quit();
    }
    IEnumerator RecordLesson(){
        recording=true;movieStart=Now;
        lessonPath=Environment.GetEnvironmentVariable("WASH_FRAMES");
#if ENGLISH_BUILD
        if(lessonMode=="guided")itemLevel=0;
        MovieEvent("mode",lessonMode);
#endif
        var manager=FindFirstObjectByType<MusicManager>();
        var music=manager?typeof(MusicManager).GetField("musicSource",hidden)?.GetValue(manager) as AudioSource:null;
        if(!music){LessonFail("music source unavailable");yield break;}
        music.mute=true;
        if(AudioSettings.speakerMode!=AudioSpeakerMode.Stereo||!AudioRenderer.Start()){
            LessonFail("no stereo renderer");yield break;
        }
        int hz=AudioSettings.outputSampleRate;
        File.WriteAllText(Path.Combine(lessonPath,"audio.txt"),hz+" 2");
        lessonAudio=new FileStream(Path.Combine(lessonPath,"audio.f32"),FileMode.CreateNew,FileAccess.Write);
        var eof=new WaitForEndOfFrame();
        Debug.Log($"[lesson] begin {UnityEngine.Screen.width}x{UnityEngine.Screen.height} hz={hz} musicMuted={music.mute}");
        while(lessonFrames<24*1550){
            yield return eof;
            if(!music||!music.mute){LessonFail("music mute lost");yield break;}
            int count=AudioRenderer.GetSampleCountForCaptureFrame();
            if(count<=0||count>hz){LessonFail("sample count "+count);yield break;}
            using(var buffer=new NativeArray<float>(count*2,Allocator.Temp)){
                if(!AudioRenderer.Render(buffer)){LessonFail("audio render");yield break;}
                var bytes=new byte[count*8];
                Buffer.BlockCopy(buffer.ToArray(),0,bytes,0,bytes.Length);
                lessonAudio.Write(bytes,0,bytes.Length);
            }
            var image=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(lessonPath,$"{lessonFrames:D6}.jpg"),image.EncodeToJPG(93));
            Destroy(image);
            lessonFrames++;
            if(lessonFrames%240==0||lessonFrames==1)
                Debug.Log($"[lesson] frame={lessonFrames} samples={lessonAudio.Position/8} clock={Now-movieStart:F3} state={lessonState} clean={clean:F4} foam={soap:F4}");
        }
        LessonFail("capture time limit");
    }
    void CloseLesson(){
        if(lessonAudio==null)return;
        Debug.Log($"[lesson] end frames={lessonFrames} samples={lessonAudio.Position/8}");
        lessonAudio.Dispose();lessonAudio=null;
        AudioRenderer.Stop();
    }
}
#endif
