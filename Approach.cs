using UnityEngine;

// Short, level-ground detours shared by R and the sponge radar. The
// authored stair and doorway instructions remain the long-distance route.
public sealed partial class WashAccess
{
    sealed class Approach
    {
        internal Vector3 goal,origin,step;
        internal float until;
        internal bool found;
    }
    readonly LocalPath paths=new LocalPath();
    readonly Approach walkingPath=new Approach(),washPath=new Approach();
    const float GridSize=.6f;
    const string BlockedRoute="Проход не найден. Эф — препятствия. Эм — прямой маяк";
    bool LevelFloor(Vector3 eye,out float floor){
        floor=0;
        if(!walker)walker=FindFirstObjectByType<LocomotionController>();
        if(!walker||!walker.IsGrounded||walker.HasMount)return false;
        if(!playerCapsule)playerCapsule=walker.GetComponent<CapsuleCollider>();
        floor=walker.SurfacePosition.y;
        return eye.y-floor>.65f;
    }
    bool Passage(Vector3 a,Vector3 b,float floor){
        float radius=playerCapsule?Mathf.Clamp(playerCapsule.bounds.extents.x,.22f,.46f):.32f;
        var delta=b-a;delta.y=0;
        float length=delta.magnitude;
        if(length<.02f)return true;
        // The wash tray lip is about 24 cm. Allow supported steps up
        // to 35 cm, checking the height and slope independently below.
        var low=new Vector3(a.x,floor+radius+.36f,a.z);
        var high=new Vector3(a.x,Mathf.Max(low.y,a.y-radius+.04f),a.z);
        if(Physics.CapsuleCast(low,high,radius,delta/length,out _,length,385,QueryTriggerInteraction.Ignore))return false;
        // Do not route across a drop, a steep slope, or an elevated platform.
        int samples=Mathf.CeilToInt(length/.45f);
        for(int i=1;i<=samples;i++){
            var point=a+delta*((float)i/samples);
            point.y=floor+.43f;
            if(!Physics.Raycast(point,Vector3.down,out var support,.8f,129,QueryTriggerInteraction.Ignore)||
               support.point.y-floor>.35f||support.normal.y<walker.SlopeThresholdCosine)return false;
        }
        return true;
    }
    static bool VisibleApproach(Vector3 from,Vector3 target){
        var delta=target-from;
        return delta.magnitude<.5f||!Physics.Raycast(from,delta.normalized,delta.magnitude-.45f,385,QueryTriggerInteraction.Ignore);
    }
    bool FindStep(Approach cache,Vector3 pos,Vector3 target,float floor,Collider stain,out Vector3 step){
        if(Now<cache.until&&Mathf.Abs(cache.origin.y-pos.y)<.25f&&(cache.goal-target).sqrMagnitude<.36f&&(cache.origin-pos).sqrMagnitude<2.25f){
            step=cache.step;
            if(!cache.found&&(cache.origin-pos).sqrMagnitude<.12f)return false;
            if(cache.found&&(step-pos).sqrMagnitude>.13f&&Passage(pos,step,floor))return true;
        }
        cache.origin=pos;cache.goal=target;
        var flat=target-pos;flat.y=0;
        bool focusTarget=!stain&&route.Count==0&&landmark&&
            landmark.TryGetComponent<Interactable>(out var item)&&!item.interactsWithHand;
        // Clip the approach to the usable interaction radius BEFORE
        // choosing a local horizon. A rack can be beyond that horizon
        // while its usable aisle is already within the grid.
        float setback=focusTarget?Reach.StopShort(target.y-pos.y):0;
        float approach=Mathf.Max(0,flat.magnitude-setback);
        bool remote=approach>6.6f;
        var desired=flat.normalized*Mathf.Min(6,approach);
        Vector3 Point(int x,int z)=>pos+new Vector3(x*GridSize,0,z*GridSize);
        bool Edge(int a,int b,int x,int z)=>Passage(Point(a,b),Point(x,z),floor);
        bool Goal(int x,int z){
            var eye=Point(x,z);
            if(remote)return LocalPath.Horizon(desired.x,desired.z,x*GridSize,z*GridSize);
            if(stain)return (target-eye).sqrMagnitude<4.35f&&ProbeStain(eye,target,stain,true)==Access.Ready;
            if(focusTarget)return Reach.InFocusRange((target-eye).magnitude+.2f,false);
            var diff=target-eye;diff.y=0;
            return diff.sqrMagnitude<1.5f&&VisibleApproach(eye,target);
        }
        cache.found=paths.Find(desired.x/GridSize,desired.z/GridSize,Edge,Goal,out int dx,out int dz);
        cache.until=Now+(cache.found?.85f:.6f);
        step=cache.step=Point(dx,dz);
#if TEST_BUILD
        if(walk&&probe)Debug.Log($"[path] wash={!!stain} found={cache.found} from={pos} via={step} target={target}");
#endif
        return cache.found;
    }
    Vector3 Detour(Vector3 pos,Vector3 target,string label){
        turn=label;
        if(!guided||label.Contains("лестниц")||!LevelFloor(pos,out float floor))return target;
        var flat=target-pos;flat.y=0;
        bool focusTarget=label==""&&landmark&&landmark.TryGetComponent<Interactable>(out var item)&&!item.interactsWithHand;
        float stop=focusTarget?Reach.StopShort(target.y-pos.y):label==""?1.15f:.65f;
        if(Passage(pos,pos+flat.normalized*Mathf.Max(0,flat.magnitude-stop),floor)&&
           (focusTarget||label!=""||VisibleApproach(pos,target)))return target;
        if(FindStep(walkingPath,pos,target,floor,null,out var step)){
            turn="Обход препятствия";
            return step;
        }
        turn=BlockedRoute;
        return pos;
    }
    Vector3? approachPoint;
    string radarAdvice="",lastAdvice="";
    float lastAdviceAt;
    void GuideStain(Vector3 pos,Collider body,bool sponge){
        approachPoint=null;
        string advice="";
        if(sponge&&radarAccess!=Access.Ready){
            var target=radarPoint.Value;
            bool high=target.y-pos.y>=2.07f;
            if(high)advice=walker&&walker.Posture<.9f?"Высоко. Встаньте":"Высоко. Нужна опора или подъём";
            else if(guided&&LevelFloor(pos,out float floor)&&FindStep(washPath,pos,target,floor,body,out var step)){
                approachPoint=step;
                radarAim=Quaternion.Inverse(LookController.GetLookRotation())*(step-pos);
                advice=radarClear?"Подойдите по маяку":"Обойдите по маяку";
            }else if(target.y>pos.y+1.2f&&walker&&walker.Posture<.9f)advice="Высоко. Встаньте";
            else if(target.y<pos.y-1.25f&&walker&&walker.Posture>.9f)advice="Низко. Попробуйте присесть";
            else advice=radarClear?"Слишком далеко. Подойдите ближе":"Пятно закрыто. Смените сторону";
        }else if(!radarClear)advice="Участок закрыт. Смените сторону";
#if TEST_BUILD
        if(walk&&radarAdvice!=advice)Debug.Log($"[reach] {radarAccess} {radarPoint.Value} {advice}");
#endif
        radarAdvice=advice;
        if(advice!=lastAdvice&&Now-lastAdviceAt>.9f&&!Busy()){
            string cue=advice!=""?advice:sponge&&lastAdvice!=""?"В пределах досягаемости":"";
            if(cue!="")Say(cue,0,Cue.Hint);
            lastAdvice=advice;lastAdviceAt=Now;
        }
        Beacon(radarAim);
    }
    string RadarReport(){
        if(!radarPoint.HasValue||Now-radarAt>=.4f)return "Нет сигнала радара";
        var part=Region(radarPoint.Value,bones);
        return part+". "+(radarAdvice==""?(nozzle?"Проверьте струю по Кью":"В пределах досягаемости"):radarAdvice)+". "+AimHint(radarAim);
    }
}
