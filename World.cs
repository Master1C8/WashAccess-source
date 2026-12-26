using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using com.gatordragongames.washnwalk.tools;

public sealed partial class WashAccess
{
    const BindingFlags hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    static readonly MethodInfo canUse=typeof(Interactable).GetMethod("CanInteract",hidden);
    static readonly FieldInfo equipped=typeof(InteractableToolEquip).GetField("tool",hidden);
    static readonly FieldInfo water=typeof(ToolModelSponge).GetField("fillAmount",hidden);
    static readonly FieldInfo offset=typeof(ToolModelScreenMovable).GetField("lookOffset",hidden);
    static readonly FieldInfo receiver=typeof(HitboxPlapInteractable).GetField("interactable",hidden);
    static readonly FieldInfo lightTarget=typeof(InteractableLightToggle).GetField("toggleTarget",hidden);
    readonly Collider[] contacts=new Collider[32];
    string nearby="",toolName="",stage="";
    float nextPing,nextScan,clean,soap;
    bool gotProgress;
    bool wet;
    bool saidLow;
    InteractableWetSponge lastBucket;
    float lastFill=-1;
    static string BucketWater(ToolModelBucket bucket){
        if(bucket.fillAmount<.001f)return "Ведро пустое";
        int amount=Math.Max(1,Percent(bucket.fillAmount));
        return $"В ведре {SpokenPercent(amount)} воды";
    }
    float previousSpongeFill=-1;
    void WaterFeedback(Interactable item,ToolModel model){
        if(item is InteractableWetSponge dip&&dip.bucket){
            lastBucket=dip;
        }
        if(item is InteractableWaterSource){
            var bucket=FindObjectsByType<InteractableWetSponge>(FindObjectsSortMode.None)
                .FirstOrDefault(x=>x.bucket&&Vector3.Distance(item.transform.position,x.transform.position)<2);
            if(bucket&&bucket.bucket.fillAmount>.99f&&lastFill>=0&&lastFill<.99f)
                Say("Ведро наполнено",0,Cue.Action);
            lastFill=bucket?bucket.bucket.fillAmount:-1;
        }else lastFill=-1;
        if(!(model is ToolModelSponge sponge)){wet=false;saidLow=false;previousSpongeFill=-1;return;}
        float fill=(float)water.GetValue(sponge);
        bool dipped=previousSpongeFill>=0&&fill>previousSpongeFill+.001f;
        previousSpongeFill=fill;
        if(fill>.3f)saidLow=false;
        if(dipped&&lastBucket&&lastBucket.bucket){
            wet=fill>0;
            Say($"Губка намочена. {BucketWater(lastBucket.bucket)}"+(fill<.99f?$". В губке {Mathf.CeilToInt(fill*100)}%":""),0,Cue.Action);
        }else if(fill<=0&&wet){wet=false;Say("Губка высохла. Смочите её в ведре",0,Cue.Action);}
        else if(fill>0&&!wet){wet=true;if(dipped)Say("Губка намочена",0,Cue.Action);}
        else if(wet&&!saidLow&&fill<.2f&&!Busy()){
            saidLow=true;
            Say("В губке мало воды");
        }
    }
    string ToolStatus(string held,ToolModel model){
        if(held=="Спиннер")return watching?"Спиннер. Дракон смотрит на него":"Спиннер. Дракон смотрит в другую сторону";
        if(held is "Палка" or "Ботинок")return held+" в руках. Отнесите в контейнер"+ItemReport();
        if(basketReady&&(IsFood(held)||held=="Свободные руки"))return held+". "+BasketContents();
        if(held=="Станок"||held=="Свободные руки"&&WalkNWashSceneState.GetFlag("HasMountFrame")&&StationVisit())
            return StationLocation()+". "+StationHint();
        if(Delivery()&&held=="Лом")return "Лом в руках. "+DeliveryReport(held);
        if(itemKind=="Повязка"&&(held=="Аптечка"||held=="Повязка"||held=="Свободные руки"))return KitReport(held);
        if(model is ToolModelBucket bucket)return "Ведро в руках. "+BucketWater(bucket);
        if(!(model is ToolModelSponge sponge))return held;
        string message=SpongeReport(sponge)+".";
        if(lastBucket&&lastBucket.isActiveAndEnabled&&lastBucket.bucket)message+=" "+BucketWater(lastBucket.bucket);
        return message;
    }
    AudioSource ping;
    LookController look;
    void InitWorld(){
        WalkNWashSceneState.cleanEvaluationUpdated+=e=>{
            CleanProgress(e.cleanPercentage);
            RinseProgress(e.soapPercentage);
            clean=e.cleanPercentage;soap=e.soapPercentage;gotProgress=true;
        };
        WalkNWashSceneState.dragonStateChanged+=s=>{gotProgress=false;};
        ping=gameObject.AddComponent<AudioSource>();
        ping.spatialBlend=0;
        ping.volume=.22f;
        var samples=new float[3600];
        for(int i=0;i<samples.Length;i++) samples[i]=Mathf.Sin(i*2*Mathf.PI*660/48000)*Mathf.Sin(Mathf.PI*i/samples.Length);
        ping.clip=AudioClip.Create("Beacon",samples.Length,1,48000,false);
        ping.clip.SetData(samples,0);
        InitSurface();
        InitTalk();
    }
    static string NameOf(Tool tool){
        if(!tool||tool==ToolManager.GetEmptyTool()) return "Свободные руки";
        string n=tool.name.ToLowerInvariant();
        if(n=="mount")return "Станок";
        if(n=="egg")return "Яйцо";
        if(n=="niku")return "Мясо";
        if(n=="grapes")return "Виноград";
        if(n=="watermelon")return "Арбуз";
        if(n=="datefoodbasket")return "Корзинка для пикника";
        if(n=="phoenixfeather")return "Перо феникса";
        if(n=="spinner")return "Спиннер";
        if(n=="mountframe")return "Рама станка";
        if(n=="onahole")return "Вставка станка";
        if(n=="forestdebris")return "Палка";
        if(n=="shoes")return "Ботинок";
        if(n=="bandage")return "Повязка";
        if(n.Contains("sponge"))return "Губка";
        if(n.Contains("spray"))return "Распылитель";
        if(n.Contains("bucket"))return "Ведро";
        if(n.Contains("stool"))return "Табурет";
        if(n.Contains("herb"))return "Трава";
        if(n.Contains("medkit"))return "Аптечка";
        if(n.Contains("crowbar"))return "Лом";
        return tool.name;
    }
    static string Describe(Interactable item){
        if(item is InteractableToolEquip eq){
            var label=self?self.ItemLabel(eq):null;
            if(label!=null)return label;
            string name=NameOf((Tool)equipped.GetValue(eq));
            if(name=="Перо феникса"){
                bool display=(string)placeFlag.GetValue(eq)=="HasPhoenixFeather";
                if(eq.placedModelActive)return "Взять: Перо феникса"+(display?" у стойки с губкой":" у контейнера");
                return display?"Положить перо у стойки с губкой":"Вернуть перо к контейнеру";
            }
            if(name=="Табурет")return (eq.placedModelActive?"Взять: Табурет ":"Поставить табурет ")+StoolPlace(eq);
            if(IsFood(name)&&!eq.placedModelActive&&eq.GetComponentInParent<WalkNWashDragonDescriptor>())
                return "Дать дракону: "+name;
            if(IsFood(name)&&!eq.placedModelActive)return "Вернуть в корзинку: "+name;
            if(name=="Корзинка для пикника"&&!eq.placedModelActive&&eq.name=="Picnic_Socket")return "Поставить корзинку для пикника";
            string station=MountLabel(eq,name);
            if(station!=null)return station;
            if(name=="Аптечка"&&eq.name.StartsWith("Medkit_Open")&&!eq.placedModelActive)return "Поставить аптечку на пол у головы со стороны крана";
            if(name=="Повязка")return eq.placedModelActive?"Взять: Повязка из аптечки":"Вернуть повязку в аптечку";
            if(Bin(eq)&&(name=="Палка"||name=="Ботинок"))return "Контейнер. Выбросить "+(name=="Палка"?"палку":"ботинок");
            if(name=="Ведро"&&self){
                if(!self.underTap)self.BucketPlaces();
                string where=self.PlaceName(eq);
                if(!eq.placedModelActive)return "Поставить ведро "+where;
                if(eq.GetPlacedModel() is ToolModelBucket bucket)return $"Взять: Ведро {where}. {BucketWater(bucket)}";
            }
            return (eq.placedModelActive?"Взять: ":"Вернуть: ")+name;
        }
        if(item is InteractableDragonTalk)return "Поговорить";
        if(item is InteractableDragonWindow)return "Окно. Начать разговор с посетителем";
        if(item is InteractableWetSponge dip)return !dip.bucket?"Цель пока недоступна.":dip.bucket.fillAmount<.001f?
            "Ведро пустое. Верните губку и наполните ведро под краном":"Смочить губку. "+BucketWater(dip.bucket);
        if(item is InteractableWaterSource source){
            var socket=tapSocket?.GetValue(source) as InteractableToolEquip;
            if(!socket||!socket.placedModelActive)return "Кран. Сначала поставьте ведро под кран";
            return socket.GetPlacedModel() is ToolModelBucket b&&b.fillAmount>=.999f?"Кран. Ведро уже полное":"Набрать воду. Кран";
        }
        if(item is InteractableDismissButton)return "Кнопка ворот. "+(WalkNWashSceneState.GetDragonState() switch {
            WalkNWashSceneState.DragonState.WaitingOnIntroDialogue=>"Впустить посетителя",
            WalkNWashSceneState.DragonState.WaitingOnExitButton=>"Выпустить посетителя",
            _=>"Сейчас неактивна"
        });
        if(item is InteractableLightToggle light){
            var target=lightTarget?.GetValue(light) as GameObject;
            if(!target)return "Освещение";
            return target.activeInHierarchy?"Освещение включено. Выключить":"Освещение выключено. Включить";
        }
        if(item is InteractablePhone)return "Телефон. Ответить";
        if(item is InteractableJukebox)return "Музыкальный автомат. "+MusicState();
        if(item is InteractableCrate)return item.name.StartsWith("ShipmentCrateMountFrame")?
            (item.name.EndsWith("(1)")?"Вскрыть ящик со вставкой":"Вскрыть ящик с рамой"):"Ящик";
        return item.name;
    }
    string Target(Interactable item,Vector3 pos,Quaternion rot){
        if(!item)return "";
        var name=Describe(item);
        if(item is InteractableToolEquip&&name.StartsWith("Дракон отказался"))return name;
        if(!item.interactsWithHand&&item is InteractableToolEquip or InteractableDragonWindow or InteractableLightToggle or InteractableCrate)
            return name+". В прицеле. Нажмите E";
        if(item is InteractableDismissButton&&name.EndsWith("неактивна")||item is InteractableWaterSource&&name.StartsWith("Кран."))return name;
        if(item is InteractableJukebox)return name+". В прицеле. "+MusicAction()+WaterWarning();
        if(!item.interactsWithHand)return name;
        return name+(HandOnTarget(item,pos,rot)?". В прицеле. Удерживайте E":". Наведитесь точнее");
    }
    bool HandOnTarget(Interactable item,Vector3 pos,Quaternion rot){
        var forward=rot*Vector3.forward;
        if(Physics.Raycast(pos+.1f*forward,forward,out var hit,2,385)){
            int count=Physics.OverlapSphereNonAlloc(hit.point,.1f,contacts,64);
            for(int i=0;i<count;i++){
                var trigger=contacts[i].GetComponent<HitboxPlapInteractable>();
                if(trigger&&(Interactable)receiver.GetValue(trigger)==item)return true;
            }
        }
        return false;
    }
    static string Direction(Vector3 local){
        float yaw=Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg;
        int hour=(Mathf.RoundToInt(yaw/30)+11+12)%12+1;
        return $"На {hour}. Расстояние {local.magnitude:F1} м."+(local.y>.4f?" Выше":local.y<-.4f?" Ниже":"");
    }
    void Beacon(Vector3 local){
        if(Now<nextPing) return;
        var d=local.normalized;
        ping.panStereo=Mathf.Clamp(d.x*1.7f,-1,1);
        ping.pitch=d.z>.998f?2.1f:Mathf.Pow(2,d.y*.9f)*(d.z<0?.55f:1);
        ping.Play();
        nextPing=Now+Mathf.Clamp(.14f+.1f*local.magnitude,.18f,.75f);
    }
    void Choose(Tool tool, Vector3 pos, Quaternion inv,bool reverse=false){
        var items=FindObjectsByType<Interactable>(FindObjectsSortMode.InstanceID)
            .Where(x=>x.isActiveAndEnabled&&(bool)canUse.Invoke(x,new object[]{tool}))
            .OrderBy(x=>x is InteractableDragonWindow||x is InteractableDragonTalk||x is InteractableDismissButton?0:x is InteractableToolEquip?1:2)
            .Select(x=>new Landmark(x)).ToList();
        if(WalkNWashSceneState.TryGetActiveDragon(out var dragon)&&dragon.headTransform)
            items.Add(new Landmark(dragon.headTransform));
        if(items.Count==0){mark=null;Say("Нет ориентиров");return;}
        int current=items.FindIndex(x=>mark!=null&&x.Point==mark.Point&&x.Item==mark.Item);
        int i=(reverse?Mathf.Max(0,current)+items.Count-1:current+1)%items.Count;
        SelectMark(items[i],pos);
        SayMark($". {i+1} из {items.Count}. "+Bearing(pos,Quaternion.Inverse(inv)));
    }
    static int Percent(float value)=>Mathf.RoundToInt(Mathf.Clamp01(value)*100);
    static string SpokenPercent(int amount){
        string unit=amount%100>=11&&amount%100<=14?"процентов":(amount%10) switch {
            1=>"процент",2 or 3 or 4=>"процента",_=>"процентов"
        };
        return $"{amount} {unit}";
    }
    string WashReport(){
        if(!gotProgress)return "";
        // Keep a reading just below the game's threshold distinct from 80%.
        string value=clean>=.79f&&clean<.8f?(Mathf.FloorToInt(clean*1000)/10f).ToString("F1").Replace('.',',')+" процента":
            clean>0&&Percent(clean)==0?"меньше одного процента":SpokenPercent(Percent(clean));
        return $". Чистота {value}. Пена {SpokenPercent(Mathf.CeilToInt(soap*100))}.";
    }
    static string Obstacles(Vector3 pos,Quaternion rot){
        var forward=Quaternion.Euler(0,rot.eulerAngles.y,0);
        string Scan(int angle){
            var ray=forward*Quaternion.Euler(0,angle,0)*Vector3.forward;
            return Physics.SphereCast(pos-Vector3.up*.45f,.15f,ray,out var hit,5,385,QueryTriggerInteraction.Ignore)
                ?$"{hit.distance:F1} м":"свободно";
        }
        return $"Слева {Scan(-45)}. Впереди {Scan(0)}. Справа {Scan(45)}.";
    }
    static string TaskHint(){
        if(Delivery())return self.DeliveryReport(NameOf(ToolManager.GetCurrentTool()));
        switch(WalkNWashSceneState.GetDragonState()){
            case WalkNWashSceneState.DragonState.WaitingToBeLetIn:return WindowPrompt;
            case WalkNWashSceneState.DragonState.WaitingOnIntroDialogue:return "Нажмите кнопку ворот";
            case WalkNWashSceneState.DragonState.WalkingToWash:return "Посетитель идёт на мойку";
            case WalkNWashSceneState.DragonState.WaitingOnExitButton:return "Откройте ворота для выхода. Выберите кнопку ворот";
            case WalkNWashSceneState.DragonState.WalkingToExit:return "Посетитель уходит";
            case WalkNWashSceneState.DragonState.WaitingOnBeingWashed:
                var stationHint=StationHint();
                if(stationHint!="")return stationHint;
                switch(WalkNWashSceneState.GetHighestPriorityEvaluation()){
                    case LevelEvaluator.Evaluation.DONE:return "Мойка засчитана";
                    case LevelEvaluator.Evaluation.DIRTY:return "Осталась грязь";
                    case LevelEvaluator.Evaluation.SOAPY:return "Осталась пена. Используйте распылитель";
                    case LevelEvaluator.Evaluation.NEED_HAND_JOB:return "Осталась мастурбация. Выберите зону запятой";
                    case LevelEvaluator.Evaluation.BOOTSY:return "Снять обувь";
                    case LevelEvaluator.Evaluation.DEBRISY:return "Снимите палки. Точка с запятой — выбрать цель";
                    case LevelEvaluator.Evaluation.NEED_BANDAGES:
                    case LevelEvaluator.Evaluation.NEED_MORE_BANDAGES:return "Нужны повязки";
                    default:return "Идёт мойка";
                }
            default:return "Ожидание";
        }
    }
    void World(Keyboard k){
        if(!ToolManager.IsValid()||!MenuManager.actions.Player.enabled||Time.timeScale==0)return;
        if(!look) look=FindFirstObjectByType<LookController>();
        if(!look)return;
        var pos=LookController.GetLookPosition();
        var rot=LookController.GetLookRotation();
        var inv=Quaternion.Inverse(rot);
        var tool=ToolManager.GetCurrentTool();
        if(!tool)return;
        var item=Interactable.GetCachedInteractable();
        var model=tool.GetModel();
        bool stool=model is ToolModelFootstool;
        bool carrying=model is ToolModelBucket||stool;
        string held=NameOf(tool);
        if(mark!=null&&(!mark.Active||(k.rKey.isPressed||k.oKey.wasPressedThisFrame)&&!mark.Available(tool))){
            mark=null;route.Clear();turn="";
            if(!carrying&&(k.rKey.wasPressedThisFrame||k.oKey.wasPressedThisFrame)&&!k.yKey.isPressed){
                Say("Цель пока недоступна.");return;
            }
        }
        if(PhoneGuide(k,tool,pos,rot))return;
        CheckTalk();
        UpdateDelivery(held);
        UpdateItems(tool);
        UpdateBasket();
        WatchSpinner(held);
        StationFeedback();
        ReactionFeedback();
        Surface(k,pos,rot,model);
        if(StoolGuide(k,pos,rot,stool))return;
        if(ClimbGuide(k,rot))return;
        if(PoseGuide(k,pos,rot))return;
        CheckMotion(pos);
        if(k.semicolonKey.wasPressedThisFrame){
            if(held=="Перо феникса"||held=="Спиннер"||held=="Свободные руки"&&itemKind=="Ботинок"&&itemCount==0&&!WalkNWashSceneState.GetFlag("HasPhoenixFeather"))
                ChooseExtra(tool,pos,rot,held=="Спиннер"?"Спиннер":"Перо феникса");
            else if(Delivery()||slots.Length==0&&(PicnicVisit()||WalkNWashSceneState.GetFlag("HasMountFrame")))ChooseStation(tool,pos,rot,k.shiftKey.isPressed);
            else ChooseItem(tool,pos,rot,k.shiftKey.isPressed);
        }
        else if(k.mKey.wasPressedThisFrame&&k.shiftKey.isPressed)SelectMusic(pos,rot);
        else if(k.mKey.wasPressedThisFrame){
            guided=!guided;
            Plan(pos);
            Say(guided?"Подсказки маршрута включены":"Прямой маяк");
        }
        else if(k.nKey.wasPressedThisFrame&&carrying)Say("Удерживайте R и поворачивайтесь."+(stool?"":" Двойной сигнал — под краном"));
        else if(k.nKey.wasPressedThisFrame) Choose(tool,pos,inv,k.shiftKey.isPressed);
        else if(k.fKey.wasPressedThisFrame)Say(Obstacles(pos,rot));
        else if(k.tKey.wasPressedThisFrame){
            if(k.shiftKey.isPressed&&!(model is ToolModelBucket))
                SayLive(()=>CurrentTool(tool)?LocateBucket(pos,rot):null);
            else SayLive(()=>CurrentTool(tool)?ToolStatus(held,tool.GetModel()):null);
        }
        else if(k.pKey.wasPressedThisFrame) Say(TalkStatus()+TaskHint()+WashReport());
        else if(k.qKey.wasPressedThisFrame){
            if(waterRisk&&model is ToolModelSprayer&&!(item is InteractableJukebox)){
                Say("На пути струи музыкальный автомат. Вас может отбросить");return;
            }
            if(Time.time<musicReady&&mark?.Item is InteractableJukebox){
                SaySelected(_=>MusicState()+". "+MusicAction());return;
            }
#if TEST_BUILD
            if(bucketTest&&carrying&&k.rKey.isPressed)Debug.Log("[bucket] dispatch R+Q");
#endif
            bool rubbing=model is ToolModelSponge&&Now-Math.Max(touched,otherContact)<.2f;
            bool stream=model is ToolModelSprayer&&(spraying||streamOnBody);
            if(!rubbing&&!stream&&item)SayFocused(item,tool,Cue.Request);
            else Say(rubbing||stream?surfaceText:stool?"В прицеле нет места для табурета":carrying?"В прицеле нет места для ведра":surfaceText);
        }
        else if(carrying&&k.rKey.isPressed)ScanPlaces(k,tool,pos,rot,stool);
        else if(held=="Свободные руки"&&basketReady&&k.rKey.isPressed&&(!landmark||k.leftShiftKey.isPressed)){
            mark=null;
            ScanTargets(k,tool,pos,rot,picnicFood,false);
        }
        else if((held=="Повязка"&&itemKind=="Повязка"||held=="Свободные руки"&&itemKind is "Палка" or "Ботинок"&&itemCount>0)
            &&k.rKey.isPressed&&(!landmark||k.leftShiftKey.isPressed)){
            mark=null;
            ScanTargets(k,tool,pos,rot,slots,false);
        }
        else if(held=="Лом"&&shipment!=null&&OpenCount<2&&k.rKey.isPressed&&(!landmark||k.leftShiftKey.isPressed)){
            mark=null;
            ScanTargets(k,tool,pos,rot,shipment,true);
        }
        else if(k.oKey.wasPressedThisFrame){
            if(k.yKey.isPressed)Say(RadarReport());
            else if(k.rKey.isPressed&&landmark){
                var step=Guide(pos);
                Say(turn==BlockedRoute?turn:(turn==""?"":turn+". ")+AimHint(inv*(step-pos)));
            }
            else{
                string heading=$"Курс {Mathf.RoundToInt(rot.eulerAngles.y)}. Наклон {Mathf.RoundToInt(-Mathf.DeltaAngle(0,rot.eulerAngles.x))}.";
                if(landmark)SayMark(". "+Bearing(pos,rot),heading+" ");
                else Say(heading);
            }
        }
        else if(k.rKey.wasPressedThisFrame&&!landmark&&held is "Палка" or "Ботинок")ChooseItem(tool,pos,rot,false);
        else if(k.rKey.wasPressedThisFrame&&!landmark) Choose(tool,pos,inv);
        if(!carrying&&k.rKey.isPressed&&landmark){
            string previous=turn;
            var diff=Guide(pos)-pos;
            if(turn==BlockedRoute){
                if(previous!=turn||k.rKey.wasPressedThisFrame)Say(turn);
            }else{
                if(previous!=turn){
                    string suffix=". "+Direction(inv*diff);
                    if(turn=="")SayMark(suffix,kind:Cue.Hint);
                    else Say(turn+suffix,0,Cue.Hint);
                }
                Beacon(inv*diff);
            }
        }
        if(Now<nextScan)return;
        nextScan=Now+.14f;
        if(held!=toolName){
            if(toolName!="")mark=null;
            if(IsFood(held))Say(held+" в руках. "+BasketContents()+". Точка с запятой — дать Райану");
            else if(held=="Корзинка для пикника")Say("Корзинка в руках. Точка с запятой — найти место перед Райаном");
            else if(held=="Станок")Say(StationLocation()+". "+(StationDenied()?"Верните его на склад":"Точка с запятой — выбрать место"));
            else if(held=="Перо феникса")Say("Перо феникса в руках. Точка с запятой — место у стойки с губкой");
            else if(held=="Спиннер")Say("Спиннер в руках. Подойдите к голове дракона. Точка с запятой — вернуть спиннер");
            else if(itemKind=="Повязка"&&(held=="Аптечка"||held=="Повязка")){
                Say(KitReport(held)+(held=="Повязка"?". Для поиска удерживайте Ар и поворачивайтесь":""));
            }else if(toolName=="Аптечка"&&openKit&&openKit.placedModelActive){
                supplies=null;
                Say("Аптечка открыта"+SupplyReport()+". Возьмите повязку");
            }else if(toolName=="Повязка"&&openKit&&openKit.placedModelActive&&held=="Свободные руки"){
                Say("Повязка возвращена"+SupplyReport());
            }else if(stool){
                FindStool();onStool=onStep=false;spokenSupport=pendingSupport=0;
                Say("Табурет в руках. Для поиска места удерживайте Ар и поворачивайтесь");
            }else if(toolName=="Табурет"){
                FindStool();
                if(placedStool)Say("Табурет поставлен "+StoolPlace(placedStool));
            }else if(carrying){
                BucketPlaces();
                Say("Ведро в руках. "+BucketWater((ToolModelBucket)model)+". Для поиска места удерживайте R и поворачивайтесь");
            }else if(toolName=="Ведро"&&PlacedBucket() is InteractableToolEquip place){
                Say($"Ведро поставлено {PlaceName(place)}. "+BucketWater((ToolModelBucket)place.GetPlacedModel())+
                    (place==underTap?". Наведитесь на кран":""));
            }else if(model is ToolModelSponge picked)Say(SpongeReport(picked));
            else if(toolName!="") Say(held);
            toolName=held;
        }
        WaterFeedback(item,model);
        string task=TaskHint();
        if(task!=stage&&!Busy()&&WalkNWashSceneState.TryGetActiveDragon(out _)&&!DialogCommands.IsDialogueRunning){
            stage=task;
            if(task!="Ожидание"&&task!=WindowPrompt&&task!=stationSpeech) Say(task,0,Cue.Hint);
        }
        string target=Target(item,pos,rot);
        if(target==""||(!Busy()&&target!=nearby)){
            nearby=target;
            if(target!=""&&(detailMode==0||detailMode==1&&mark?.Item==item))SayFocused(item,tool,Cue.Hint);
        }
    }
}
