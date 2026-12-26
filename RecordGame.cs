#if MOVIE_BUILD
using System;
using System.IO;
using System.Collections;
using UnityEngine;

public sealed partial class WashAccess
{
    bool recording;
    static readonly bool baseline=Environment.GetEnvironmentVariable("WASH_BASELINE")=="1";
    float movieStart,movieWait,movieScrub;
    string lastMovieKeys="";
    void MovieEvent(string kind,string text){
        if(recording)Debug.Log($"[take] {Mathf.RoundToInt((Now-movieStart)*1000)} {kind} {text}");
    }
    void MovieKeys(System.Collections.Generic.List<UnityEngine.InputSystem.Key> keys){
        if(!recording)return;
        string state=string.Join(",",keys);
        if(state!=lastMovieKeys){MovieEvent("keys",state);lastMovieKeys=state;}
        if(keys.Contains(UnityEngine.InputSystem.Key.E))movieWait=Now+(legMovie?4.2f:2.8f);
    }
    IEnumerator RecordGame(){
        recording=true;
        movieStart=Now;
        if(legMovie){movieWait=Now+3.7f;MovieEvent("guide","select");}
        if(baseline){
            foreach(var source in GetComponentsInChildren<AudioSource>(true))source.mute=true;
            Debug.Log("[take] baseline muted");
        }
        var folder=Environment.GetEnvironmentVariable("WASH_FRAMES");
        var listener=FindFirstObjectByType<AudioListener>();
        var recorder=listener?listener.gameObject.AddComponent<DemoAudio>():null;
        int rate=AudioSettings.outputSampleRate;
        if(recorder)recorder.Begin(folder,rate);
        Debug.Log($"[movie] start {UnityEngine.Screen.width}x{UnityEngine.Screen.height} rate={rate} listener={listener}");
        float start=movieStart;
        int last=-1;
        var eof=new WaitForEndOfFrame();
        while(Now-start<155){
            yield return eof;
            int frame=(int)((Now-start)*24);
            if(frame<=last)continue;
            var image=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder,$"{frame:D6}.jpg"),image.EncodeToJPG(94));
            Destroy(image);
            last=frame;
        }
    }
}
public sealed class DemoAudio:MonoBehaviour
{
    float[] buffer;
    int offset,rate,channels;
    string folder;
    public void Begin(string path,int hz){
        folder=path;rate=hz;buffer=new float[hz*2*155];
    }
    void OnAudioFilterRead(float[] data,int count){
        if(buffer==null||offset+data.Length>buffer.Length)return;
        channels=count;
        Array.Copy(data,0,buffer,offset,data.Length);offset+=data.Length;
    }
    void OnApplicationQuit(){
        if(buffer==null)return;
        var bytes=new byte[offset*4];
        Buffer.BlockCopy(buffer,0,bytes,0,bytes.Length);
        File.WriteAllBytes(Path.Combine(folder,"audio.f32"),bytes);
        File.WriteAllText(Path.Combine(folder,"audio.txt"),rate+" "+channels);
        Debug.Log($"[movie] samples={bytes.Length/4} channels={channels}");
    }
}
#endif
