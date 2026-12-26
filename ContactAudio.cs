using UnityEngine;

public sealed partial class WashAccess
{
    // Only successful ground contacts in the game's animation handlers call GroundContact.
    readonly AudioSource[] feetAudio=new AudioSource[8];
    AudioClip koboldStep,dragonStep;
    int nextFoot;
    static AudioClip FootClip(bool dragon){
        const int rate=24000;
        var data=new float[dragon?12000:6700];
        var rng=new System.Random(dragon?391:507);
        float filtered=0,body=0,peak=.001f;
        for(int i=0;i<data.Length;i++){
            float t=(float)i/rate;
            float noise=(float)rng.NextDouble()*2-1;
            filtered+=.38f*(noise-filtered);body+=.05f*(filtered-body);
            float u=t*(dragon?1:1.72f);
            float contact=Mathf.Min(1,u*530)*Mathf.Exp(-38*u);
            float sole=Mathf.Max(0,u-.044f);
            float thud=Mathf.Sin(2*Mathf.PI*(78+39*Mathf.Exp(-30*u))*u);
            data[i]=(thud*.42f+body*1.9f)*Mathf.Exp(-12*u)*Mathf.Min(1,u*165)
                +contact*(filtered-body)+Mathf.Min(1,sole*220)*Mathf.Exp(-24*sole)*(filtered+.9f*body);
            peak=Mathf.Max(peak,Mathf.Abs(data[i]));
        }
        for(int i=0;i<data.Length;i++)data[i]/=peak;
        var clip=AudioClip.Create(dragon?"WA dragon foot":"WA kobold foot",data.Length,1,rate,false);
        clip.SetData(data,0);return clip;
    }
    public static void GroundContact(RaycastHit hit,bool dragon){
        if(!self||self.roomLevel==0||Time.timeScale==0||self.menu!="Menu_Unpaused")return;
        self.PlayFoot(hit.point,dragon);
    }
    void PlayFoot(Vector3 point,bool dragon){
        if(!koboldStep){koboldStep=FootClip(false);dragonStep=FootClip(true);}
        int slot=nextFoot++%feetAudio.Length;
        var sound=feetAudio[slot];
        if(!sound){
            var obj=new GameObject("WA contact");
            obj.transform.SetParent(transform,false);
            sound=feetAudio[slot]=obj.AddComponent<AudioSource>();
            sound.playOnAwake=false;sound.priority=24;sound.dopplerLevel=0;
            sound.rolloffMode=AudioRolloffMode.Logarithmic;
        }
        sound.transform.position=point;
        sound.spatialBlend=dragon?1:.55f;
        sound.minDistance=dragon?6:2.3f;sound.maxDistance=35;
        sound.clip=dragon?dragonStep:koboldStep;
        sound.volume=(dragon?.55f:.38f)*(roomLevel==1?.45f:roomLevel==2?1:1.45f);
        sound.pitch=.94f+.025f*((slot*3)%6);
        sound.Play();
#if MOVIE_BUILD
        MovieEvent("contact",dragon?"dragon":"kobold");
#endif
    }
}
