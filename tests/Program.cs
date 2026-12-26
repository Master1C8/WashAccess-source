using System;
var q=new SpeechQueue();
void Check(bool condition,string name){
    if(!condition)throw new Exception(name);
    Console.WriteLine("PASS "+name);
}
void Start(string text,Cue kind,int role=0){
    q.Post(text,role,kind,0);
    var line=q.Next(0,q.Current!=null);
    Check(line?.Text==text,text);
    q.Started(line);
}
Start("dry",Cue.Action);
q.Post("bucket",0,Cue.Hint,0);
Check(q.Next(0,true)==null&&q.Next(2,false)==null&&q.Last.Text=="dry","no clipped action or stale hint");
Start("line",Cue.Dialogue,2);
Start("edge",Cue.Hazard);
q.Post("aim",0,Cue.Request,0);
Check(q.Next(0,true)==null,"hazard holds");
var resume=q.Next(1,false);
Check(resume.Text=="line"&&resume.Role==2,"resume original speaker");
q.Started(resume);
q.Reset();
Check(q.Next(1,false)==null&&q.Last==resume,"stop clears queue and retains repeat");
Start("first",Cue.Focus);
Start("second",Cue.Focus);
Start("new line",Cue.Dialogue,3);
q.Post("old",5,Cue.Focus,0);
q.Post("choice",5,Cue.Focus,1);
Check(q.Next(1,true)==null&&q.Next(15,false)?.Text=="choice","latest choice after long speech");
q.Post("closed",5,Cue.Focus,16);
q.Forget(Cue.Focus);
Check(!q.Pending,"closed menu");
q.Post("retry",1,Cue.Dialogue,20);
var failed=q.Next(20,false);
q.Retry(failed);
Check(q.Next(21,false)==failed,"retain role and text on retry");
q.Post("old target",0,Cue.Hint,22);
q.Retry(q.Next(22,false));
Check(q.Next(24,false)==null,"stale target expires during retry");
var notice=new ConversationNotice();
Check(!notice.Due(null,false)&&!notice.Due("one",true),"defer while busy");
Check(notice.Due("one",false)&&!notice.Due("one",false),"announce once");
Check(!notice.Due("one",true)&&!notice.Due("one",false),"ambient line preserves the current offer");
Check(notice.Due("two",false),"next opportunity without a gap");
Check(!notice.Due(null,false)&&notice.Due("two",false),"new availability after dialogue");
