#if TEST_BUILD
using UnityEngine;

public sealed partial class WashAccess
{
    float echoPeak,maxChestWeight;
    int maxWallDelay;
    bool sawGateClosed,sawGateOpen;
    float motionStart,firstPhase;
    bool sampled,loggedMotion;
    void ObserveMotion(Animator animator,bool animated){
        maxChestWeight=Mathf.Max(maxChestWeight,chestMotion.Weight);
        if(!sampled&&animated){sampled=true;firstPhase=breathClock;motionStart=Now;}
        if(!loggedMotion&&animated&&Now-motionStart>.6f&&Mathf.Abs(firstPhase-breathClock)>.03f){
            var state=animator.GetCurrentAnimatorStateInfo(0);
            var clips=animator.GetCurrentAnimatorClipInfo(0);
            string clip=clips.Length>0?clips[0].clip.name:"unknown";
            Debug.Log($"[motion] clip={clip} length={state.length:F3} time={state.normalizedTime:F4} phase={breathClock:F4} pitch={pitchScale:F2} blend={breathingShape}");
            loggedMotion=true;
        }
    }
    void ObserveAcoustics(AudioSource echo,int delay){
        maxWallDelay=Mathf.Max(maxWallDelay,delay);
        if(echo.isPlaying&&delay>0){
            echo.GetOutputData(soundSamples,0);
            foreach(float value in soundSamples)echoPeak=Mathf.Max(echoPeak,Mathf.Abs(value));
        }
    }
}
#endif
