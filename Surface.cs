using System;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;
using com.gatordragongames.washnwalk.tools;

public sealed partial class WashAccess
{
    static readonly FieldInfo scene=typeof(WalkNWashSceneState).GetField("instance",BindingFlags.Static|BindingFlags.NonPublic);
    static readonly FieldInfo evaluator=typeof(WalkNWashSceneState).GetField("cleanEvaluate",hidden);
    static readonly FieldInfo scratch=typeof(WalkNWashCleanEvaluate).GetField("scratch",hidden);
    static readonly FieldInfo mask=typeof(WalkNWashCleanEvaluate).GetField("blitMask",hidden);
    static readonly FieldInfo shader=typeof(WalkNWashCleanEvaluate).GetField("testShader",hidden);
    Material initialMaterial;
    RenderTexture initial;
    MaterialPropertyBlock props;
    readonly List<Vector3> vertices=new List<Vector3>();
    Mesh baked;
    SkinnedMeshRenderer skin;
    // The game's SkinnedMeshBaker places baked vertices in the walkable
    // collider's frame. The renderer may have a different scale (Alexander).
    Transform surfaceFrame;
    int[] indices;
    Vector2[] uv;
    Color32[] pixels;
    int width,height;
    bool reading,tones=true;
    int readGeneration,maskFailures;
    float readDeadline,retrySurface,lastMask;
    void InvalidateSurface(){
        ++readGeneration;
        reading=mapped=sparseDirt=radarClear=false;
        pixels=null;indices=null;uv=null;
        washPath.until=0;approachPoint=null;radarAdvice=lastAdvice="";
        radarPoint=null;radarAim=default;radarAt=textureAt=-10;
        touched=otherContact=-10;
        width=height=rubTexture=0;
        region=spokenRegion="";
        ClearLeg();dirtSamples.Clear();foamSamples.Clear();foamMapped=false;foamPixels=0;candidates.Clear();
        if(surface)surface.volume=0;
        surfaceText="Вне тела";
    }
    void SurfaceFault(string reason){
        InvalidateSurface();
        retrySurface=Now+Math.Min(8,1<<Math.Min(3,maskFailures++));
        surfaceText="Радар временно недоступен. Повторяю проверку";
        if(maskFailures==1){
            Debug.LogWarning("[WA] radar retry scheduled "+reason);
            Say(surfaceText,0,Cue.Action);
        }
    }
    bool announceRegion=true;
    string spokenRegion="",region="";
    float regionSince;
    float nextBake,nextRead,touched=-1;
    Vector3 contact;
    Transform[] bones;
    static string Region(Vector3 p,Transform[] transforms){
        string result="Тело";
        float best=.7f;
        foreach(var bone in transforms){
            if(!bone)continue;
            float dist=(bone.position-p).sqrMagnitude;
            if(dist>=best)continue;
            var n=bone.name.ToLowerInvariant();
            string part=n.Contains("wing")?"Крыло":n.Contains("tail")?"Хвост":
                n.Contains("neck")?"Шея":n.Contains("head")||n.Contains("jaw")||n.Contains("snout")?"Голова":
                n.Contains("foot")||n.Contains("hand")||n.Contains("paw")?"Лапа":
                n.Contains("leg")||n.Contains("thigh")?"Нога":n.Contains("arm")?"Передняя лапа":
                n.Contains("spine")||n.Contains("chest")?"Туловище":null;
            if(part!=null){best=dist;result=part;}
        }
        return result;
    }
    Vector3? radarPoint;
    float radarAt;
    bool radarClear;
    Access radarAccess;
    readonly List<(Vector3 local,float score)> ranked=new List<(Vector3,float)>();
    static Access ProbeStain(Vector3 eye,Vector3 point,Collider body,bool sponge){
        var ray=point-eye;
        float distance=ray.magnitude;
        if(!body||distance<=.1f)return Access.Blocked;
        ray/=distance;
        if(!Physics.Raycast(eye+.1f*ray,ray,out var hit,distance+.08f,385))return Access.Blocked;
        return Reach.Classify(hit.collider==body,hit.distance,distance,sponge);
    }
    static readonly FieldInfo spraySource=typeof(ToolModelSprayer).GetField("sprayer",hidden);
    static readonly FieldInfo nozzleField=typeof(WalkNWashSplineSprayer).GetField("nozzleTransform",hidden);
    Transform nozzle;
    Vector3 radarAim;
    Vector3 SprayCorrection(Vector3 target){
        var diff=target-nozzle.position;
        float flight=Mathf.Max(0,diff.magnitude-.1f)/18;
        return Quaternion.Inverse(nozzle.rotation)*(diff-.5f*Physics.gravity*flight*flight);
    }
    Vector3 SprayAim(Vector3 local,Vector3 target){
        // The nozzle swings as the character moves. Use it for fine alignment
        // once the target is in front, keeping the bearing stable during turns.
        if(!nozzle||local.normalized.z<.9f)return local;
        var corrected=SprayCorrection(target);
        return Vector3.RotateTowards(local,corrected,.21f,0);
    }
    readonly Dictionary<Vector3Int,(Vector3 local,float score)> candidates=new Dictionary<Vector3Int,(Vector3,float)>();
    readonly List<(int face,Vector2 weights,Vector2 tex)> dirtSamples=new List<(int,Vector2,Vector2)>();
    readonly List<(int face,Vector2 weights,Vector2 tex)> foamSamples=new List<(int,Vector2,Vector2)>();
    int foamPixels;
    bool sparseDirt,mapped,foamMapped;
    // Tiny stains can fit entirely between vertices. For sparse masks cache
    // pixel centres in triangle coordinates so they follow each animation.
    void MapStains(){
        dirtSamples.Clear();
        mapped=true;sparseDirt=false;
        int count=0;
        foreach(var p in pixels)if(p.b>20&&++count>16000&&!legMovie)return;
        if(count==0)return;
        sparseDirt=!legMovie;
        MapPixels(false,dirtSamples);
    }
    void MapPixels(bool rinse,List<(int face,Vector2 weights,Vector2 tex)> output){
        output.Clear();
        for(int i=0;i<indices.Length;i+=3){
            var a=uv[indices[i]];var b=uv[indices[i+1]];var c=uv[indices[i+2]];
            var min=Vector2.Min(a,Vector2.Min(b,c));
            var max=Vector2.Max(a,Vector2.Max(b,c));
            var u=b-a;var v=c-a;
            float det=u.x*v.y-u.y*v.x;
            if(Mathf.Abs(det)<1e-10f)continue;
            int endX=Mathf.Min(width-1,(int)(max.x*width)),endY=Mathf.Min(height-1,(int)(max.y*height));
            for(int y=Mathf.Max(0,(int)(min.y*height));y<=endY;y++)
            for(int x=Mathf.Max(0,(int)(min.x*width));x<=endX;x++){
                var pixel=pixels[y*width+x];
                if((rinse?pixel.g:pixel.b)<=20)continue;
                var tex=new Vector2((x+.5f)/width,(y+.5f)/height);
                var q=tex-a;
                float s=(q.x*v.y-q.y*v.x)/det,t=(u.x*q.y-u.y*q.x)/det;
                if(s>=0&&t>=0&&s+t<=1)output.Add((i,new Vector2(s,t),tex));
            }
        }
    }
    void Radar(Vector3 pos,Quaternion aim,bool rinse,Collider body){
        approachPoint=null;radarPoint=null;radarClear=false;radarAccess=Access.Blocked;
        if(pixels==null)return;
#if MOVIE_BUILD
        if(legMovie&&recording&&dirtSamples.Count>0){LegRadar(pos,aim);return;}
#endif
        if(foreleg&&!Scanning&&!rinse&&mapped){LegRadar(pos,aim);return;}
        // Rank surface samples by aim and range. The beacon does not move the view.
        Vector3 eye=surfaceFrame.InverseTransformPoint(pos);
        var inv=Quaternion.Inverse(aim);
        var toWorld=surfaceFrame.localToWorldMatrix;
        candidates.Clear();
        float best=float.PositiveInfinity;
        Vector3 target=default;
        void Consider(Vector3 v,Vector2 tex){
            var p=Sample(tex);
            int strength=SurfaceSignal.Strength(p.r,p.g,p.b,rinse);
            if(strength<=20)return;
            var local=inv*toWorld.MultiplyVector(v-eye);
            float dist=local.magnitude;
            if(dist<.05f)return;
            float score=dist*(1.45f-local.z/dist)+.8f*(1-strength/255f);
            // Prefer the centre of a stain over isolated edge pixels.
            if(!rinse){
                int nearby=0;
                int x=(int)(tex.x*width),y=(int)(tex.y*height);
                for(int dy=-3;dy<=3;dy+=3)
                for(int dx=-3;dx<=3;dx+=3){
                    if(x+dx<0||x+dx>=width||y+dy<0||y+dy>=height)continue;
                    var q=pixels[(y+dy)*width+x+dx];
                    nearby+=Math.Max(0,q.b-q.r);
                }
                score+=2.5f*(1-nearby/2295f);
            }
            var cell=Vector3Int.RoundToInt(local*6);
            if(!candidates.TryGetValue(cell,out var other)||score<other.score)candidates[cell]=(local,score);
        }
        for(int i=0;i<vertices.Count;i+=!rinse||sparseDirt?1:3)Consider(vertices[i],uv[i]);
        // Sprayed foam can also lie outside the original dirt mask. During
        // the last pass, resolve its own pixel centres against the current mesh.
        bool fineRinse=rinse&&foamPixels>0&&(foamPixels<=512||candidates.Count==0);
        if(fineRinse&&!foamMapped){
            MapPixels(true,foamSamples);
            foamMapped=true;
#if TEST_BUILD
            if(probe&&candidates.Count==0)Debug.Log($"[radar] foam fallback pixels={foamPixels} mapped={foamSamples.Count}");
#endif
        }
        if(fineRinse||sparseDirt&&!rinse){
            foreach(var sample in fineRinse?foamSamples:dirtSamples){
                int i=sample.face;
                var a=vertices[indices[i]];var b=vertices[indices[i+1]];var c=vertices[indices[i+2]];
                Consider(a+(b-a)*sample.weights.x+(c-a)*sample.weights.y,sample.tex);
            }
        }
        // A clear nearby point always wins over a distant or occluded one.
        ranked.Clear();
        foreach(var sample in candidates.Values)ranked.Add(sample);
        ranked.Sort((a,b)=>a.score.CompareTo(b.score));
        foreach(var sample in ranked){
            var access=ProbeStain(pos,pos+aim*sample.local,body,!rinse);
            if(!Reach.Better(access,sample.score,radarAccess,best))continue;
            best=sample.score;target=sample.local;radarAccess=access;
            if(access==Access.Ready)break;
        }
        radarClear=radarAccess!=Access.Blocked;
        if(best<float.PositiveInfinity){
            radarPoint=pos+aim*target;
            radarAt=Now;
            radarAim=rinse?SprayAim(target,radarPoint.Value):target;
            GuideStain(pos,body,!rinse);
        }
    }
    string surfaceText="Вне тела";
    AudioSource surface;
    void InitSurface(){
        InitSpongeCue();
        InitSprayer();
        props=new MaterialPropertyBlock();
        baked=new Mesh();
        baked.MarkDynamic();
        surface=gameObject.AddComponent<AudioSource>();
        surface.spatialBlend=0;
        surface.loop=true;
        surface.volume=0;
        float[] wave=new float[4800];
        for(int i=0;i<wave.Length;i++) wave[i]=Mathf.Sin(i*2*Mathf.PI*320/48000);
        surface.clip=AudioClip.Create("Surface",wave.Length,1,48000,false);
        surface.clip.SetData(wave,0);
        ToolModelSponge.spongeRubbed+=Rub;
    }
    void Rub(ToolModelSponge sponge,Collider hit,Vector3 point,Vector3 normal){
        if(!WalkNWashSceneState.TryGetActiveDragon(out var dragon)||!hit||hit!=dragon.collider){
            otherContact=Now;return;
        }
        touched=Now;contact=point;
    }
    void OnDestroy(){
        ++readGeneration;
#if DEMO_BUILD
        ReleaseCapture();
        foreach(var maskTexture in masks)if(maskTexture)Destroy(maskTexture);
#endif
        if(talkSound&&talkSound.clip)Destroy(talkSound.clip);
        ReleaseRoom();
        DetachTask();
        DragonBarkMachine.barkTransitionFromTo-=PoseChanged;
        PlapperHand.RubEvent-=HandRub;
        ToolModelSponge.spongeRubbed-=Rub;
        WalkNWashParticleSpline.splashHit-=OnWaterHit;
        if(rinseCue&&rinseCue.clip)Destroy(rinseCue.clip);
        if(baked) Destroy(baked);
        if(initialMaterial) Destroy(initialMaterial);
        if(initial) Destroy(initial);
        if(cleanCue&&cleanCue.clip)Destroy(cleanCue.clip);
        if(tapSound)Destroy(tapSound);
    }
    void ReadMask(){
        if(reading&&Now>readDeadline){SurfaceFault("readback timeout");return;}
        if(reading||Now<nextRead)return;
        // A dialogue, pause or loss of focus can suspend sampling for minutes.
        // Discard the old map, but try a fresh read immediately on return.
        if(pixels!=null&&Now-lastMask>2)InvalidateSurface();
        nextRead=Now+.25f;
        var state=scene.GetValue(null);
        if(state==null)return;
        var eval=evaluator.GetValue(state);
        var rt=eval==null?null:scratch.GetValue(eval) as RenderTexture;
        if(!rt)return;
        // Before both decal maps exist the game's own scratch texture is uninitialised.
        // Evaluate the same shader in a private buffer with the missing layers empty.
        if(!rt.IsCreated()){
            var baseMask=mask.GetValue(eval) as RenderTexture;
            var testShader=shader.GetValue(eval) as Shader;
            if(!baseMask||!testShader||!skin.sharedMaterial||!skin.sharedMaterial.HasProperty("_DirtyMap"))return;
            var dirt=skin.sharedMaterial.GetTexture("_DirtyMap");
            if(!dirt)return;
            if(!initialMaterial)initialMaterial=new Material(testShader);
            if(!initial)initial=new RenderTexture(512,512,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            skin.GetPropertyBlock(props);
            initialMaterial.SetTexture("_DirtyMap",dirt);
            initialMaterial.SetTexture("_CleaningMask",props.GetTexture("_CleaningMask")??Texture2D.blackTexture);
            initialMaterial.SetTexture("_RinsingMask",props.GetTexture("_RinsingMask")??Texture2D.whiteTexture);
            Graphics.Blit(baseMask,initial,initialMaterial);
            rt=initial;
        }
        int mip=0;
        while((rt.width>>mip)>512&&mip+1<rt.mipmapCount)mip++;
        var owner=skin;
        int ticket=++readGeneration;
        reading=true;
        readDeadline=Now+2;
        AsyncGPUReadback.Request(rt,mip,TextureFormat.RGBA32,r=>{
            if(!this||ticket!=readGeneration)return;
            reading=false;
            if(!owner||skin!=owner)return;
            try{
#if TEST_BUILD
            if(recoveryTest&&!faultRadar&&pixels!=null){
                faultRadar=true;
                SurfaceFault("injected readback error");
                Debug.Log($"[recovery] pixels={pixels!=null} target={radarPoint.HasValue} reading={reading} mapped={mapped}");
                return;
            }
#endif
            if(r.hasError){SurfaceFault("GPU readback");return;}
            var data=r.GetData<Color32>();
            width=r.width;height=r.height;
            if(data.Length==0||data.Length!=width*height){SurfaceFault("mask size");return;}
            if(pixels==null||pixels.Length!=data.Length)pixels=new Color32[data.Length];
            data.CopyTo(pixels);
            foamMapped=false;
            foamPixels=0;
            foreach(var pixel in pixels)if(pixel.g>20)foamPixels++;
            if(!mapped&&indices!=null&&uv!=null&&uv.Length==vertices.Count)MapStains();
#if MOVIE_BUILD && ENGLISH_BUILD
            RecordLegMask();
#endif
            lastMask=Now;
            if(maskFailures>0){
                Debug.Log("[WA] radar recovered");
                Say("Радар снова работает",0,Cue.Action);
                maskFailures=0;
            }
#if TEST_BUILD
            if(probe){
                int dirty=0,baseCount=0,covered=0;
                foreach(var p in pixels){if(p.b-p.r>20){dirty++;if(p.g>20)covered++;}if(p.b>20)baseCount++;}
                Debug.Log($"[WA] mask initial={rt==initial} dirty={dirty} soap={foamPixels} base={baseCount} covered={covered}");
            }
#endif
            }catch(Exception e){SurfaceFault(e.Message);}
        });
    }
    // Intersect the deformed mesh directly; never add colliders to the game.
    bool Trace(Vector3 origin,Vector3 direction,out Vector2 tex,out Vector3 point){
        var matrix=surfaceFrame.worldToLocalMatrix;
        var o=matrix.MultiplyPoint3x4(origin);
        var d=matrix.MultiplyVector(direction);
        float best=12;
        tex=default;
        for(int i=0;i<indices.Length;i+=3){
            int a=indices[i],b=indices[i+1],c=indices[i+2];
            var p=vertices[a];
            var e1=vertices[b]-p;
            var e2=vertices[c]-p;
            var h=Vector3.Cross(d,e2);
            float det=Vector3.Dot(e1,h);
            if(Mathf.Abs(det)<1e-10f)continue;
            var s=o-p;
            float u=Vector3.Dot(s,h)/det;
            if(u<0||u>1)continue;
            var q=Vector3.Cross(s,e1);
            float v=Vector3.Dot(d,q)/det;
            if(v<0||v+u>1)continue;
            float t=Vector3.Dot(e2,q)/det;
            if(t<.05f||t>=best)continue;
            best=t;
            tex=uv[a]*(1-u-v)+uv[b]*u+uv[c]*v;
        }
        point=origin+direction*best;
        return best<12;
    }
    Color32 Sample(Vector2 tex){
        int x=Mathf.Clamp((int)(tex.x*width),0,width-1);
        int y=Mathf.Clamp((int)(tex.y*height),0,height-1);
        return pixels[y*width+x];
    }
    int State(Vector2 tex){
        if(pixels==null)return 0;
        var p=Sample(tex);
        // Same RGB channels as CleanStateQuery: clean, soapy, initial dirt.
        if(p.g>20)return 3;
        return p.b-p.r>20?2:1;
    }
    void Surface(Keyboard k,Vector3 pos,Quaternion rot,ToolModel model){
        if(k.uKey.wasPressedThisFrame){announceRegion=!announceRegion;Say(announceRegion?"Названия областей включены":"Названия областей выключены");}
        if(k.gKey.wasPressedThisFrame){tones=!tones;Say(tones?"Звук поверхности включён":"Звук поверхности выключен");}
        if(!k.yKey.isPressed||Scanning||!(model is ToolModelSponge))foreleg=false;
        if(k.yKey.wasPressedThisFrame&&k.leftShiftKey.isPressed&&model is ToolModelSponge&&FirstVisit()&&!Scanning){
            ClearLeg();foreleg=true;
        }
        if(!k.yKey.isPressed&&!Scanning){approachPoint=null;radarPoint=null;radarClear=false;lastAdvice="";washPath.until=0;}
        if(Now<retrySurface||Now<nextBake&&!k.qKey.wasPressedThisFrame&&!k.yKey.wasPressedThisFrame&&
           !(k.yKey.isPressed&&k.oKey.wasPressedThisFrame))return;
        nextBake=Now+.13f;
        surfaceText="Вне тела";
        surface.volume=0;
        try{
            if(!WalkNWashSceneState.TryGetActiveDragon(out var dragon)||!dragon.skin||!dragon.skin.enabled||!dragon.skin.gameObject.activeInHierarchy){
                if(!ReferenceEquals(skin,null)){InvalidateSurface();skin=null;}
                return;
            }
            surfaceFrame=dragon.collider?dragon.collider.transform:dragon.skin.transform;
            if(skin!=dragon.skin){
                InvalidateSurface();
                skin=dragon.skin;bones=skin.bones;
                nextRead=0;
            }
            ReadMask();
            if(maskFailures>0){
                surfaceText="Радар временно недоступен. Повторяю проверку";
                return;
            }
            Vector2 aim=model is ToolModelScreenMovable?(Vector2)offset.GetValue(model):Vector2.zero;
            if(model is ToolModelSprayer sprayer){
                sprayEmitter=spraySource?.GetValue(sprayer) as WalkNWashSplineSprayer;
                nozzle=sprayEmitter?nozzleField?.GetValue(sprayEmitter) as Transform:null;
                CheckMusicRisk();
            }else{
                waterRisk=false;
                nozzle=null;sprayEmitter=null;wetBody=null;
                spraying=streamOnBody=false;
                bodySplashAt=otherSplashAt=-10;
            }
            var direction=rot*Quaternion.Euler(-aim.y,aim.x,0);
            var ray=direction*Vector3.forward;
            bool sponge=model is ToolModelSponge;
            if(sponge){
                SpongeRange(pos,ray,dragon.collider);
                if(spongeReachable||Now-otherContact<.2f||Now-touched<.2f)surfaceText=spongeRange;
            }
            bool radar=Scanning||k!=null&&k.yKey.isPressed;
            Vector3 impact=default;
            bool streamHits=nozzle&&StreamPoint(dragon.collider,out impact);
            if(!radar&&(nozzle?!streamHits:!skin.bounds.IntersectRay(new Ray(pos,ray))))return;
            skin.BakeMesh(baked);
            baked.GetVertices(vertices);
            if(indices==null){
                indices=baked.triangles;
                uv=baked.uv;
                if(probe)Debug.Log($"[WA] mesh {vertices.Count}, UV {uv.Length}, faces {indices.Length/3}");
                if(uv.Length!=vertices.Count)throw new InvalidOperationException("No UV map");
            }
            if(radar)Radar(pos,direction,model is ToolModelSprayer,dragon.collider);
            var origin=pos;
            if(nozzle){
                if(!streamHits)return;
                ray=(impact-nozzle.position).normalized;
                origin=impact-ray*.35f;
                surfaceText+=". "+Region(impact,bones);
            }
            if(!Trace(origin,ray,out var tex,out var point)||nozzle&&Vector3.Distance(point,impact)>.27f)return;
            int state=State(tex);
            bool rubbing=sponge&&Now-touched<.2f&&touched>=otherContact&&Vector3.Distance(contact,point)<.35f;
            if(rubbing){rubTexture=state;textureAt=Now;}
            // One UV sample describes the aim point, never the entire stain or limb.
            string label=state==3?(Sample(tex).b-Sample(tex).r>20?"В прицеле пена и остатки грязи":"В прицеле пена"):state==2?"В прицеле грязь":
                state==1?"В точке прицела грязь и пена не обнаружены":"Состояние точки неизвестно";
            string part=Region(point,bones);
            surfaceText=(nozzle?surfaceText:part)+$". {label}. {Vector3.Distance(point,pos):F1} м."+(sponge?" "+spongeRange:"");
            if(part!=region){region=part;regionSince=Now;}
            if(detailMode<2&&!k.slashKey.isPressed&&announceRegion&&gotProgress&&region!=spokenRegion&&Now-regionSince>.32f&&
                !Interactable.GetCachedInteractable()&&!Busy()&&!DialogCommands.IsDialogueRunning){
                spokenRegion=region;
                Say(part,0,Cue.Hint);
            }
            if(tones){
                surface.pitch=state==3?1.8f:state==2?.68f:state==1?1.22f:1;
                surface.volume=rubbing||streamOnBody?.12f:sponge&&!spongeReachable?.022f:.055f;
                if(!surface.isPlaying)surface.Play();
            }
        }catch(Exception ex){SurfaceFault(ex.Message);}
    }
}
