using System.Linq;
using UnityEngine;
using com.gatordragongames.washnwalk.tools;

public sealed partial class WashAccess
{
    static readonly System.Reflection.FieldInfo gazeTarget=typeof(LookIK).GetField("target",hidden);
    LookIK gaze;
    bool watching;
    float gazeAt;
    bool ExtraHelp(){
        var current=ToolManager.GetCurrentTool();
        if(!current)return false;
        var held=NameOf(current);
        if(held=="Спиннер")Say("Спиннер. Подойдите к голове дракона. Он может перевести взгляд на игрушку. Ти — проверить реакцию. Точка с запятой — выбрать место возврата.");
        else if(held=="Перо феникса")Say("Перо феникса. Точка с запятой — выбрать место у стойки с губкой. Удерживайте Ар для маяка. Латинская Е — положить.");
        else if(held is "Палка" or "Ботинок")Say(held+" в руках. Удерживайте Ар для поиска контейнера. Кью — проверить цель. Латинская Е — выбросить.");
        else if(held=="Свободные руки"&&itemKind is "Палка" or "Ботинок"&&itemCount>0)
            Say("Удерживайте Ар и поворачивайтесь, чтобы найти предмет на драконе. Точка с запятой — выбрать цель. Латинская Е — снять. Отнесите предмет в контейнер.");
        else if(held=="Свободные руки"&&landmark&&landmark.GetComponent<InteractableWaterSource>())
            Say("Кран. Поставьте ведро под кран. Свободными руками наведитесь на кран и удерживайте латинскую Е. Шифт и Ти — проверить ведро.");
        else if(landmark&&landmark.GetComponent<InteractableDragonWindow>())
            Say("Окно. Удерживайте Ар для маяка. Нажмите латинскую Е для разговора. После разговора найдите кнопку ворот через Эн.");
        else if(landmark&&landmark.GetComponent<InteractableDismissButton>())
            Say(Describe(landmark.GetComponent<InteractableDismissButton>())+". Когда кнопка активна, наведитесь и удерживайте латинскую Е.");
        else if(PicnicVisit()&&(held=="Корзинка для пикника"||held=="Свободные руки"||IsFood(held)))
            Say("Пикник. Точка с запятой — выбрать корзинку, место или еду. Ар — маяк. Кью — проверить действие. Латинская Е — выполнить. Ти — содержимое корзинки. Шифт и Ви — повтор реакции.");
        else if(held=="Станок"||held=="Свободные руки"&&WalkNWashSceneState.GetFlag("HasMountFrame")&&StationVisit())
            Say(StationLocation()+". Точка с запятой — выбрать следующую цель. Ар — маяк. Латинская Е — взять или поставить. После установки дождитесь ответа. При отказе верните станок на склад.");
        else return false;
        return true;
    }
    void WatchSpinner(string held){
        if(held!="Спиннер"){watching=false;return;}
        if(Now<gazeAt)return;
        gazeAt=Now+.18f;
        if(!gaze)gaze=FindFirstObjectByType<LookIK>();
        var point=LookPointOfInterestSpinner.GetTransform();
        bool active=gaze&&point&&gazeTarget?.GetValue(gaze) as Transform==point;
        if(active==watching||DialogCommands.IsDialogueRunning||Busy())return;
        watching=active;
        Say(active?"Дракон смотрит на спиннер":"Дракон отвёл взгляд");
    }
    void ChooseExtra(Tool tool,Vector3 pos,Quaternion rot,string name){
        var eq=FindObjectsByType<InteractableToolEquip>(FindObjectsSortMode.None)
            .FirstOrDefault(e=>e.isActiveAndEnabled&&NameOf((Tool)equipped.GetValue(e))==name&&
                (name!="Перо феникса"||e.placedModelActive||(string)placeFlag.GetValue(e)=="HasPhoenixFeather")&&
                (bool)canUse.Invoke(e,new object[]{tool}));
        if(!eq){Say("Нет доступного действия. "+name);return;}
        landmark=eq.transform;markName=Describe(eq);Plan(pos);
        Say(markName+". "+Bearing(pos,rot));
    }
}
