using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using com.gatordragongames.washnwalk.tools;
using Zone=DragonBarkFeaturePlapResponse;

public sealed partial class WashAccess
{
    static readonly Dictionary<string,(string label,string start,string end)> poses=new Dictionary<string,(string,string,string)>{
        {"footraise/LeftFront",("Левая передняя лапа","Поднимает левую переднюю лапу","Опускает левую переднюю лапу")},
        {"footraise/RightFront",("Правая передняя лапа","Поднимает правую переднюю лапу","Опускает правую переднюю лапу")},
        {"footraise/LeftBack",("Левая задняя лапа","Поднимает левую заднюю лапу","Опускает левую заднюю лапу")},
        {"footraise/RightBack",("Правая задняя лапа","Поднимает правую заднюю лапу","Опускает правую заднюю лапу")},
        {"Kneel",("Шея. Наклониться","Наклоняет шею","Выпрямляет шею")},
        {"TailRaise",("Основание хвоста. Поднять хвост","Поднимает хвост","Опускает хвост")},
        {"SitDown",("Круп. Сесть","Садится","Встаёт")},
        {"rollover",("Спина. Перевернуться","Переворачивается","")}
    };
    static readonly System.Reflection.FieldInfo barkField=typeof(Zone).GetField("dragonBark",hidden);
    static readonly System.Reflection.FieldInfo animationField=typeof(DragonBarkAnimationToggleBool).GetField("boolName",hidden);
    static string PoseId(DragonBark bark)=>bark is DragonBarkAnimationToggleBool?animationField?.GetValue(bark) as string??"":"";
    static string PoseId(Zone zone)=>PoseId(barkField?.GetValue(zone) as DragonBark);
    DragonBarker poseOwner;
    readonly List<Zone> zones=new List<Zone>();
    Zone chosen,headRub;
    DragonBark hearts;
    bool touchingHead,heartSeen,heartPending;
    int rubFrame=-100;
    float lastRub;
    bool OnHead(Vector3 p){
        return headRub&&headRub.isActiveAndEnabled&&headRub.getClosestAnchor(p,out int i)
            &&i<headRub.Clusters.Count&&Vector3.Distance(headRub.Anchors[i].transform.position,p)<=headRub.Clusters[i].radius;
    }
    void HandRub(Collider col,Vector3 p,Vector3 normal){
        if(!poseOwner||!col||!col.transform.IsChildOf(poseOwner.GetDragonDescriptor().transform)||!OnHead(p))return;
        rubFrame=Time.frameCount;
        petPoint=p;
        lastRub=Now;
    }
    void ResetPet(){
        touchingHead=heartSeen=heartPending=false;
        rubFrame=-100;
    }
    void PetFeedback(){
        if(DialogCommands.IsDialogueRunning){ResetPet();return;}
        // The hand can report its contact after our LateUpdate in the previous frame.
        if(!touchingHead&&Time.frameCount-rubFrame<=1){
            touchingHead=true;
            Say("Контакт с головой");
        }
        if(heartPending&&!Busy()){
            heartPending=false;
            Say("Дракону нравится поглаживание");
        }
        if(touchingHead&&Time.frameCount-rubFrame>2&&Now-lastRub>.25f){
            if(!heartPending&&!Busy())Say("Контакт с головой потерян");
            else return;
            ResetPet();
        }
    }
    bool ready;
    Vector3 poseAim;
    bool HitsZone(Vector3 pos,Vector3 forward,bool pet){
        return Physics.Raycast(pos+.1f*forward,forward,out var hit,2,385)
            &&hit.collider.transform.IsChildOf(poseOwner.GetDragonDescriptor().transform)
            &&(pet?OnHead(hit.point):ClosestZone(hit.point,out _)==chosen);
    }
    static readonly float[] aimOffsets={.15f,.3f,.45f,.6f,-.15f,-.3f};
    Vector3 ReachableAim(Vector3 pos,Vector3 target,bool pet){
        var delta=target-pos;
        if(delta.sqrMagnitude>9||HitsZone(pos,delta.normalized,pet))return target;
        foreach(float y in aimOffsets){
            var adjusted=delta+Vector3.up*y;
            if(HitsZone(pos,adjusted.normalized,pet))return pos+adjusted;
        }
        return target;
    }
    float poseQuiet;
    static readonly Dictionary<string,string> reactions=new Dictionary<string,string>{
        {"Sputter","Вода попала в морду. Дракон фыркает"},
        {"ShakeWater","Дракон отряхивается"},
        {"BallsCold","Дракон реагирует на холодную воду"},
        {"faceTouch.L","Прикосновение к левой щеке"},
        {"faceTouch.R","Прикосновение к правой щеке"}
    };
    string lastReaction="",pendingReaction="";
    DragonBarker reactionOwner;
    string recentEvent="";
    float flinchAt;
    void SceneCue(string message){
        recentEvent=message;pendingReaction="";
        if(!Busy())Say(message);
    }
    void RepeatEvent(){
        if(reactionOwner&&WalkNWashSceneState.TryGetActiveDragon(out var d)&&d.barker==reactionOwner&&recentEvent!="")Say(recentEvent);
        else Say("Нет недавних реакций");
    }
    float reactionAt;
    void Reaction(string message){
        if(message==lastReaction&&Now<reactionAt)return;
        lastReaction=message;reactionAt=Now+2;
        recentEvent=message;
        pendingReaction=message;
        if(probe)Debug.Log("[reaction] "+message);
    }
    void ReactionFeedback(){
        if(pendingReaction==""||Now<flinchAt)return;
        if(!reactionOwner||!WalkNWashSceneState.TryGetActiveDragon(out var d)||reactionOwner!=d.barker||Now>reactionAt+3){
            pendingReaction="";return;
        }
        if(DialogCommands.IsDialogueRunning||Busy())return;
        if(detailMode<2)Say(pendingReaction);
        pendingReaction="";
    }
    void PoseChanged(DragonBarker owner,DragonBark from,DragonBark to){
        if(!owner||!WalkNWashSceneState.TryGetActiveDragon(out var active)||owner!=active.barker)return;
        if(reactionOwner!=owner){reactionOwner=owner;pendingReaction=lastReaction=recentEvent="";}
        if(to is DragonBarkOviposition){
            string food=NameOf(ToolManager.GetCurrentTool());
            if(!IsFood(food))food=toolName;
            SceneCue(IsFood(food)?"Дракон глотает "+food.ToLowerInvariant():"Дракон глотает еду");return;
        }
        if(to is DragonBarkSexActWithCutscene){SceneCue("Началась интимная сцена");return;}
        if(from is DragonBarkSexActWithCutscene){Reaction("Сцена завершена");return;}
        // Idle shares the default priority with flinches. Match pose names on both sides.
        if(!poseOwner||owner!=poseOwner)return;
        if(hearts!=null&&to==hearts&&!heartSeen&&Time.frameCount-rubFrame<=1){
            heartSeen=heartPending=true;
            purrUntil=Now+1.8f;
            if(probe)Debug.Log("[pet] HeadRubHearts started");
            return;
        }
        string id=PoseId(to);
        if(id=="Sputter"&&lastReaction==reactions["ShakeWater"]&&Now<reactionAt)return;
        if(id.StartsWith("Flinch/")){
            if(Now>poseQuiet&&pendingReaction==""){
                Reaction(id.StartsWith("Flinch/leg/")?"Лапа вздрагивает":"Дракон вздрагивает");
                flinchAt=Now+.18f;
            }
            return;
        }
        if(reactions.TryGetValue(id,out var reaction)){flinchAt=0;Reaction(reaction);return;}
        string message=poses.TryGetValue(id,out var begin)?begin.start:
            poses.TryGetValue(PoseId(from),out var finish)?finish.end:"";
        if(message==""||DialogCommands.IsDialogueRunning)return;
        recentEvent=message;pendingReaction="";
        if(probe)Debug.Log($"[pose] {PoseId(from)} -> {id} {message}");
        poseQuiet=Now+1;
        if(detailMode<2)Say(message);
    }
    Zone ClosestZone(Vector3 point,out Vector3 target,Zone only=null){
        float best=float.MaxValue;
        target=point;
        Zone result=null;
        foreach(var zone in zones){
            if(!zone||!zone.isActiveAndEnabled||(only&&only!=zone))continue;
            if(!only&&zone==headRub)continue;
            foreach(var a in zone.Anchors){
                if(a==null)continue;
                float d=(a.transform.position-point).sqrMagnitude;
                if(d>best)continue;
                best=d;result=zone;target=a.transform.position;
            }
        }
        return result;
    }
    bool PoseGuide(Keyboard k,Vector3 pos,Quaternion rot){
        bool cycle=k.commaKey.wasPressedThisFrame,guide=k.slashKey.isPressed;
        if(!guide)ready=false;
        if(!WalkNWashSceneState.TryGetActiveDragon(out var dragon)||!dragon.barker||
           WalkNWashSceneState.GetDragonState()!=WalkNWashSceneState.DragonState.WaitingOnBeingWashed){
            poseOwner=null;chosen=headRub=null;hearts=null;ResetPet();
            DetachTask();
            if(cycle||k.slashKey.wasPressedThisFrame)Say("Зоны доступны во время мойки");
            return cycle||guide;
        }
        if(poseOwner!=dragon.barker){
            poseOwner=dragon.barker;chosen=headRub=null;hearts=null;ResetPet();zones.Clear();
            foreach(var z in poseOwner.GetDragonDescriptor().GetComponentsInChildren<Zone>()){
                if(z.name=="HeadRubHearts"&&barkField?.GetValue(z) is DragonBarkAnimationPlayVFX effect){
                    headRub=z;hearts=effect;
                    continue;
                }
                var priority=z.GetDragonBarkPriority();
                if(z.GetTriggersOnPlap()&&priority>=DragonBark.BarkPriority.Low&&priority<=DragonBark.BarkPriority.High)
                    zones.Add(z);
            }
            if(headRub){
                int neck=zones.FindIndex(z=>PoseId(z)=="Kneel");
                zones.Insert(neck<0?zones.Count:neck+1,headRub);
            }
        }
        PetFeedback();
        UpdateTask(dragon.boner);
        if(k.pKey.wasPressedThisFrame){
            Say(TalkStatus()+TaskHint()+ItemReport()+TaskReport()+WashReport());
            return true;
        }
        if(!cycle&&!guide)return false;
        bool select=cycle||(!manualSelected&&(!chosen||!chosen.isActiveAndEnabled));
        if(select){
            ready=false;
            int count=zones.Count+(TaskAvailable()?1:0);
            int i=manualSelected?zones.Count:zones.IndexOf(chosen);
            bool back=k.shiftKey.isPressed;
            if(i<0&&back)i=0;
            chosen=null;manualSelected=false;
            for(int n=0;n<count;n++){
                i=(i+(back?-1:1)+count)%count;
                if(i==zones.Count){manualSelected=true;break;}
                var z=zones[i];
                if(z&&(z==headRub||poses.ContainsKey(PoseId(z)))&&ClosestZone(pos,out _,z)){chosen=z;break;}
            }
        }
        if(manualSelected){GuideTask(k,pos,rot,select,guide);return true;}
        if(!chosen||!ClosestZone(pos,out var point,chosen)){
            if(cycle||k.slashKey.wasPressedThisFrame)Say("Нет доступных зон");
            return true;
        }
        bool pet=chosen==headRub;
        poseAim=ReachableAim(pos,point,pet);
        var local=Quaternion.Inverse(rot)*(poseAim-pos);
        var forward=rot*Vector3.forward;
        bool aimed=HitsZone(pos,forward,pet)&&!(Interactable.GetCachedInteractable() is InteractableWetSponge);
        if(guide)Beacon(local);
        string prompt=pet?"Голова в пределах досягаемости. Удерживайте Е":"В прицеле. Коротко Е";
        if(select||k.slashKey.wasPressedThisFrame||k.oKey.wasPressedThisFrame||k.qKey.wasPressedThisFrame)
            Say((pet?"Голова. Погладить":poses[PoseId(chosen)].label)+". "+(pet&&touchingHead?"Контакт с головой":aimed?prompt:AimHint(local))+
                (!aimed&&PoseId(chosen)=="SitDown"?(aboard?" Присядьте и направьте руку вниз":" Попробуйте подняться на спину"):""));
        else if(aimed&&!ready&&Now>poseQuiet&&!touchingHead)Say(prompt);
        ready=aimed;
        return true;
    }
}
