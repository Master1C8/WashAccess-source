using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using com.gatordragongames.washnwalk.tools;

public sealed partial class WashAccess
{
    InteractableToolEquip openKit;
    Interactable heardTarget;
    InteractableToolEquip[] supplies;
    float targetSince;
    bool targetNamed;
    static string Wound(InteractableToolEquip site){
        // Socket names stay with the model when the dragon changes pose.
        return site.name switch {
            "Bandage_Socket (4)"=>"шея, со стороны крана",
            "Bandage_Socket (3)"=>"у задней лапы, со стороны крана",
            "Bandage_Socket (2)"=>"хвост",
            "Bandage_Socket (1)"=>"у передней лапы, напротив крана",
            "Bandage_Socket"=>"бок, напротив крана",
            _=>"участок для перевязки"
        };
    }
    string SupplyReport(){
        if(!openKit||!openKit.placedModelActive)return "";
        if(supplies==null||supplies.Any(e=>!e))
            supplies=FindObjectsByType<InteractableToolEquip>(FindObjectsSortMode.None)
                .Where(e=>!slots.Contains(e)&&NameOf((Tool)equipped.GetValue(e))=="Повязка").ToArray();
        if(supplies.Length==0){supplies=null;return "";}
        return ". В аптечке осталось повязок: "+supplies.Count(e=>e.placedModelActive);
    }
    string KitReport(string held){
        if(held=="Аптечка")return "Аптечка в руках. Нажмите точку с запятой, чтобы найти место для неё";
        return (held=="Повязка"?"Повязка в руках":held)+SupplyReport()+ItemReport();
    }
    void ScanTargets(Keyboard k,Tool tool,Vector3 pos,Quaternion rot,Interactable[] targets,bool crates){
        if(k.rKey.wasPressedThisFrame){heardTarget=null;nextPing=0;}
        var inv=Quaternion.Inverse(rot);
        Interactable best=null;
        float score=46;
        foreach(var e in targets){
            if(!e||!e.isActiveAndEnabled)continue;
            var diff=e.transform.position-pos;
            float cost=Vector3.Angle(rot*Vector3.forward,diff)-(e==heardTarget?1:0);
            if(cost>=score||!(bool)canUse.Invoke(e,new object[]{tool}))continue;
            score=cost;best=e;
        }
        if(best!=heardTarget){heardTarget=best;targetSince=Now;targetNamed=false;}
        if(!best){
            if(k.oKey.wasPressedThisFrame)Say(crates?"Впереди нет закрытых ящиков. Повернитесь или опустите взгляд":
                itemKind=="Повязка"?"Впереди нет участков для перевязки. Повернитесь":"Впереди нет предметов задания. Повернитесь");
            return;
        }
        var local=inv*(best.transform.position-pos);
        Beacon(local);
        bool ask=k.oKey.wasPressedThisFrame;
        if(ask||!targetNamed&&Now-targetSince>.22f&&!Busy()&&Interactable.GetCachedInteractable()!=best){
            var suffix=". "+(ask?AimHint(local):Direction(local));
            SayLive(()=>heardTarget==best&&mark==null&&CurrentTool(tool)&&Usable(best,tool)?Describe(best)+suffix:null);
            targetNamed=true;
        }
    }
}
