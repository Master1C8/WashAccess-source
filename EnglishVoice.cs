#if ENGLISH_BUILD
using System;
using System.Runtime.InteropServices;
using UnityEngine;

public sealed partial class WashAccess
{
    [DllImport(Voice)] static extern int englishStart(string text,int role);
    [DllImport(Voice)] static extern int englishReady();
    [DllImport(Voice)] static extern int englishCopy([Out] float[] dest,int count);
    static AudioSource reader;
    static string preparing;
    static int preparingRole;
    static float voiceDeadline;
    static int speaking()=>preparing!=null||reader&&reader.isPlaying?1:0;
    static int speak(string text,int role){
        if(reader){
            reader.Stop();
            if(reader.clip)Destroy(reader.clip);
            reader.clip=null;
        }
        preparing=null;
        string line=English(text);
        // A punctuation-only Yarn pause has no words for the synthesizer.
        if(role==1&&line.Trim('.','…',' ').Length==0&&line!="")line="Ryan pauses.";
        if(englishStart(line,role)==0)return 0;
        if(line!=""){
            preparing=line;
            preparingRole=role;
            voiceDeadline=Time.realtimeSinceStartup+60;
        }
        return 1;
    }
    static void RenderVoice(){
        if(preparing==null)return;
        int count=englishReady();
        if(count==0&&Time.realtimeSinceStartup<voiceDeadline)return;
        var line=preparing;preparing=null;
        // AVSpeech may take several frames to prepare a line. Do not play
        // samples for an object whose state changed during synthesis.
        if(!speech.ReadyToPlay(line,English))return;
        var current=speech.Current;
        float[] samples=new float[Math.Max(count,0)];
        int rate=count>0?englishCopy(samples,count):0;
        if(rate<8000){
            if(speech.Current!=null)speech.Retry(speech.Current);
            VoiceFault(new Exception("English voice unavailable"));
            return;
        }
        if(!reader){
            reader=self.gameObject.AddComponent<AudioSource>();
            reader.playOnAwake=false;reader.spatialBlend=0;
            reader.priority=0;reader.ignoreListenerPause=true;
        }
        float peak=.01f;
        double energy=0;
        foreach(float s in samples){peak=Mathf.Max(peak,Mathf.Abs(s));energy+=s*s;}
        float gain=Mathf.Min(.8f/peak,.095f/Mathf.Max(.001f,(float)Math.Sqrt(energy/count)));
        for(int i=0;i<count;i++)samples[i]*=gain;
        reader.clip=AudioClip.Create("WashAccess English",count,1,rate,false);
        reader.clip.SetData(samples,0);
        reader.Play();
        // Repeat only a line that actually reached playback.
        lastSpeech=current.Text;lastRole=current.Role;
#if MOVIE_BUILD
        if(self.recording)self.MovieEvent("spoken",$"{preparingRole} {count} {rate} {line}");
#endif
    }
}
#endif
