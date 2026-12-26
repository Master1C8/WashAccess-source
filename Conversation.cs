using UnityEngine;

public sealed partial class WashAccess
{
    readonly ConversationNotice talkNotice=new ConversationNotice();
    AudioSource talkSound;
    const string TalkPrompt="Можно поговорить. Эн — выберите Поговорить, Ар — маяк к голове";
    static bool TalkReady()=>WalkNWashSceneState.TryGetActiveDragon(out _)&&
        !DialogCommands.IsDialogueRunning&&WalkNWashSceneState.HasAvailableDialogue();
    static string TalkStatus()=>TalkReady()&&!WalkNWashSceneState.GetLevelDone()?". "+TalkPrompt:"";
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
        if(self)self.talkNotice.Due(null,false);
    }
    void CheckTalk(){
        if(!WalkNWashSceneState.TryGetActiveDragon(out var d)||!WalkNWashSceneState.HasAvailableDialogue()||DialogCommands.IsDialogueRunning){
            // An ambient bark suspends interaction without consuming the offer.
            if(WalkNWashSceneState.GetDragonState()!=WalkNWashSceneState.DragonState.WaitingOnBeingWashed)
                talkNotice.Due(null,false);
            if(talkSound.isPlaying)talkSound.Stop();
            return;
        }
        var head=d.headTransform;
        if(!head)return;
        talkSound.transform.position=head.position;
        var id=head.GetInstanceID()+"/"+WalkNWashSceneState.GetCurrentDialog();
        if(!talkNotice.Due(id,Busy()))return;
        talkSound.Play();
        Say(TalkPrompt,0,Cue.Action);
#if TEST_BUILD
        if(probe)Debug.Log($"[talk] available done={WalkNWashSceneState.GetLevelDone()} playing={talkSound.isPlaying}");
#endif
    }
}
