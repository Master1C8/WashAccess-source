using UnityEngine;
using com.gatordragongames.washnwalk.tools;

public sealed partial class WashAccess
{
    static readonly System.Reflection.FieldInfo fireOrigin=typeof(WalkNWashParticleSpline).GetField("fireTransform",hidden);
    static readonly System.Reflection.FieldInfo triggerHeld=typeof(WalkNWashSplineSprayer).GetField("wantFire",hidden);
    WalkNWashSplineSprayer sprayEmitter;
    AudioSource rinseCue;
    float bodySplashAt=-10,otherSplashAt=-10,nextRinseCue;
    Vector3 bodySplashPoint;
    Collider wetBody;
    bool spraying,streamOnBody;

    void InitSprayer(){
        WalkNWashParticleSpline.splashHit+=OnWaterHit;
        rinseCue=gameObject.AddComponent<AudioSource>();
        rinseCue.spatialBlend=0;
        rinseCue.volume=.2f;
        var wave=new float[7200];
        for(int i=0;i<wave.Length;i++){
            float t=i/48000f;
            wave[i]=Mathf.Sin(2*Mathf.PI*(1250*t-1800*t*t))*Mathf.Sin(Mathf.PI*i/wave.Length);
        }
        rinseCue.clip=AudioClip.Create("FoamReduced",wave.Length,1,48000,false);
        rinseCue.clip.SetData(wave,0);
    }
    void OnWaterHit(WalkNWashParticleSpline spline,Collider hit,Vector3 point){
        if(!nozzle||!hit||!spline||fireOrigin?.GetValue(spline) as Transform!=nozzle)return;
        if(WalkNWashSceneState.TryGetActiveDragon(out var dragon)&&hit==dragon.collider){
            wetBody=hit;bodySplashPoint=point;bodySplashAt=Now;
        }else otherSplashAt=Now;
    }
    void RinseProgress(float current){
        if(!tones||!gotProgress||current>=soap||!wetBody||Now-bodySplashAt>.65f||
           Now<nextRinseCue||!rinseCue||!nozzle||!WalkNWashSceneState.TryGetActiveDragon(out var dragon)||
           dragon.collider!=wetBody)return;
        nextRinseCue=Now+.55f;
        rinseCue.Play();
#if TEST_BUILD
        if(probe)Debug.Log($"[rinse] foam {soap:F5} -> {current:F5}");
#endif
    }
    Vector3 SprayPath(float t)=>nozzle.position+nozzle.forward*(.1f+18*t)+Physics.gravity*(.5f*t*t);
    // Only preview the path while the trigger is released. Once firing,
    // report collisions from the game's own water particles.
    bool StreamPoint(Collider body,out Vector3 point){
        point=default;
        spraying=sprayEmitter&&triggerHeld?.GetValue(sprayEmitter) is true;
        streamOnBody=body&&body==wetBody&&Now-bodySplashAt<.22f&&bodySplashAt>=otherSplashAt;
        if(streamOnBody){
            point=bodySplashPoint;
            surfaceText="Струя попадает в дракона";
            return true;
        }
        if(spraying||Now-otherSplashAt<.22f){
            surfaceText=Now-otherSplashAt<.22f?"Струя попадает в другую поверхность":"Попадания пока нет";
            return false;
        }
        surfaceText="По расчёту струя пройдёт мимо";
        var origin=nozzle.position+nozzle.forward*.1f;
        var start=origin;
        for(int i=1;i<=18;i++){
            var end=SprayPath(i*.05f);
            if(Physics.Linecast(start,end,out var hit,385)){
                if(hit.collider!=body){surfaceText="По расчёту струя попадёт в другую поверхность";return false;}
                point=hit.point;
                surfaceText="По расчёту струя попадёт в дракона";
                return true;
            }
            start=end;
        }
        return false;
    }
}
