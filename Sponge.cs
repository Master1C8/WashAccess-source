using UnityEngine;
using com.gatordragongames.washnwalk.tools;

public sealed partial class WashAccess
{
    AudioSource cleanCue;
    float nextCleanCue,otherContact=-1;
    bool spongeReachable;
    string spongeRange="";

    void InitSpongeCue(){
        cleanCue=gameObject.AddComponent<AudioSource>();
        cleanCue.spatialBlend=0;
        cleanCue.volume=.17f;
        var samples=new float[6720];
        for(int i=0;i<samples.Length;i++){
            float t=i/48000f;
            samples[i]=Mathf.Sin(2*Mathf.PI*(820*t+1600*t*t))*Mathf.Sin(Mathf.PI*i/samples.Length);
        }
        cleanCue.clip=AudioClip.Create("SpongeProgress",samples.Length,1,48000,false);
        cleanCue.clip.SetData(samples,0);
    }
    void CleanProgress(float current){
        if(!tones||!gotProgress||current<=clean||Now-touched>.65f||Now<nextCleanCue||
           !cleanCue||!ToolManager.IsValid()||!(ToolManager.GetCurrentTool()?.GetModel() is ToolModelSponge))return;
        nextCleanCue=Now+.6f;
        cleanCue.Play();
#if TEST_BUILD
        if(probe)Debug.Log($"[sponge] progress {clean:F5} -> {current:F5}");
#endif
    }
    void SpongeRange(Vector3 pos,Vector3 ray,Collider body){
        // Same origin, mask and two-metre reach as ToolModelScreenMovable.
        bool hit=Physics.Raycast(pos+ray*.1f,ray,out var first,3f,385);
        spongeReachable=hit&&first.collider==body&&first.distance<2f;
        bool touching=Now-touched<.2f&&touched>=otherContact;
        spongeRange=touching?"Контакт с драконом":
            Now-otherContact<.2f?"Губка касается другой поверхности":
            spongeReachable?"Можно дотянуться":
            hit&&first.collider!=body&&first.distance<2f?"Путь перекрыт":"Подойдите ближе";
    }
    string SpongeReport(ToolModelSponge sponge){
        float fill=(float)water.GetValue(sponge);
        if(fill<=0)return "Губка сухая. Смочите в ведре. Шифт и Ти — найти ведро";
        return $"Губка. Вода: {Mathf.CeilToInt(fill*100)}%";
    }
}
