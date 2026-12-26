using System;
using System.Collections.Generic;

internal enum Cue { Hint, Focus, Request, Guide, Invitation, Action, Dialogue, Hazard }

internal sealed class SpeechQueue
{
    internal sealed class Line {
        internal string Text;
        internal int Role;
        internal Cue Kind;
        internal float Until;
        internal Func<string> Refresh;
        internal bool Resolve(){
            if(Refresh!=null)Text=Refresh();
            return !string.IsNullOrEmpty(Text);
        }
    }
    readonly List<Line> waiting=new List<Line>();
    internal Line Current {get;private set;}
    internal Line Last {get;private set;}
    internal bool Pending=>waiting.Count!=0;
    internal void Reset(){
        Current=null;
        waiting.Clear();
    }
    internal void Forget(Cue kind)=>waiting.RemoveAll(x=>x.Kind==kind);
    internal void Post(string text,int role,Cue kind,float now,Func<string> refresh=null){
        if(text=="")return;
        if(kind!=Cue.Action)Forget(kind);
        if(kind==Cue.Guide)Forget(Cue.Request);
        if(kind>=Cue.Request)Forget(Cue.Hint);
        waiting.Add(new Line{Text=text,Role=role,Kind=kind,Refresh=refresh,
            Until=now+(kind==Cue.Hint?1:kind==Cue.Hazard?2:kind==Cue.Request?5:kind==Cue.Action?8:float.PositiveInfinity)});
        if(waiting.Count>12)waiting.RemoveAt(waiting.FindIndex(x=>x.Kind==Cue.Action));
    }
    internal Line Next(float now,bool playing,bool finishInvitation=false){
        if(!playing)Current=null;
        waiting.RemoveAll(x=>x.Until<=now);
        if(!Pending)return null;
        var next=waiting[0];
        foreach(var x in waiting)if(x.Kind>next.Kind)next=x;
        if(playing&&Current!=null){
            var active=Current.Kind;
            if(active==Cue.Invitation&&(next.Kind==Cue.Action||finishInvitation&&next.Kind==Cue.Dialogue))return null;
            if(next.Kind<active||next.Kind==active&&(active==Cue.Action||active==Cue.Hazard))return null;
            if(next.Kind==Cue.Hazard&&active==Cue.Dialogue&&!waiting.Exists(x=>x.Kind==Cue.Dialogue))
                waiting.Add(Current);
        }
        waiting.Remove(next);
        return next.Resolve()?next:null;
    }
    internal void Retry(Line line)=>waiting.Insert(0,line);
    // A scene change can reset Current while the voice is preparing audio.
    internal bool ReadyToPlay(string prepared,Func<string,string> format){
        var line=Current;
        if(line==null)return false;
        if(line.Refresh==null)return true;
        if(!line.Resolve())return false;
        if(format(line.Text)==prepared)return true;
        Retry(line);
        return false;
    }
    internal bool Started(Line line){
        bool interrupted=Current?.Kind==Cue.Invitation&&line.Kind>=Cue.Dialogue;
        Current=Last=line;
        return interrupted;
    }
}
