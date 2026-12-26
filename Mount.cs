using System.Linq;
using UnityEngine;
using com.gatordragongames.washnwalk.tools;
using SceneState=WalkNWashSceneState;

public sealed partial class WashAccess
{
    static readonly System.Reflection.FieldInfo placeFlag=typeof(InteractableToolEquip).GetField("placeFlag",hidden);
    static bool Delivery()=>SceneState.GetFlag("DeliveredMountFrame")&&!SceneState.GetFlag("HasMountFrame");
    static bool UsingStation()=>SceneState.GetFlag("DragonOnaholeSexInProgress");
    static bool StationDone()=>SceneState.GetFlag("DragonOnaholeSexCompleted");
    // Yarn persists the flag between visits. Only act on this visitor's answer.
    static bool refusedThisVisit;
    static void StationFlagChanged(string id,bool value){
        if(id=="DragonDenyMount"||id=="$DragonDenyMount")
            refusedThisVisit=value&&SceneState.GetDragonState()==SceneState.DragonState.WaitingOnBeingWashed;
    }
    static bool StationDenied()=>refusedThisVisit&&SceneState.GetFlag("DragonDenyMount");
    static bool StationVisit()=>SceneState.GetDragonState()==SceneState.DragonState.WaitingOnBeingWashed&&
        SceneState.GetActiveDragonStartMountDialogue()=="Conrad_placed_mount_3";
    static bool PicnicVisit()=>SceneState.GetDragonState()==SceneState.DragonState.WaitingOnBeingWashed&&
        SceneState.GetActiveDragonStartMountDialogue()=="Ryan_4_Mount_Start";
    static bool IsFood(string name)=>name=="Яйцо"||name=="Мясо"||name=="Виноград"||name=="Арбуз";
    InteractableToolEquip[] picnicFood;
    bool basketReady;
    string BasketContents(){
        if(picnicFood==null)return "Корзинка ещё не установлена";
        var food=picnicFood.Where(x=>x&&x.isActiveAndEnabled&&x.placedModelActive)
            .Select(x=>NameOf((Tool)equipped.GetValue(x))).ToArray();
        return food.Length==0?"Корзинка пуста":"В корзинке: "+string.Join(", ",food);
    }
    void UpdateBasket(){
        if(!PicnicVisit()||!SceneState.GetFlag("PicnicPlaced")){
            basketReady=false;picnicFood=null;return;
        }
        if(basketReady)return;
        picnicFood=FindObjectsByType<InteractableToolEquip>(FindObjectsSortMode.InstanceID)
            .Where(e=>IsFood(NameOf((Tool)equipped.GetValue(e)))&&!e.GetComponentInParent<WalkNWashDragonDescriptor>()).ToArray();
        if(picnicFood.Length==0){picnicFood=null;return;}
        basketReady=true;
        landmark=null;toolName=NameOf(ToolManager.GetCurrentTool());
        stage=StationHint();
        Say("Корзинка установлена. "+BasketContents());
    }
    static string StationLocation(){
        if(NameOf(ToolManager.GetCurrentTool())=="Станок")return "Станок в руках";
        if(SceneState.GetFlag("PlacedMountForUse"))return "Станок у дракона";
        if(SceneState.GetFlag("PlacedMount"))return "Станок на складе";
        return "Станок не установлен";
    }
    static string StationHint(){
        if(PicnicVisit()&&!SceneState.GetFlag("PicnicPlaced"))
            return NameOf(ToolManager.GetCurrentTool())=="Корзинка для пикника"?"Поставьте корзинку. Точка с запятой — выбрать место":"Заберите корзинку у Райана. Точка с запятой — выбрать цель";
        if(PicnicVisit()&&!UsingStation()){
            var food=NameOf(ToolManager.GetCurrentTool());
            if(IsFood(food))return food+". Дайте Райану. Точка с запятой — выбрать цель";
            if(food=="Свободные руки")return "Пикник. "+self.BasketContents();
        }
        if(!SceneState.GetFlag("HasMountFrame"))return "";
        if(StationDenied()&&!UsingStation()&&SceneState.GetFlag("PlacedMountForUse"))return "Дракон отказался. Снимите станок";
        if(!StationVisit())return "";
        if(!StationDone()){
            if(UsingStation())return StationStatus();
            if(SceneState.GetFlag("PlacedMountForUse"))return "Станок установлен. Дождитесь ответа";
            if(NameOf(ToolManager.GetCurrentTool())=="Станок")return "Установите станок у дракона. Точка с запятой — выбрать место";
            return "Принесите станок со склада. Точка с запятой — выбрать цель";
        }
        if(DragonPerformanceTriggerDragonMount.GetDoingPerformance())return "Дождитесь разговора с Конрадом";
        if(!SceneState.GetFlag("DragonFinishedFromHandJob"))return "Следующее задание — мастурбация. Выберите зону запятой";
        return "Дождитесь ответа Конрада";
    }
    static string MountLabel(InteractableToolEquip eq,string name){
        string flag=placeFlag?.GetValue(eq) as string;
        if(name=="Вставка станка")return eq.placedModelActive?"Взять вставку станка":flag=="BuiltMount"?"Соединить вставку с рамой":"Вернуть вставку в ящик";
        if(name=="Станок"){
            if(flag=="PlacedMountForUse"){
                if(eq.placedModelActive)return "Снять станок";
                return StationDenied()?"Дракон отказался. Верните станок на склад":"Установить станок у дракона";
            }
            if(flag=="PlacedMount")return eq.placedModelActive?"Взять станок со склада":"Отнести станок на склад";
            return eq.placedModelActive?"Взять собранный станок":"Вернуть станок";
        }
        return null;
    }
    string stationSpeech="";
    static string StationStatus(){
        if(!SceneState.GetFlag("HasMountFrame"))return "";
        if(StationDone())return "Использование станка завершено";
        if(UsingStation())return DragonBarkSexAct.doingSexAct?"Дракон использует станок":"Станок установлен. Дождитесь ответа";
        if(StationDenied()&&SceneState.GetFlag("PlacedMountForUse"))return "Дракон отказался. Снимите станок";
        return "";
    }
    void StationFeedback(){
        string status=StationStatus();
        if(status==stationSpeech)return;
        if(status!=""&&(DialogCommands.IsDialogueRunning||Busy()))return;
        stationSpeech=status;
        if(status!="")Say(status);
    }
    void ChooseStation(Tool tool,Vector3 pos,Quaternion rot,bool reverse){
        var items=FindObjectsByType<Interactable>(FindObjectsSortMode.InstanceID)
            .Where(x=>x.isActiveAndEnabled&&(x is InteractableToolEquip||x is InteractableCrate)
                &&(bool)canUse.Invoke(x,new object[]{tool})).ToList();
        bool delivery=Delivery();
        bool picnic=PicnicVisit();
        string held=NameOf(tool);
        var crates=items.OfType<InteractableCrate>().Where(x=>x.name.StartsWith("ShipmentCrateMountFrame")).ToList();
        var goals=items.Where(x=>{
            if(x is InteractableCrate crate)return delivery&&crates.Contains(crate);
            var eq=(InteractableToolEquip)x;
            string name=NameOf((Tool)equipped.GetValue(eq));
            if(delivery&&shipment!=null&&OpenCount<2){
                if(held=="Вставка станка")return name=="Вставка станка"&&(string)placeFlag.GetValue(eq)!="BuiltMount";
                return name=="Лом"&&eq.placedModelActive;
            }
            if(picnic&&name=="Корзинка для пикника")return !SceneState.GetFlag("PicnicPlaced")&&(eq.placedModelActive||eq.name=="Picnic_Socket");
            if(picnic&&IsFood(name))return eq.placedModelActive||eq.GetComponentInParent<WalkNWashDragonDescriptor>();
            if(picnic)return false;
            if(name=="Лом")return delivery&&(!eq.placedModelActive?crates.Count==0:
                !items.Any(y=>y is InteractableToolEquip other&&other.placedModelActive&&
                    (NameOf((Tool)equipped.GetValue(other))=="Станок"||NameOf((Tool)equipped.GetValue(other))=="Вставка станка")));
            if(name=="Вставка станка")return delivery&&(eq.placedModelActive||(string)placeFlag.GetValue(eq)=="BuiltMount");
            if(name!="Станок")return false;
            string flag=placeFlag.GetValue(eq) as string;
            bool use=flag=="PlacedMountForUse",storage=flag=="PlacedMount";
            if(delivery)return eq.placedModelActive||storage;
            if(eq.placedModelActive)return use||(!StationDone()&&!StationDenied()&&storage);
            return use?(!StationDone()&&!StationDenied()):storage;
        }).OrderBy(x=>picnic&&x is InteractableToolEquip picnicItem&&NameOf((Tool)equipped.GetValue(picnicItem))!="Станок"?0:
            x is InteractableToolEquip eq&&(string)placeFlag.GetValue(eq)=="PlacedMountForUse"?1:2)
          .ThenBy(x=>(x.transform.position-pos).sqrMagnitude).ToList();
        if(goals.Count==0){
            var status=StationStatus();
            Say(status!=""?status:held!="Свободные руки"?"Сначала освободите руки":"Сейчас нет доступных действий со станком");
            return;
        }
        int i=goals.FindIndex(x=>x.transform==landmark);
        var next=goals[i<0?0:(i+goals.Count+(reverse?-1:1))%goals.Count];
        landmark=next.transform;markName=Describe(next);
        Plan(pos);
        Say(markName+". "+Bearing(pos,rot));
    }
}
