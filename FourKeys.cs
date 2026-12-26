using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Yarn.Unity;
using com.gatordragongames.washnwalk.tools;
using Visit=WalkNWashSceneState.DragonState;
using TaskState=LevelEvaluator.Evaluation;

public sealed partial class WashAccess
{
    const string Welcome="Добро пожаловать в WashAccess. Нажмите Эф один, чтобы узнать, как играть. ";
    const string KeyGuide="Эф два — узнать, что сейчас происходит. Эф три — узнать, что делать дальше. Эф четыре — выполнить предложенное действие автоматически. ";
    const string SelectKeys="Таб и Шифт Таб — выбор. Стрелки — навигация. Ввод — подтвердить.";
    const string LineKeys="Точка — следующая реплика. Ви — повтор реплики.";
    const string ManualOnly="Этот шаг выполните сами. ";
    bool welcomed;
    enum Screen { Menu, Loading, Choice, Line, Story, Floor }
    Screen CurrentScreen(){
        string current=MenuManager.GetCurrentMenuName()??"";
        if(current=="Menu_Loading")return Screen.Loading;
        if(current!=""&&current!="Menu_Unpaused"&&(sceneHint==""||current is "Menu_Pause" or "Menu_Options" or "Menu_DeleteSave"))return Screen.Menu;
        if(Controls().Any(x=>x is OptionItem))return Screen.Choice;
        if(!dialogue)dialogue=FindFirstObjectByType<DialogueRunner>();
        if(dialogue&&dialogue.IsDialogueRunning)return Screen.Line;
        if(sceneHint!="")return Screen.Story;
        return OnFloor()?Screen.Floor:Screen.Loading;
    }
    bool OnFloor()=>sceneHint==""&&MenuManager.GetCurrentMenuName()=="Menu_Unpaused"&&
        Time.timeScale>0&&ToolManager.IsValid()&&MenuManager.actions.Player.enabled&&look&&
        ToolManager.GetCurrentTool()&&!DialogCommands.IsDialogueRunning;
    string MenuKeys(){
        var controls=Controls();
        if(controls.Length==0)return "Би — прочитать экран. Эйч — справка.";
        return SelectKeys+(controls.Any(x=>x is Slider)?" Стрелки влево и вправо — изменить значение.":"")+
            (controls.Any(x=>x is Toggle&&x.GetComponentInParent<TMPro.TMP_Dropdown>())?" Эскейп — закрыть список.":"")+
            " Би — прочитать экран. Эйч — справка.";
    }
    string FloorKeys(){
        var model=ToolManager.GetCurrentTool().GetModel();
        bool carry=model is ToolModelBucket or ToolModelFootstool;
        string keys="Дабл ю, Эй, Эс, Ди или стрелки — ходьба. Ай, Джей, Кей, Эл — обзор. Левый Опшн замедляет обзор. Правый Шифт ускоряет обзор. Пробел — прыжок. Левый Контрол или Си — присесть. "+
            (carry?"Ар — поиск места. ":"Эн и Шифт Эн — ориентиры. Ар — маяк. Эм — режим маршрута. ")+
            "О — курс и наклон. Ар и О — направление. Эф — препятствия. Кью — цель. Латинская Е — действие. Ти — предмет. Пи — задание. ";
        if(model is ToolModelEmpty)keys+="Ввод — тявкнуть. ";
        if(model is ToolModelSponge&&FirstVisit())keys+="Левый Шифт с Игреком — радар ближайшей передней лапы. ";
        if(!(model is ToolModelBucket))keys+="Шифт Ти — ведро. ";
        if(model is ToolModelSponge or ToolModelSprayer)
            keys+="Игрек — поиск "+(model is ToolModelSponge?"грязи":"пены")+". Игрек и О — поправка. Ввод — применить инструмент. ";
        if(carry)keys+="Эн — справка по размещению. Эм — режим маршрута. ";
        if(placedStool&&!(model is ToolModelFootstool))keys+="Обратная косая черта — табурет, вместе с О — направление. ";
        if(FindFirstObjectByType<InteractableJukebox>())keys+="Шифт Эм — музыкальный автомат. ";
        if(ringing)keys+="Апостроф — телефон. ";
        if(itemKind!=""||Delivery()||PicnicVisit()||StationVisit())keys+="Точка с запятой — цель задания, с Шифтом — предыдущая. ";
        if(basketReady||itemCount>0||shipment!=null)keys+="Левый Шифт с Ар — поиск предметов задания. ";
        if(WalkNWashSceneState.TryGetActiveDragon(out var d)&&d.skin&&d.skin.gameObject.activeInHierarchy&&d.headTransform&&
            WalkNWashSceneState.GetDragonState() is not (Visit.WaitingToAppear or Visit.Exited)){
            keys+="Эф шесть — подробность речи. Эф семь — громкость окружения. ";
            if(WalkNWashSceneState.GetDragonState()==Visit.WaitingOnBeingWashed)
                keys+="Запятая и Шифт Запятая — зоны. Косая черта — маяк зоны, вместе с О или Кью — направление. "+
                    "Левая квадратная скобка — подъём, с Шифтом — спуск, с О — направление. Правая — опора. ";
        }
        return keys+"Джи — звук поверхности. Ю — названия областей. Би — экран. Эйч — подробная справка. Эскейп — пауза.";
    }
    string HelpKeys(Screen screen){
        string keys=screen switch {
            Screen.Menu=>MenuKeys(),
            Screen.Choice=>SelectKeys+" Ви — повтор реплики. Би — экран. Эйч — подробная справка.",
            Screen.Line=>LineKeys+" Би — экран. Эйч — подробная справка.",
            Screen.Story=>sceneHint,
            Screen.Floor=>FloorKeys(),
            _=>"Дождитесь загрузки."
        };
        if(screen!=Screen.Choice&&screen!=Screen.Line&&lastLine!="")keys+=" Ви — повтор реплики.";
        if(screen==Screen.Floor||lastLine!="")keys+=" Шифт Ви — последнее событие.";
        return KeyGuide+(screen==Screen.Floor?"Короткое нажатие — один шаг. Удерживайте для продолжения. Повторное нажатие отменяет помощь. ":
            "Здесь Эф четыре только подсказывает. ")+keys+" Икс — остановить речь. Зет — повтор сообщения.";
    }
    string Situation(Screen screen){
        if(screen==Screen.Menu)return Title(MenuManager.GetCurrentMenuName())+". "+(focus==""?"Нет выбранного пункта. Нажмите Таб":focus)+
            (menu=="Menu_Options"&&SaveAvailable()?". Есть несохранённые изменения":"");
        if(screen==Screen.Choice)return "Выбор ответа. "+focus;
        if(screen==Screen.Line)return "Идёт разговор. "+lastLine;
        if(screen==Screen.Story)return sceneHint;
        if(screen!=Screen.Floor)return "Загрузка. Подождите.";
        var tool=ToolManager.GetCurrentTool();
        var pos=LookController.GetLookPosition();
        string place=pos.z< -10.5f?(pos.x< -4?"Боковая комната":"У окна"):
            pos.z>9.45f&&pos.y>2.6f?(pos.x> -4?"Верхняя площадка":"На лестнице"):"Зал мойки";
        string visitor="";
        if(WalkNWashSceneState.TryGetActiveDragon(out var d)){
            string name=Character(d.name+" "+(d.gameObject?d.gameObject.name:"")) switch {
                1=>"Райан",2=>"Конрад",3=>"Александр",_=>"Посетитель"};
            visitor=name+". ";
            if(d.headTransform)visitor+=Direction(Quaternion.Inverse(Quaternion.Euler(0,LookController.GetLookRotation().eulerAngles.y,0))*
                (d.headTransform.position-pos))+". ";
        }
        var state=WalkNWashSceneState.GetDragonState();
        string task=state==Visit.WalkingToWindow?"Посетитель идёт к окну":TaskHint();
        return place+". "+visitor+(ringing?"Звонит телефон. ":"")+(state==Visit.WaitingOnBeingWashed?TalkStatus():"")+
            task.TrimEnd('.')+". "+ToolStatus(NameOf(tool),tool.GetModel())+WashReport();
    }

    enum Work { Manual, Use, Scrub, Rinse }
    sealed class Suggestion {
        internal Work kind;
        internal Interactable target;
        internal string text;
        internal Visit state;
        internal Tool tool;
        internal int visitor;
        internal bool Same(Suggestion other)=>kind==other.kind&&state==other.state&&
            tool==other.tool&&visitor==other.visitor&&target==other.target&&
            (kind!=Work.Manual||text==other.text);
    }
    static Suggestion Manual(string text)=>new Suggestion{text=text};
    Suggestion Recommend(Screen screen){
        switch(screen){
            case Screen.Choice:return Manual("Выберите ответ. "+SelectKeys);
            case Screen.Line:return Manual(LineKeys);
            case Screen.Story:return Manual(sceneHint);
            case Screen.Menu:
                string context=menu switch {
                    "Menu_DeleteSave"=>"Чтобы отменить удаление, выберите Назад. ",
                    "Menu_SlotsLoad"=>"Выберите слот сохранения. ",
                    "Menu_Options" when SaveAvailable()=>"Чтобы применить изменения, выберите Сохранить. ",
                    "Menu_Main"=>"Выберите пункт меню. ",
                    _=>""
                };
                return Manual(context+MenuKeys());
            case Screen.Loading:return Manual("Дождитесь загрузки.");
        }
        var tool=ToolManager.GetCurrentTool();
        var state=WalkNWashSceneState.GetDragonState();
        var result=FloorStep(tool,state);
        result.state=state;result.tool=tool;
        if(WalkNWashSceneState.TryGetActiveDragon(out var d)&&d.gameObject)result.visitor=d.gameObject.GetInstanceID();
        return result;
    }
    static bool Usable(Interactable item,Tool tool)=>item&&item.isActiveAndEnabled&&(bool)canUse.Invoke(item,new object[]{tool});
    Suggestion FloorStep(Tool tool,Visit state){
        var pos=LookController.GetLookPosition();
        Suggestion Use(Interactable item,string key="Эн"){
            if(!Usable(item,tool))return Manual("Цель пока недоступна. Пи — задание. Эйч — подробная справка.");
            string method=key==""?"Ар — найти место":item is InteractableWetSponge?
                "Шифт Ти — узнать, где ведро. Клавишей Эн выберите Смочить губку. Ар — маяк":
                key+" — выбрать цель. Ар — маяк";
            return new Suggestion{kind=Work.Use,target=item,text=Describe(item)+". "+method+
                ". Подойдите и наведитесь. "+(item.interactsWithHand?"Удерживайте":"Нажмите")+" латинскую Е."};
        }
        InteractableToolEquip Rack(string name,bool take)=>FindObjectsByType<InteractableToolEquip>(FindObjectsSortMode.InstanceID)
            .Where(e=>e.placedModelActive==take&&NameOf((Tool)equipped.GetValue(e))==name&&Usable(e,tool))
            .OrderBy(e=>(e.transform.position-pos).sqrMagnitude).FirstOrDefault();
        if(state==Visit.WaitingToBeLetIn)return Use(FindFirstObjectByType<InteractableDragonWindow>());
        if(state is Visit.WaitingOnIntroDialogue or Visit.WaitingOnExitButton)return Use(FindFirstObjectByType<InteractableDismissButton>());
        if(state==Visit.WaitingOnBeingWashed&&TalkReady()&&WalkNWashSceneState.TryGetActiveDragon(out var visitor))return Use(visitor.dragonTalk);
        if(ringing&&Usable(phone,tool))return Use(phone,"Апостроф");
        if(Delivery())return Manual(TaskHint()+". Эйч — управление доставкой.");
        if(state!=Visit.WaitingOnBeingWashed)return Manual("Дождитесь посетителя. Эф два — проверить состояние.");
        if(StationHint()!="")return Manual(StationHint()+". Точка с запятой — цель задания. Эйч — управление.");
        string held=NameOf(tool);
        var model=tool.GetModel();
        var task=WalkNWashSceneState.GetHighestPriorityEvaluation();
        if(held is "Палка" or "Ботинок")return Manual("Отнесите предмет в контейнер. Точка с запятой — выбрать цель. Ар — маяк. Латинская Е — выбросить.");
        if(task==TaskState.DONE)return Manual("Мойка засчитана. Дождитесь приглашения к разговору или сигнала ворот.");
        if(model is ToolModelBucket){
            BucketPlaces();
            return Use(underTap,"");
        }
        if(task is TaskState.BOOTSY or TaskState.DEBRISY&&held=="Свободные руки")
            return Use(slots.Where(e=>Usable(e,tool)&&e.placedModelActive).OrderBy(e=>(e.transform.position-pos).sqrMagnitude).FirstOrDefault(),"Точка с запятой");
        if(task is not (TaskState.CONFUSED or TaskState.DIRTY or TaskState.SOAPY))
            return Manual(TaskHint()+". Эйч — управление. Пи — прогресс.");
        bool rinse=task==TaskState.SOAPY;
        string need=rinse?"Распылитель":"Губка";
        if(held!="Свободные руки"&&held!=need)
            return held is "Губка" or "Распылитель"?Use(Rack(held,false)):Manual("Освободите руки. Эйч — управление предметом.");
        if(rinse)return held==need?new Suggestion{kind=Work.Rinse,text="Смойте пену. Удерживайте Игрек для поиска пены и Ввод для полива."}:Use(Rack(need,true));
        if(model is ToolModelSponge sponge&&(float)water.GetValue(sponge)>=.025f)
            return new Suggestion{kind=Work.Scrub,text="Потрите грязный участок. Удерживайте Игрек для поиска грязи. Удерживайте Ввод и двигайте губкой клавишами Ай, Джей, Кей, Эл."};
        var bucket=PlacedBucket();
        if(!bucket)return Manual("Найдите ведро. Нажмите Шифт Ти.");
        if(((ToolModelBucket)bucket.GetPlacedModel()).fillAmount<.001f){
            if(held==need)return Use(Rack(held,false));
            return bucket==underTap?Use(FindFirstObjectByType<InteractableWaterSource>()):Use(bucket);
        }
        if(held!=need)return Use(Rack(need,true));
        var dip=FindObjectsByType<InteractableWetSponge>(FindObjectsSortMode.InstanceID)
            .FirstOrDefault(x=>x.bucket==bucket.GetPlacedModel());
        return Use(dip);
    }
}
