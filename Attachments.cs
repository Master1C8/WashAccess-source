using System.Linq;
using UnityEngine;
using com.gatordragongames.washnwalk.tools;

public sealed partial class WashAccess
{
    static readonly System.Reflection.FieldInfo socketField=typeof(DragonAttachment).GetField("interactableToolEquip",hidden);
    InteractableToolEquip[] slots=new InteractableToolEquip[0];
    DragonBarker slotOwner;
    string itemKind="";
    int itemCount;
    static readonly System.Reflection.FieldInfo consumes=typeof(InteractableToolEquip).GetField("eatsPlacedTools",hidden);
    static bool Bin(InteractableToolEquip e)=>e.name.StartsWith("Discard")&&consumes?.GetValue(e) is true;
    public static void PlacedObject(InteractableToolEquip e,Tool tool){
        if(!self||!e||!tool)return;
        string name=NameOf(tool);
        if(name=="Станок"&&(string)placeFlag.GetValue(e)=="PlacedMount"&&self.shipment==null&&WalkNWashSceneState.GetFlag("PlacedMount")){
            self.landmark=null;self.toolName="Свободные руки";
            Say("Станок возвращён на склад");
        }
        if(name=="Перо феникса"&&WalkNWashSceneState.GetFlag("HasPhoenixFeather")){
            self.landmark=null;self.toolName="Свободные руки";
            Say("Перо феникса на месте у стойки с губкой");
        }
        if(name=="Спиннер"&&e.placedModelActive){
            self.landmark=null;self.toolName="Свободные руки";
            Say("Спиннер возвращён");
        }
        if((name=="Палка"||name=="Ботинок")&&Bin(e)){
            self.landmark=null;
            self.toolName="Свободные руки";
            bool feather=name=="Ботинок"&&FindObjectsByType<InteractableToolEquip>(FindObjectsSortMode.None)
                .Any(x=>x.name=="PhoenixFeatureSocket"&&x.placedModelActive);
            Say((name=="Палка"?"Палка в контейнере":"Ботинок в контейнере")+
                (self.itemCount==0?". Руки свободны. Все предметы убраны":self.ItemReport())+
                (feather?". У контейнера есть перо феникса":""));
        }
    }
    string ItemReport(){
        if(slots.Length==0)return "";
        if(itemKind=="Повязка")return $". Повязок наложено: {itemCount} из {slots.Length}";
        return (itemKind=="Палка"?". Палок осталось: ":". Осталось ботинок: ")+$"{itemCount} из {slots.Length}";
    }
    string ItemLabel(InteractableToolEquip eq){
        int i=System.Array.IndexOf(slots,eq);
        if(i<0)return null;
        if(itemKind=="Повязка")return (eq.placedModelActive?"Снять повязку":"Наложить повязку")+$" номер {i+1}. "+Wound(eq);
        var p=eq.transform.position;
        string side=p.x<0?"со стороны крана":"напротив крана";
        return (itemKind=="Ботинок"?"Снять ботинок":"Снять палку")+$" номер {i+1}, {side}. Высота {p.y:F1} м";
    }
    void UpdateItems(Tool tool){
        DragonBarker owner=WalkNWashSceneState.TryGetActiveDragon(out var d)&&
            WalkNWashSceneState.GetDragonState()==WalkNWashSceneState.DragonState.WaitingOnBeingWashed?d.barker:null;
        bool changed=slotOwner!=owner||(!owner&&slots.Length>0);
        if(changed){
            slotOwner=owner;
            slots=owner?FindObjectsByType<DragonAttachment>(FindObjectsSortMode.InstanceID)
                .Select(a=>socketField?.GetValue(a) as InteractableToolEquip).Where(x=>x).ToArray():new InteractableToolEquip[0];
            itemKind=slots.Length>0?NameOf((Tool)equipped.GetValue(slots[0])):"";
            supplies=null;heardTarget=null;
            openKit=itemKind=="Повязка"?FindObjectsByType<InteractableToolEquip>(FindObjectsSortMode.None)
                .FirstOrDefault(e=>e.name.StartsWith("Medkit_Open")):null;
            if(itemKind!="Палка"&&itemKind!="Ботинок"&&itemKind!="Повязка")slots=new InteractableToolEquip[0];
        }
        if(slots.Length==0)return;
        int count=0;
        foreach(var slot in slots)if(slot&&slot.placedModelActive)count++;
        if(!changed&&count!=itemCount){
            bool removed=count<itemCount;
            itemCount=count;
            string result=itemKind=="Повязка"?(removed?"Повязка снята":"Повязка наложена"):itemKind=="Палка"?"Палка снята":"Ботинок снят";
            landmark=null;toolName=NameOf(tool);
            if(itemKind=="Повязка"){
                Say(result+ItemReport()+(count==slots.Length?". Все повязки наложены":SupplyReport()));
            }else Say(result+ItemReport()+". Отнесите в контейнер");
        }
        itemCount=count;
    }
    void ChooseItem(Tool tool,Vector3 pos,Quaternion rot,bool reverse){
        if(slots.Length==0){Say("Нет предметов задания на драконе");return;}
        bool carrying=NameOf(tool)==itemKind;
        bool putting=itemKind=="Повязка";
        bool outside=putting?!carrying:carrying;
        if(putting&&itemCount==slots.Length&&!carrying){Say("Все повязки наложены");return;}
        if(!putting&&!carrying&&itemCount==0){Say("Все предметы убраны");return;}
        var candidates=outside?FindObjectsByType<InteractableToolEquip>(FindObjectsSortMode.InstanceID):slots;
        var usable=candidates.Where(x=>x&&x.isActiveAndEnabled&&(!outside||!slots.Contains(x))
            &&(bool)canUse.Invoke(x,new object[]{tool})).ToArray();
        var available=usable.Where(x=>NameOf((Tool)equipped.GetValue(x))==itemKind&&(!outside||putting||Bin(x))).ToArray();
        if(putting&&outside&&available.Length==0){
            available=usable.Where(x=>NameOf((Tool)equipped.GetValue(x))=="Аптечка"&&
                (x.placedModelActive||x.name.StartsWith("Medkit_Open"))).ToArray();
        }
        if(available.Length==0){
            Say(tool!=ToolManager.GetEmptyTool()&&!carrying?"Сначала освободите руки":"Нет доступных целей"+ItemReport());
            return;
        }
        int i=System.Array.FindIndex(available,x=>x.transform==landmark);
        var next=i<0?available.OrderBy(x=>(x.transform.position-pos).sqrMagnitude).First():
            available[(i+available.Length+(reverse?-1:1))%available.Length];
        landmark=next.transform;
        markName=Describe(next);
        Plan(pos);
        Say(markName+". "+Bearing(pos,rot));
    }
}
