#if MOVIE_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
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
    int lessonFrames,lessonStage,lessonAnswers,lessonAttempts;
    float lessonNext,lessonLine,lessonProgress;
    bool lessonChoice,lessonWait,lessonContact,lessonHeld;
    Visit? lessonState;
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
        if(!OnFloor()||state is Visit.WalkingToWash or Visit.WalkingToExit)return;
        if(lessonHeld&&!lessonContact&&gotProgress&&clean>.045f&&soap>0&&
            ToolManager.GetCurrentTool()?.GetModel() is ToolModelSponge){
            lessonContact=true;lessonHeld=false;lessonNext=Now+1.6f;
            MovieEvent("guide","release");return;
        }
        if(press.Active||virtualKeys.f4Key.wasPressedThisFrame){
            if(lessonHeld)keys.Add(Key.F4);
            return;
        }
        if(virtualKeys.f4Key.isPressed){lessonHeld=false;return;}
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
            if(++lessonAttempts>30){LessonFail("too many attempts");return;}
            Press(Key.F3,"next",5.7f);lessonWait=true;return;
        }
        lessonWait=false;
        if(offered==null||offered.kind==Work.Manual)return;
        lessonHeld=state==Visit.WaitingOnBeingWashed&&!(offered.target is InteractableDragonTalk);
        Press(Key.F4,lessonHeld?"hold":"tap",1);
    }
    void LessonFail(string reason){
        Debug.LogError("[lesson] FAIL "+reason);
        Application.Quit();
    }
    IEnumerator RecordLesson(){
        recording=true;movieStart=Now;
        lessonPath=Environment.GetEnvironmentVariable("WASH_FRAMES");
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
        while(lessonFrames<24*650){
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
