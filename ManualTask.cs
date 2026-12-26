using UnityEngine;
using UnityEngine.InputSystem;
using FluidRenderingForGames;
using SceneState=WalkNWashSceneState;

public sealed partial class WashAccess
{
    static readonly System.Reflection.FieldInfo taskTrigger=typeof(WalkNWashDragonBoner).GetField("trigger",hidden);
    static readonly System.Reflection.FieldInfo taskPhysics=typeof(WalkNWashDragonBoner).GetField("physicsApprox",hidden);
    static readonly System.Reflection.FieldInfo taskLevel=typeof(WalkNWashDragonBoner).GetField("bonerTarget",hidden);
    static readonly System.Reflection.FieldInfo taskAmount=typeof(WalkNWashDragonBoner).GetField("stimulation",hidden);
    WalkNWashDragonBoner taskModel;
    HitboxTrigger taskRoot;
    WalkNWashPenetratorPhysicsApprox taskParts;
    Collider taskArea;
    AudioSource taskTone;
    bool manualSelected,manualContact,manualDone,manualPending;
    float manualHit=-10,nextTaskTone;
    const string manualName="Мастурбация";

    void DetachTask(){
        if(taskRoot)taskRoot.hitboxHit-=TaskHit;
        if(taskParts)taskParts.hitboxHit-=TaskHit;
        taskModel=null;taskRoot=null;taskParts=null;taskArea=null;
        manualSelected=manualContact=manualDone=manualPending=false;
        manualHit=-10;
    }
    void TaskHit(HitboxTrigger box,FluidParticleSystemSettings fluid,HitboxTrigger.HitType type){
        if(type!=HitboxTrigger.HitType.Spray)manualHit=Now;
    }
    bool TaskAvailable()=>taskModel&&taskModel.isActiveAndEnabled&&taskRoot&&taskRoot.isActiveAndEnabled
        &&taskArea&&taskArea.enabled&&taskParts&&taskParts.isActiveAndEnabled&&poseOwner
        &&poseOwner.GetDragonDescriptor().GetBonerOverride()==WalkNWashDragonDescriptor.BonerOverride.None;
    float TaskCharge()=>taskLevel?.GetValue(taskModel) is float value?Mathf.Clamp01(value/.9f):0;
    // GetCumProgress latches at 1 after the station sequence, including on a new task.
    float ManualProgress()=>taskModel.GetCummed()&&!manualDone&&taskAmount?.GetValue(taskModel) is float value
        ?Mathf.Clamp01(value/4f):taskModel.GetCumProgress();
    string TaskReport(){
        if(!TaskAvailable())return "";
        if(manualDone)return ". Мастурбация завершена";
        float charge=TaskCharge();
        return charge<1?$". Мастурбация. Подготовка {Mathf.FloorToInt(100*charge)} процентов":
            $". Мастурбация. Прогресс {Mathf.FloorToInt(100*ManualProgress())} процентов";
    }
    void UpdateTask(WalkNWashDragonBoner model){
        if(taskModel!=model){
            DetachTask();
            taskModel=model;
            if(!model)return;
            taskRoot=taskTrigger?.GetValue(model) as HitboxTrigger;
            taskParts=taskPhysics?.GetValue(model) as WalkNWashPenetratorPhysicsApprox;
            if(taskRoot&&taskParts){
                taskArea=taskRoot.GetComponent<Collider>();
                taskRoot.hitboxHit+=TaskHit;
                taskParts.hitboxHit+=TaskHit;
            }
            manualDone=SceneState.GetFlag("DragonFinishedFromHandJob");
            if(probe)Debug.Log($"[manual] level={SceneState.CurrentLevel} available={TaskAvailable()} target={taskArea?.bounds.center}");
        }
        if(!TaskAvailable()){
            manualSelected=manualContact=false;manualHit=-10;return;
        }
        if(!manualDone&&SceneState.GetFlag("DragonFinishedFromHandJob")){
            manualDone=true;manualPending=manualSelected||manualContact;
        }
        if(DialogCommands.IsDialogueRunning)return;
        if(manualPending&&!Busy()&&!Keyboard.current.pKey.wasPressedThisFrame){manualPending=false;Say("Мастурбация завершена");}
        if(manualDone){manualContact=false;return;}
        bool contact=Now-manualHit<.26f;
        if(contact!=manualContact){
            manualContact=contact;
            if(manualSelected||SceneState.GetHighestPriorityEvaluation()==LevelEvaluator.Evaluation.NEED_HAND_JOB)
                Say(contact?"Контакт установлен":"Контакт потерян");
        }
        if(!contact||!manualSelected||Now<nextTaskTone)return;
        if(!taskTone){
            taskTone=gameObject.AddComponent<AudioSource>();
            taskTone.clip=ping.clip;taskTone.volume=.16f;taskTone.spatialBlend=0;
        }
        float charge=TaskCharge();
        float progress=ManualProgress();
        taskTone.pitch=charge<1?.5f+.4f*charge:1.1f+.8f*progress;
        taskTone.Play();
        nextTaskTone=Now+(charge<1?.6f:.35f);
        if(probe)Debug.Log($"[manual] charge={charge:F2} progress={progress:F2}");
    }
    bool TaskRay(Vector3 pos,Vector3 forward,out RaycastHit hit){
        return Physics.Raycast(pos+forward*.1f,forward,out hit,2,385)
            &&(hit.collider.transform.IsChildOf(taskParts.transform)||
               (hit.point-taskArea.ClosestPoint(hit.point)).sqrMagnitude<.008f);
    }
    Vector3 taskPoint;
    float scanTaskAt;
    bool taskClear;
    void GuideTask(Keyboard k,Vector3 pos,Quaternion rot,bool select,bool guide){
        var center=taskArea.bounds.center;
        if(select||Now>=scanTaskAt){
            scanTaskAt=Now+.12f;
            taskPoint=center;
            taskClear=false;
            if((center-pos).sqrMagnitude<8){
                var basis=Quaternion.LookRotation(center-pos);
                float best=float.MaxValue;
                for(int y=-3;y<=3;y++)for(int x=-3;x<=3;x++){
                    var ray=(center+basis*new Vector3(x*.13f,y*.13f,0)-pos).normalized;
                    if(!TaskRay(pos,ray,out var hit))continue;
                    float distance=(hit.point-center).sqrMagnitude;
                    if(distance>=best)continue;
                    best=distance;taskPoint=hit.point;taskClear=true;
                }
            }
        }
        Vector3 local=Quaternion.Inverse(rot)*(taskPoint-pos);
        bool aimed=TaskRay(pos,rot*Vector3.forward,out _)&&!(Interactable.GetCachedInteractable() is InteractableWetSponge);
        if(guide&&!manualContact&&!manualDone)Beacon(local);
        if(select||k.slashKey.wasPressedThisFrame||k.oKey.wasPressedThisFrame||k.qKey.wasPressedThisFrame)
            Say(manualDone?"Мастурбация завершена":manualName+". "+(manualContact?"Контакт установлен":
                aimed?"В прицеле. Удерживайте Е":(!taskClear&&local.magnitude<2?"Смените положение. ":"")+AimHint(local)));
        else if(aimed&&!ready&&!manualContact&&!manualDone)Say("В прицеле. Удерживайте Е");
        ready=aimed;
    }
}
