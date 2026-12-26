using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using com.gatordragongames.washnwalk.tools;
using SceneState=WalkNWashSceneState;

public sealed partial class WashAccess
{
    // Each source follows a point in world space. Unity handles listener rotation and distance.
    enum Layer { Breath, Chest, Head, Tail, FrontL, FrontR, BackL, BackR, Brush, Water, Bucket, Tap, Footing, Weather, Purr, Dip, Drips, Reflection, Count }
    readonly AudioSource[] room=new AudioSource[(int)Layer.Count];
    readonly Transform[] joints=new Transform[8];
    readonly Vector3[] previousJoint=new Vector3[8];
    AudioClip air,grain,drops,drone,breathing;
    AudioClip dunk,trickle;
    ToolModelSponge lastSponge;
    float previousSpongeWater,nextDrop;
    Transform actor,tapPoint,gatePoint;
    Vector3 ribSample;
    int breathingShape=-1;
    SkinnedMeshRenderer soundSkin;
    Vector3 lastEar,petPoint;
    Quaternion earRotation;
    float purrUntil;
#if TEST_BUILD
    int heardLayers,washLayers;
#endif
    int detailMode,roomLevel=2,rubTexture;
    float pitchScale,breathClock,textureAt=-1,dripAt,roomGain;
    bool roomLive;
    static readonly string[] detailNames={"Подробный","Сбалансированный","Иммерсивный"};
    static readonly string[] levelNames={"выключены","тихо","обычная громкость","громко"};
    // Deterministic filtered noise. Crossfade the ends to avoid a click on each loop.
    static AudioClip NoiseBed(string title,int seed,float low,float high,float flutter){
        const int rate=24000,n=rate*4,fade=1200;
        var random=new System.Random(seed);
        var data=new float[n+fade];
        float a=0,b=0,peak=0,mod=0;
        for(int i=0;i<data.Length;i++){
            float white=(float)random.NextDouble()*2-1;
            a+=high*(white-a);b+=low*(a-b);
            mod+=.002f*(white-mod);
            data[i]=(a-b)*Mathf.Clamp(1+flutter*mod,.25f,1.75f);
            peak=Mathf.Max(peak,Mathf.Abs(data[i]));
        }
        for(int i=0;i<fade;i++)data[i]=Mathf.Lerp(data[i+n],data[i],i/(float)fade);
        var samples=new float[n];
        for(int i=0;i<n;i++)samples[i]=data[i]/peak;
        if(title=="WA breath"){
            // Two broad, slightly irregular resonances give the snout a lower
            // texture than the rain. The inhale and exhale control pitch in Mix.
            float lo=0,v=0,hi=0,w=0;
            for(int i=0;i<n;i++){
                float s=samples[i];
                v+=.031f*(s-lo-.17f*v);lo+=.031f*v;
                w+=.071f*(s-hi-.22f*w);hi+=.071f*w;
                float blend=Mathf.Min(1,Mathf.Min(i,n-1-i)/600f);
                samples[i]=Mathf.Clamp(.70f*s+blend*(1.02f*lo+.72f*hi),-1,1);
            }
        }
        var clip=AudioClip.Create(title,n,1,rate,false);
        clip.SetData(samples,0);return clip;
    }
    static AudioClip MakeWater(){
        const int rate=24000;
        var wave=new float[rate];
        var random=new System.Random(75);
        for(int j=0;j<36;j++){
            int start=(int)(random.NextDouble()*.84*rate);
            float f=260+1100*(float)random.NextDouble();
            for(int i=0;i<3200;i++){
                float t=i/(float)rate;
                wave[start+i]+=.23f*Mathf.Sin(2*Mathf.PI*f*t*(1+2*t))*Mathf.Exp(-48*t)*Mathf.Min(1,t*800);
            }
        }
        var clip=AudioClip.Create("WA bubbles",wave.Length,1,rate,false);
        clip.SetData(wave,0);return clip;
    }
    static AudioClip SpongeWater(bool dip){
        const int rate=24000;
        var data=new float[dip?rate:rate/2];
        var rng=new System.Random(dip?81:92);
        float Rand()=>(float)rng.NextDouble();
        for(int n=0;n<(dip?72:3);n++){
            int start=(int)(rate*Rand()*(dip?.53f:.19f));
            float hz=dip?140+Rand()*700:550+Rand()*550;
            for(int i=0;i<6000;i++){
                float t=i/(float)rate;
                data[start+i]+=Mathf.Min(1,t*900)*Mathf.Exp(-36*t)*Mathf.Sin(2*Mathf.PI*hz*t*(1+3*t));
            }
        }
        float low=0,high=0,peak=.001f;
        for(int i=0;i<data.Length;i++){
            float t=i/(float)rate;
            low+=.38f*(Rand()*2-1-low);high+=.045f*(low-high);
            if(dip)data[i]+=6*(low-high)*Mathf.Min(1,t*70)*Mathf.Exp(-5*t);
            peak=Mathf.Max(peak,Mathf.Abs(data[i]));
        }
        for(int i=0;i<data.Length;i++)data[i]/=peak;
        var clip=AudioClip.Create(dip?"WA sponge dip":"WA sponge drops",data.Length,1,rate,false);
        clip.SetData(data,0);return clip;
    }
    void InitRoom(){
        dunk=SpongeWater(true);trickle=SpongeWater(false);
        breathing=NoiseBed("WA breath",81,.014f,.082f,3);
        air=NoiseBed("WA air",27,.055f,.24f,5);
        drone=NoiseBed("WA chest",54,.013f,.037f,3);
        grain=NoiseBed("WA scales",11,.27f,.77f,15);
        drops=MakeWater();
        for(int i=0;i<room.Length;i++){
            var layer=(Layer)i;
            var node=new GameObject("WA "+layer);
            node.transform.SetParent(transform,false);
            var source=room[i]=node.AddComponent<AudioSource>();
            AudioHelper.SetupAudioSourceForSFX(source);
            source.playOnAwake=false;source.loop=layer!=Layer.Tap&&layer!=Layer.Dip&&layer!=Layer.Drips;
            source.dopplerLevel=0;source.spatialBlend=1;source.volume=0;
            source.minDistance=layer==Layer.Breath?6f:1.3f;source.maxDistance=32;
            if(layer==Layer.Breath){
                source.outputAudioMixerGroup=null;
                source.priority=20;
            }
            if(layer==Layer.Dip)source.minDistance=3;
            source.rolloffMode=AudioRolloffMode.Logarithmic;
            source.clip=layer switch {
                Layer.Breath=>breathing,
                Layer.Weather or Layer.Water or Layer.Reflection=>air,
                Layer.Chest or Layer.Footing or Layer.Purr=>drone,
                Layer.Bucket or Layer.Tap=>drops,
                Layer.Dip=>dunk,Layer.Drips=>trickle,
                _=>grain
            };
        }
        InitAcoustics();
    }
    void QuietRoom(){
        if(!roomLive)return;
        foreach(var a in room)if(a){a.volume=0;a.Stop();}
        roomLive=false;roomGain=0;lastSponge=null;chestMotion.Reset();nextWallScan=0;
    }
    void ReleaseRoom(){
        QuietRoom();
        foreach(var clip in new[]{air,grain,drone,drops,dunk,trickle,breathing,koboldStep,dragonStep})if(clip)Destroy(clip);
    }
    void Mix(Layer layer,Vector3 where,float volume,float pitch){
        var a=room[(int)layer];
        a.transform.position=where;
        // Stereo panning alone cannot distinguish a source behind the listener.
        var direction=earRotation*(where-lastEar).normalized;
        a.pitch=pitch*(1+.09f*direction.y+.13f*Mathf.Min(0,direction.z));
        a.volume=Mathf.MoveTowards(a.volume,volume*roomGain,Time.unscaledDeltaTime*1.25f);
        if(a.volume>.001f&&!a.isPlaying){a.Play();a.timeSamples=(int)layer*5237%a.clip.samples;}
        else if(a.volume<=.001f&&a.isPlaying)a.Stop();
#if TEST_BUILD
        int bit=1<<(int)layer;
        if(walk&&(heardLayers&bit)==0&&a.isPlaying&&a.volume>.008f){
            heardLayers|=bit;Debug.Log($"[layer] {layer} point={where} volume={a.volume:F3}");
        }
        if(walk&&(washLayers&bit)==0&&a.isPlaying&&a.volume>.008f&&SceneState.GetDragonState()==SceneState.DragonState.WaitingOnBeingWashed){
            washLayers|=bit;Debug.Log($"[wash-layer] {layer} point={where} volume={a.volume:F3}");
        }
#endif
    }
    void BindSound(SceneState.DragonDescription d){
        soundSkin=d.skin;actor=d.skin.transform.root;
        var rig=d.skin.bones;
        Transform Bone(string name)=>rig.FirstOrDefault(t=>t&&t.name==name);
        joints[0]=Bone("c_nose_03.x")??d.headTransform;
        joints[1]=Bone("spine_03.x")??Bone("c_spline_02.x")??Bone("root.x");
        joints[2]=d.headTransform;
        joints[3]=Bone("c_tail_07.x")??Bone("c_tail_03.x");
        joints[4]=Bone("hand.l")??Bone("foot_dupli_001.l");
        joints[5]=Bone("hand.r")??Bone("foot_dupli_001.r");
        joints[6]=Bone("foot.l");joints[7]=Bone("foot.r");
        pitchScale=actor.name.Contains("Alexander")?.69f:actor.name.Contains("Conrad")?.84f:1.07f;
        // Sample a point off the joint axis so rotation and scale of the
        // rib cage are visible even when the spine pivot is stationary.
        if(joints[1])ribSample=joints[1].InverseTransformPoint(joints[1].position+Vector3.up*.45f);
        breathingShape=-1;
        var mesh=d.skin.sharedMesh;
        if(mesh)for(int i=0;i<mesh.blendShapeCount;i++){
            var name=mesh.GetBlendShapeName(i).ToLowerInvariant();
            if(name.Contains("inhale")||name.Contains("breath")){breathingShape=i;break;}
        }
        breathClock=purrUntil=0;
        tapPoint=FindFirstObjectByType<InteractableWaterSource>()?.transform;
        gatePoint=FindFirstObjectByType<GateController>()?.transform;
        BindAcoustics();
        dripAt=Now+2;
#if TEST_BUILD
        if(walk)Debug.Log($"[room] {actor.name} pitch={pitchScale} joints={joints.Count(t=>t)} tap={!!tapPoint} gate={!!gatePoint}");
#endif
    }
    string PersistAudio(){
        if(!AccessPreferences.Save(Profile(),detailMode,roomLevel))
            return ". Настройки не сохранены. Действуют до выхода из игры";
        return "";
    }
    void Soundscape(Keyboard k){
        if(!SceneState.TryGetActiveDragon(out var d)||!d.skin||!d.skin.gameObject.activeInHierarchy||
           SceneState.GetDragonState() is SceneState.DragonState.WaitingToAppear or SceneState.DragonState.Exited||
           !d.headTransform||!ToolManager.IsValid()||!MenuManager.actions.Player.enabled||Time.timeScale==0||
           menu!="Menu_Unpaused"||sceneHint!=""){
            QuietRoom();return;
        }
        if(k!=null&&k.f6Key.wasPressedThisFrame){
            detailMode=(detailMode+1)%3;
            Say(detailNames[detailMode]+" режим. Кью — цель, Пи — задание, Шифт Ви — реакция"+PersistAudio());
        }
        if(k!=null&&k.f7Key.wasPressedThisFrame){
            roomLevel=(roomLevel+1)%4;
            Say("Звуки окружения: "+levelNames[roomLevel]+PersistAudio());
        }
        if(roomLevel==0){foreach(var foot in feetAudio)if(foot&&foot.isPlaying)foot.Stop();QuietRoom();return;}
        if(!look)look=FindFirstObjectByType<LookController>();
        if(!look){QuietRoom();return;}
        if(!air)InitRoom();
        if(soundSkin!=d.skin){QuietRoom();BindSound(d);}
        var ear=LookController.GetLookPosition();
        float dt=Mathf.Max(.001f,Time.deltaTime);
        float speed=roomLive?Vector3.Distance(ear,lastEar)/dt:0;
        lastEar=ear;earRotation=Quaternion.Inverse(LookController.GetLookRotation());
        if(!roomLive){
            for(int i=0;i<8;i++)if(joints[i])previousJoint[i]=actor.InverseTransformPoint(joints[i].position);
            roomLive=true;
        }
        float gain=roomLevel==1?.45f:roomLevel==2?1:1.55f;
        if(DialogCommands.IsDialogueRunning||Busy())gain*=.55f;
        roomGain=Mathf.MoveTowards(roomGain,gain,dt*3);
        breathClock=Mathf.Repeat(breathClock+dt*pitchScale/4.4f,1);
        bool stationary=SceneState.GetDragonState()==SceneState.DragonState.WaitingOnBeingWashed;
#if TEST_BUILD
        bool animated=false;
#endif
        if(stationary&&d.animator&&d.animator.isActiveAndEnabled&&d.animator.layerCount>0){
            var cycle=d.animator.GetCurrentAnimatorStateInfo(0);
            if(cycle.loop&&cycle.length>.25f&&cycle.length<120&&!d.animator.IsInTransition(0)){
                breathClock=BreathMotion.Phase(cycle.normalizedTime,cycle.length,pitchScale);
#if TEST_BUILD
                animated=true;
#endif
            }
        }
        float inhale=Mathf.Sin(Mathf.PI*Mathf.Clamp01(breathClock/.36f));
        float exhale=Mathf.Sin(Mathf.PI*Mathf.Clamp01((breathClock-.4f)/.51f));
        var nose=joints[0]?joints[0].position:d.headTransform.position;
        var chest=joints[1]?joints[1].position:d.skin.bounds.center;
        float restIn=inhale,restOut=exhale;
        if(joints[1]){
            float sample=breathingShape>=0?d.skin.GetBlendShapeWeight(breathingShape)*.0005f:
                joints[1].TransformPoint(ribSample).y-actor.position.y;
            chestMotion.Follow(sample,dt,stationary,ref inhale,ref exhale);
        }
#if TEST_BUILD
        if(walk&&stationary)ObserveMotion(d.animator,animated);
#endif
        float facing=Vector3.Dot((nose-d.headTransform.position).normalized,(ear-nose).normalized);
        // Retain an audible cycle when rib displacement is too small to measure.
        inhale=Mathf.Max(inhale,.65f*restIn);
        exhale=Mathf.Max(exhale,.65f*restOut);
        Mix(Layer.Breath,nose,(.48f*inhale+.72f*exhale)*(.87f+.13f*facing),pitchScale*(.70f+.56f*inhale+.08f*facing));
#if MOVIE_BUILD
        if(recording&&Time.frameCount%12==0)
            MovieEvent("breath",$"{room[(int)Layer.Breath].volume:F3} {Vector3.Distance(nose,ear):F2}");
#endif
        Mix(Layer.Chest,chest,(.035f+.23f*exhale)/pitchScale,pitchScale*(.84f+.13f*inhale));
        for(int i=2;i<8;i++){
            if(!joints[i])continue;
            var p=joints[i].position;
            var local=actor.InverseTransformPoint(p);
            float rate=actor.TransformVector(local-previousJoint[i]).magnitude/dt;
            previousJoint[i]=local;
            float motion=rate>14?0:Mathf.Clamp01((rate-.14f)*.55f);
            Mix((Layer)i,p,motion*(i==3?.27f:.18f),pitchScale*(i==3?.62f:i==2?.86f:.44f)+motion*.18f);
        }
        var model=ToolManager.GetCurrentTool()?.GetModel();
        bool rub=model is ToolModelSponge&&Now-touched<.17f&&touched>=otherContact;
        bool pet=touchingHead&&Now-lastRub<.18f;
        int state=Now-textureAt<.25f?rubTexture:0;
        Mix(Layer.Brush,rub?contact:petPoint,rub?.22f:pet?.09f:0,rub?(state==3?.51f:state==2?1.18f:.82f):.64f);
        var sponge=model as ToolModelSponge;
        if(sponge){
            float wet=(float)water.GetValue(sponge);
            var hand=ear+LookController.GetLookRotation()*new Vector3(.38f,-.42f,.65f);
            var dip=room[(int)Layer.Dip];
            var drip=room[(int)Layer.Drips];
            dip.volume=.62f*roomGain;drip.volume=.21f*roomGain;
            if(lastSponge==sponge&&wet>previousSpongeWater+.001f){
                var target=Interactable.GetCachedInteractable() as InteractableWetSponge;
                dip.transform.position=target?target.transform.position:hand;
                dip.Play();nextDrop=Now+.85f;
#if TEST_BUILD
                Debug.Log($"[wash-layer] Dip {previousSpongeWater:F2}->{wet:F2}");
#endif
            }else if(wet>.1f&&Now>=nextDrop&&!rub){
                drip.transform.position=hand;drip.pitch=.94f+.15f*Mathf.Sin(Now*3);
                drip.Play();nextDrop=Now+Mathf.Lerp(4.2f,1.55f,wet);
#if TEST_BUILD
                Debug.Log($"[wash-layer] Drips wet={wet:F2}");
#endif
            }
            previousSpongeWater=wet;
        }
        lastSponge=sponge;
        float pleasure=Mathf.Clamp01((purrUntil-Now)*1.6f);
        Mix(Layer.Purr,d.headTransform.position,pleasure*(.145f+.064f*Mathf.Sin(Time.time*83*pitchScale)),pitchScale*.91f);
        bool jet=model is ToolModelSprayer&&wetBody&&wetBody==d.collider&&Now-bodySplashAt<.18f&&bodySplashAt>=otherSplashAt;
        Mix(Layer.Water,bodySplashPoint,jet?.21f:0,1.65f);
        float fill=model is ToolModelBucket bucket?bucket.fillAmount:0;
        Mix(Layer.Bucket,ear+LookController.GetLookRotation()*new Vector3(.4f,-.55f,.6f),
            .23f*fill*Mathf.Clamp01((speed-.4f)/2),.7f+.12f*fill);
        Mix(Layer.Footing,ear-Vector3.up*1.65f,aboard&&walker&&walker.IsGrounded?.12f*Mathf.Clamp01(speed-.35f):0,.64f);
        RoomResponse(ear,nose,dt);
        var tap=room[(int)Layer.Tap];
        if(tapPoint&&Now>dripAt){
            dripAt=Now+4.7f+.85f*Mathf.Sin(Now);
            tap.transform.position=tapPoint.position;tap.pitch=1.3f;tap.Play();
#if TEST_BUILD
            if(walk&&tap.isPlaying&&(heardLayers&(1<<(int)Layer.Tap))==0){
                heardLayers|=1<<(int)Layer.Tap;Debug.Log("[layer] Tap point="+tap.transform.position);
            }
#endif
        }
        tap.volume=.115f*roomGain;
    }
}
