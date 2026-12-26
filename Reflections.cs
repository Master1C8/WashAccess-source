using UnityEngine;

public sealed partial class WashAccess
{
    readonly BreathMotion chestMotion=new BreathMotion();
    Animator gateAnimator;
    AudioLowPassFilter gateFilter;
    float gateOpen,nextWallScan;
    Vector3 wallNormal,wallPoint;
    bool haveWall;
    void InitAcoustics(){
        gateFilter=room[(int)Layer.Weather].gameObject.AddComponent<AudioLowPassFilter>();
        var echo=room[(int)Layer.Reflection];
        echo.minDistance=2.4f;
        echo.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency=3600;
    }
    void BindAcoustics(){
        gateAnimator=gatePoint?gatePoint.GetComponent<Animator>():null;
        gateOpen=gateAnimator&&!gateAnimator.GetBool("GateOpen")?0:1;
        nextWallScan=0;haveWall=false;
        chestMotion.Reset();
    }
    void RoomResponse(Vector3 ear,Vector3 nose,float dt){
        bool open=!gateAnimator||gateAnimator.GetBool("GateOpen");
        gateOpen=Mathf.MoveTowards(gateOpen,open?1:0,dt*2);
        gateFilter.cutoffFrequency=Acoustics.GateCutoff(gateOpen);
        if(gatePoint)Mix(Layer.Weather,gatePoint.position,
            WalkNWashSceneState.GetWeatherState()==WalkNWashSceneState.WeatherState.Rainy?
            .18f*Acoustics.RainGain(gateOpen):0,1.85f);
        if(Now>=nextWallScan){
            nextWallScan=Now+.25f;
            // Prefer the last wall at corners. Ignore the dragon, tools and floor.
            float best=13;
            Vector3 normal=default,point=default;
            for(int i=0;i<12;i++){
                var direction=Quaternion.Euler(0,i*30,0)*Vector3.forward;
                if(!Physics.Raycast(ear,direction,out var hit,12,1,QueryTriggerInteraction.Ignore)||
                   Mathf.Abs(hit.normal.y)>.22f||hit.rigidbody||hit.collider.transform.IsChildOf(actor))continue;
                if(gatePoint&&hit.transform.IsChildOf(gatePoint)&&open)continue;
                if(Vector3.Dot(nose-hit.point,hit.normal)<=0)continue;
                var score=hit.distance-(haveWall&&Vector3.Dot(hit.normal,wallNormal)>.96f?.45f:0);
                if(score>=best)continue;
                best=score;point=hit.point;normal=hit.normal;
            }
            haveWall=best<13;wallPoint=point;wallNormal=normal;
        }
        var direct=room[(int)Layer.Breath];
        var echo=room[(int)Layer.Reflection];
#if TEST_BUILD
        if(soundTest&&gateAnimator){
            if(open)sawGateOpen=true;
            else sawGateClosed=true;
        }
#endif
        if(!haveWall||!direct.isPlaying||direct.volume<.001f){
            echo.volume=0;if(echo.isPlaying)echo.Stop();return;
        }
        var image=nose-2*wallNormal*Vector3.Dot(nose-wallPoint,wallNormal);
        float length=Vector3.Distance(ear,image);
        int delay=Acoustics.DelaySamples(Vector3.Distance(ear,nose),length,air.frequency);
        echo.transform.position=image;
        echo.pitch=direct.pitch;
        echo.volume=Mathf.MoveTowards(echo.volume,direct.volume*.20f,dt);
        int wanted=(direct.timeSamples-delay+air.samples)%air.samples;
        if(!echo.isPlaying){echo.Play();echo.timeSamples=wanted;}
        else{
            int error=Mathf.Abs(echo.timeSamples-wanted);
            if(Mathf.Min(error,air.samples-error)>air.frequency*.025f)echo.timeSamples=wanted;
        }
#if TEST_BUILD
        if(soundTest)ObserveAcoustics(echo,delay);
#endif
    }
}
