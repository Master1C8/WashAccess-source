using UnityEngine;

public sealed partial class WashAccess
{
    readonly ConversationNotice talkNotice=new ConversationNotice();
    AudioSource talkSound;
    const string WindowPrompt="Дракон у окна хочет поговорить. Эн — окно. Ар — маяк.";
    const string TalkPrompt="Дракон хочет поговорить. Эн — Поговорить. Ар — маяк к голове.";
    static bool TalkReady()=>WalkNWashSceneState.TryGetActiveDragon(out _)&&
        !DialogCommands.IsDialogueRunning&&WalkNWashSceneState.HasAvailableDialogue();
    static string TalkStatus()=>TalkReady()?TalkPrompt+" ":"";
    void InitTalk(){
        var node=new GameObject("WA Conversation");
        node.transform.SetParent(transform,false);
        talkSound=node.AddComponent<AudioSource>();
        AudioHelper.SetupAudioSourceForSFX(talkSound);
        talkSound.playOnAwake=false;
        talkSound.loop=false;
        talkSound.spatialBlend=1;
        talkSound.minDistance=4;
        talkSound.maxDistance=32;
        talkSound.dopplerLevel=0;
        talkSound.volume=.28f;
        const int rate=48000, length=5760;
        var samples=new float[length*2+1920];
        for(int i=0;i<length;i++){
            float envelope=Mathf.Sin(Mathf.PI*i/length);
            samples[i]=envelope*Mathf.Sin(2*Mathf.PI*520*i/rate);
            samples[length+1920+i]=envelope*Mathf.Sin(2*Mathf.PI*780*i/rate);
        }
        talkSound.clip=AudioClip.Create("WA talk ready",samples.Length,1,rate,false);
        talkSound.clip.SetData(samples,0);
    }
    public static void TalkConsumed(){
        speech.Forget(Cue.Invitation);
        if(self)self.talkNotice.Due(null,false);
    }
    void CheckTalk(){
        var state=WalkNWashSceneState.GetDragonState();
        // Brief aim hints must not starve a new invitation during a scrub.
        bool Blocked()=>speech.Pending||Now<voiceRetry||Playing()&&speech.Current.Kind!=Cue.Hint;
        if(state==WalkNWashSceneState.DragonState.WaitingToBeLetIn){
            if(!DialogCommands.IsDialogueRunning&&talkNotice.Due("window",Blocked()))
                Say(WindowPrompt,0,Cue.Invitation);
            return;
        }
        if(!WalkNWashSceneState.TryGetActiveDragon(out var d)||!WalkNWashSceneState.HasAvailableDialogue()||DialogCommands.IsDialogueRunning){
            // An ambient bark suspends interaction without consuming the offer.
            if(state!=WalkNWashSceneState.DragonState.WaitingOnBeingWashed)
                TalkConsumed();
            if(talkSound.isPlaying)talkSound.Stop();
            return;
        }
        var head=d.headTransform;
        if(head)talkSound.transform.position=head.position;
        var id=(d.gameObject?d.gameObject.GetInstanceID():0)+"/"+WalkNWashSceneState.GetCurrentDialog();
        if(!talkNotice.Due(id,Blocked(),WalkNWashSceneState.GetLevelDone()))return;
        if(head)talkSound.Play();
        Say(TalkPrompt,0,Cue.Invitation);
#if TEST_BUILD
        if(probe)Debug.Log($"[talk] available done={WalkNWashSceneState.GetLevelDone()} playing={talkSound.isPlaying}");
#endif
    }
#if TEST_BUILD
    const string TalkInterruption="Проверка прерывания";
    int talkPhase;
    string heardOffer;
    float talkAt;
    void TestTalkAudio(){
        bool active=speech.Current?.Kind==Cue.Invitation&&Playing();
        if(active&&heardOffer==null){
            heardOffer=speech.Current.Text==WindowPrompt?"window":WalkNWashSceneState.GetLevelDone()?"done":"wash";
            Debug.Log("[talk-audio] start "+heardOffer);
            talkAt=Now;
        }
        if(!active&&heardOffer!=null){
            Debug.Log($"[talk-audio] stop {heardOffer} after={Now-talkAt:F2}");
            heardOffer=null;
        }
        if(talkPhase==0&&active&&heardOffer=="wash"){
            talkAt=Now;talkPhase=1;
            Debug.Log("[talk-audio] narrator busy");
        }else if(talkPhase==1&&Now-talkAt>.45f&&active){
            talkPhase=2;
            Say(TalkInterruption,0,Cue.Dialogue);
            Debug.Log("[talk-audio] interrupted="+(speech.Current?.Kind==Cue.Dialogue&&Playing()));
        }else if(talkPhase==2&&active){
            talkAt=Now;talkPhase=3;
            Debug.Log("[talk-audio] resumed busy");
        }else if(talkPhase==3&&!active){
            Debug.Log($"[talk-audio] idle after={Now-talkAt:F2} available={TalkReady()}");
            talkPhase=4;
        }
    }
#endif
}
