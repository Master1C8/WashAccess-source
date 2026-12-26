using System;
using System.Linq;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using Yarn.Unity;
using com.gatordragongames.washnwalk.tools;

public sealed partial class WashAccess : MonoBehaviour
{
    const string Voice="@executable_path/../Frameworks/WashVoice.dylib";
#if !ENGLISH_BUILD
    [DllImport(Voice)] static extern int speak(string text,int role);
    [DllImport(Voice)] static extern int speaking();
#endif
    static WashAccess self;
#if TEST_BUILD
    static readonly bool test=Environment.GetEnvironmentVariable("WASH_SMOKE")=="1";
    static readonly bool walk=demo||Environment.GetEnvironmentVariable("WASH_WALK")=="1";
    static readonly bool probe=walk||Environment.GetEnvironmentVariable("WASH_PROBE")=="1";
    static readonly bool fixedFrames=Environment.GetEnvironmentVariable("WASH_FIXED_FRAMES")=="1";
    static readonly bool talkTest=Environment.GetEnvironmentVariable("WASH_TALK")=="1";
    static readonly bool castTest=Environment.GetEnvironmentVariable("WASH_CAST")=="1";
#else
    static readonly bool test=false,probe=false;
#endif
    static string lastLine="", lastSpeech="";
    static int lastLineRole,lastRole;
    static int Character(string name){
        var key=(name??"").ToLowerInvariant();
        if(key.StartsWith("conrad")||key.Contains("конрад"))return 2;
        if(key.StartsWith("alexander")||key.Contains("александр"))return 3;
        if(key.Contains("ryan")||key.Contains("райан"))return 1;
        if(key.Contains("conrad"))return 2;
        if(key.Contains("alexander"))return 3;
        if(key.Contains("kobold")||key.Contains("player"))return 5;
        return 0;
    }
    static int Role(LocalizedLine line){
        var role=Character(line.CharacterName);
        if(role!=0)return role;
        // Some two-speaker nodes retain the original prefix in the raw line.
        var raw=line.RawText??"";
        if(raw.StartsWith("Ryan:"))return 1;
        if(raw.StartsWith("Conrad:"))return 2;
        if(self&&!self.dialogue)self.dialogue=FindFirstObjectByType<DialogueRunner>();
        var node=self&&self.dialogue&&self.dialogue.IsDialogueRunning?self.dialogue.Dialogue.CurrentNode:"";
        if(node?.EndsWith("_PhoneTutorial")==true)return 4;
        role=Character(node);
        if(role==0&&WalkNWashSceneState.TryGetActiveDragon(out var dragon))
            role=Character(dragon.name+" "+(dragon.gameObject?dragon.gameObject.name:""));
        return role==0?4:role;
    }
    static readonly System.Reflection.MethodInfo displayText=typeof(LocalizedLine).Assembly
        .GetType("Yarn.Unity.VnSpeakerDisplay")?.GetMethod("GetInlineText",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
    static readonly SpeechQueue speech=new SpeechQueue();
    static float voiceRetry;
    static int voiceFailures;
#if TEST_BUILD
    static readonly bool recoveryTest=Environment.GetEnvironmentVariable("WASH_RECOVERY")=="1";
    static bool faultVoice,faultRadar;
#endif
#if MOVIE_BUILD
    // AudioRenderer renders one fixed interval per frame, even when the
    // machine needs longer to capture the image. Timestamp input on that clock.
    static float Now=>lesson?Time.frameCount/24f:Time.realtimeSinceStartup;
#else
    static float Now=>Time.realtimeSinceStartup;
#endif
    static readonly string profile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal),
        "Library","Application Support",demo?"org.washaccess.demo/"+Guid.NewGuid().ToString("N"):test||probe?"org.washaccess.test/"+Guid.NewGuid().ToString("N"):PlayerProfile);
#if ENGLISH_BUILD
    const string PlayerProfile="org.washaccess.english";
#else
    const string PlayerProfile="org.washaccess.prototype";
#endif
    public static string Profile()=>profile;
    public static void Install(){
        if(self) return;
#if TEST_BUILD
#if MOVIE_BUILD
        if(lesson){
            Time.captureFramerate=24;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
        }else
#endif
        if(walk&&fixedFrames){
            Time.captureDeltaTime=1f/60f;
            Debug.Log("[clock] diagnostic fixed 60 Hz");
        }
        if(test&&!walk&&Environment.GetEnvironmentVariable("WASH_SETTINGS_FROM") is string prior){
            var name=Guid.ParseExact(prior,"N").ToString("N");
            Directory.CreateDirectory(profile);
            File.Copy(Path.Combine(Path.GetDirectoryName(profile),name,AccessPreferences.FileName),
                      Path.Combine(profile,AccessPreferences.FileName));
        }
        if(walk&&(replayEnd||resumeVisit)){
            var id=Guid.ParseExact(Environment.GetEnvironmentVariable("WASH_REPLAY_PROFILE"),"N");
            string slot=Path.Combine("defaultUser","slot1","savegame.dgn");
            var destination=Path.Combine(profile,slot);
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            File.Copy(Path.Combine(Path.GetDirectoryName(profile),id.ToString("N"),slot),destination);
            Debug.Log("[replay] source "+id.ToString("N"));
            if(resumeVisit)Debug.Log("[replay] visit index="+itemLevel);
        }
#endif
        if(test||probe) Application.runInBackground=!demo||demoCheck;
        var go=new GameObject("WashAccess");
        DontDestroyOnLoad(go);
        self=go.AddComponent<WashAccess>();
        Debug.Log("[WA] installed "+Profile());
    }
    static string Plain(string s)=>Regex.Replace(Regex.Replace((s??"").Replace("\\n"," "),"<[^>]*>"," "),@"\s+"," ").Trim();
    static void Say(string s,int role=0,Cue kind=Cue.Request,Func<string> refresh=null){
        s=Plain(s);
#if MOVIE_BUILD
        if(self&&s!="")self.MovieEvent("speech",s);
        if(lesson&&s!=""){
            if(self&&self.recording)self.LessonSpeech(kind,s);
#if !ENGLISH_BUILD
            lastSpeech=s;lastRole=role;
            return;
#endif
        }
#endif
        if(test||probe)Debug.Log("[WA] "+s);
        if(s=="")speech.Reset();
#if TEST_BUILD && !ENGLISH_BUILD
        if(probe&&(!demo||demoCheck)&&!(fourTest&&kind==Cue.Invitation)&&!(talkTest&&(s==""||kind==Cue.Invitation||s==TalkInterruption))&&!(castTest&&(s==""||role>=1&&role<=3))){
            if(s!=""){lastSpeech=s;lastRole=role;}
            return;
        }
#endif
        if(s==""){
            try{speak("",0);}catch(Exception e){VoiceFault(e);}
            return;
        }
        speech.Post(s,role,kind,Now,refresh);
        PumpSpeech();
    }
    static void VoiceFault(Exception error){
        voiceRetry=Now+Math.Min(8,1<<Math.Min(3,voiceFailures++));
        if(voiceFailures==1)Debug.LogWarning("[WA] speech retry scheduled "+error.Message);
    }
    static bool Playing(){
        if(speech.Current==null)return false;
        try{return speaking()!=0;}
        catch(Exception e){VoiceFault(e);return false;}
    }
    static bool Busy()=>speech.Pending||Now>=voiceRetry&&Playing();
    static void PumpSpeech(){
#if ENGLISH_BUILD
        RenderVoice();
#endif
        if(!speech.Pending||Now<voiceRetry)return;
        bool playing=Playing();
        if(Now<voiceRetry)return;
#if ENGLISH_BUILD
        var line=speech.Next(Now,playing,finishInvitation:true);
#else
        var line=speech.Next(Now,playing);
#endif
        if(line==null)return;
        try {
#if TEST_BUILD
            if(recoveryTest&&!faultVoice){
                faultVoice=true;
                throw new InvalidOperationException("injected voice failure");
            }
#endif
            if(speak(line.Text,line.Role)==0)throw new InvalidOperationException("voice rejected line");
            if(speech.Started(line)&&self)self.talkNotice.Due(null,false);
#if !ENGLISH_BUILD
            lastSpeech=line.Text;lastRole=line.Role;
#endif
            if(voiceFailures>0)Debug.Log("[WA] speech recovered");
            voiceFailures=0;
        }catch(Exception e){
            VoiceFault(e);
            speech.Retry(line);
        }
    }
    public static void Line(LocalizedLine line){
        if(line==null) return;
        try {
            var formatted=displayText?.Invoke(null,new object[]{line});
            lastLine=Plain(formatted is Yarn.Markup.MarkupParseResult result?result.Text:line.Text.Text);
            lastLineRole=Role(line);
            if(probe||test)Debug.Log($"[voice] line={line.TextID} role={lastLineRole}");
            if(lastLine!="") Say(lastLine,lastLineRole,Cue.Dialogue);
        } catch(Exception e){
            Debug.LogWarning("[WA] "+e);
            lastLine=Plain(line.Text.Text);lastLineRole=4;
            Say(lastLine,4,Cue.Dialogue);
        }
    }
    public static Vector2 AddLook(Vector2 delta){
        var k=Keyboard.current;
        if(k==null||(!Application.isFocused&&!probe)) return delta;
        var move=new Vector2((k.lKey.isPressed?1:0)-(k.jKey.isPressed?1:0),
                             (k.iKey.isPressed?1:0)-(k.kKey.isPressed?1:0));
        float speed=k.leftAltKey.isPressed?120:k.rightShiftKey.isPressed?2600:650;
        float elapsed=Time.unscaledDeltaTime;
#if TEST_BUILD
        // The diagnostic uses the same simulated frame for look and motion.
        if(walk&&fixedFrames)elapsed=Time.captureDeltaTime;
#endif
        if(self&&self.usingController&&!self.usingHand&&self.CanSteer()){
            move=self.toolMotion!=Vector2.zero?self.toolMotion:new Vector2(Mathf.Cos(Time.time*14),Mathf.Sin(Time.time*14));
            if(self.toolMotion!=Vector2.zero)speed=2600;
        }
        return delta+move.normalized*speed*Mathf.Min(elapsed,.05f);
    }
    string menu="",focus="",pending="";
    float nextUI,announceAt,started;
    GameObject selected;
    DialogueRunner dialogue;
    void Advance(){
        if(!dialogue)dialogue=FindFirstObjectByType<DialogueRunner>();
        if(!dialogue||!dialogue.IsDialogueRunning)return;
        dialogue.RequestNextLine();
    }
    static string Label(Selectable item){
        var texts=item.GetComponentsInChildren<TMP_Text>().Where(t=>t.isActiveAndEnabled).Select(t=>Plain(t.text)).Where(t=>t!="").Distinct();
        string label=string.Join(". ",texts);
        if(item is OptionItem){
            var options=Controls().OfType<OptionItem>().ToArray();
            int index=Array.IndexOf(options,item);
            if(index>=0)return $"Ответ {index+1} из {options.Length}. {label}";
        }
        if(item.name.StartsWith("DeleteSlot"))return "Удалить сохранение из слота "+item.name.Substring(10)+", кнопка. Откроется подтверждение";
        if(item.name=="Quit"&&item.GetComponentInParent<MenuPause>())return "Вернуться к выбору сохранения, кнопка";
        if(item.name=="Unstick")return "Освободить кобольда, если застряли, кнопка";
        if(item.name=="YesDelete")return $"Удалить сохранение из слота {SaveManager.GetCurrentSaveSlot()} без возможности восстановления, кнопка";
        if(item.name.StartsWith("LoadSlot"))label=Regex.Replace(label,@"(\d+)\s*/\s*14\b","пройдено смен: $1 из 15");
        if(item.name=="Back"&&self&&self.menu=="Menu_Options"&&SaveAvailable())
            return label+", кнопка. Несохранённые изменения будут отменены";
        if(item is Toggle option&&option.GetComponentInParent<TMP_Dropdown>() is TMP_Dropdown list){
            int index=option.transform.GetSiblingIndex();
            return $"{label}, вариант {index} из {list.options.Count}"+(option.isOn?", выбран":"");
        }
        if(item is Slider or Toggle or TMP_Dropdown){
            var row=item.transform.parent;
            if(item is Toggle&&row&&row.name=="Switch")row=row.parent;
            var title=row?row.GetComponentsInChildren<TMP_Text>().FirstOrDefault(t=>t.name=="Label"):null;
            if(title)label=Plain(title.text);
        }
        if(item is TMP_Dropdown dropdown)
            return label+", список. "+Plain(dropdown.captionText?dropdown.captionText.text:"")+$", {dropdown.value+1} из {dropdown.options.Count}";
        if(string.IsNullOrWhiteSpace(label)) label=item.name;
        if(item is Slider slide){
            if(label.Contains(". "))label=texts.FirstOrDefault(t=>t.Any(char.IsLetter))??label;
            return label+", "+(slide.minValue==0&&slide.maxValue==1?
                Mathf.RoundToInt(slide.normalizedValue*100)+" процентов":$"{slide.value:0.###}, от {slide.minValue:0.###} до {slide.maxValue:0.###}");
        }
        if(item is Toggle toggle) return label+(toggle.isOn?", включено":", выключено");
        return label+(item is Button?", кнопка":"");
    }
    static bool SaveAvailable()=>Selectable.allSelectablesArray.Any(x=>x&&x.name=="Save"&&x.isActiveAndEnabled&&x.IsInteractable());
    static Selectable[] Controls(){
        if(self&&self.menu=="Menu_Options"){
            var open=FindObjectsByType<TMP_Dropdown>(FindObjectsSortMode.None).FirstOrDefault(d=>d.IsExpanded);
            if(open)return open.GetComponentsInChildren<Toggle>().Where(x=>x.isActiveAndEnabled&&x.IsInteractable())
                .OrderBy(x=>x.transform.GetSiblingIndex()).Cast<Selectable>().ToArray();
        }
        var controls=Selectable.allSelectablesArray.Where(x=>x&&!(x is Scrollbar)&&x.IsInteractable()&&x.isActiveAndEnabled&&
            x.GetComponentsInParent<CanvasGroup>().All(g=>g.alpha>.01f&&g.interactable)).ToArray();
        if(self&&self.menu=="Menu_Options")return controls.OrderBy(x=>x is Button?0:1)
            .ThenBy(x=>x.GetComponentInParent<ScrollRect>() is ScrollRect scroll?
                x.GetComponentsInParent<Transform>().FirstOrDefault(t=>t.parent==scroll.content)?.GetSiblingIndex()??0:x.transform.parent.GetSiblingIndex()).ToArray();
        return controls.OrderByDescending(x=>x.transform.position.y).ThenBy(x=>x.transform.position.x).ToArray();
    }
    static string Title(string m){
        switch(m){
            case "Menu_AdultWarning":return "Предупреждение о возрастном ограничении";
            case "Menu_IntroSettings":return "Начальные настройки";
            case "Menu_Main":return UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="PlayGame"?"Пауза":"Главное меню";
            case "Menu_DeleteSave":return $"Удалить сохранение из слота {SaveManager.GetCurrentSaveSlot()}? Для отмены выберите Назад";
            case "Menu_Gallery":return "Галерея";
            case "Menu_Options":return "Настройки";
            case "Menu_Pause":return "Пауза";
            case "Menu_Loading":return "Загрузка";
            case "Menu_SlotsLoad":return "Сохранения";
            case "Menu_Unpaused":return "";
            default:return m.Replace("Menu_","");
        }
    }
    static string ScreenText()=>string.Join(". ",FindObjectsByType<TMP_Text>(FindObjectsSortMode.None)
        .Where(t=>t.isActiveAndEnabled&&!t.GetComponentInParent<Selectable>()&&t.GetComponentsInParent<CanvasGroup>().All(g=>g.alpha>.01f))
        .OrderByDescending(t=>t.transform.position.y).Select(t=>Plain(t.text)).Where(t=>t.Length>1).Distinct().Take(20));
    void UI(Keyboard k){
        var es=EventSystem.current;
        if(!es) return;
        if(menu=="Menu_Options"&&k!=null&&k.escapeKey.wasPressedThisFrame){
            var list=FindObjectsByType<TMP_Dropdown>(FindObjectsSortMode.None).FirstOrDefault(d=>d.IsExpanded);
            if(list){list.Hide();list.Select();}
        }
        bool tab=k!=null&&k.tabKey.wasPressedThisFrame;
        if(tab){
            var items=Controls();
            if(items.Length>0){
                int i=Array.FindIndex(items,x=>x.gameObject==es.currentSelectedGameObject);
                int n=k.shiftKey.isPressed?(i<0?items.Length-1:i-1):i+1;
                es.SetSelectedGameObject(items[(n+items.Length)%items.Length].gameObject);
            }
        }
        if(!tab&&Now<nextUI) return;
        nextUI=Now+.09f;
        string current=MenuManager.GetCurrentMenuName()??"";
        bool changed=current!=menu;
        menu=current;
        var go=es.currentSelectedGameObject;
        var control=go&&go.activeInHierarchy?go.GetComponent<Selectable>():null;
        string text=control&&control.IsInteractable()?Label(control):"";
        if(changed||go!=selected||text!=focus||tab){
            speech.Forget(Cue.Focus);
            if(changed){speech.Forget(Cue.Guide);pending=Title(menu);}
            if(!changed&&menu=="Menu_Options"&&selected&&selected.name=="Save"&&go&&go.name=="Back"&&!SaveAvailable())
                pending="Настройки сохранены";
            if(changed&&menu.IndexOf("Warning",StringComparison.OrdinalIgnoreCase)>=0) pending+=". "+ScreenText();
            if(tab&&!changed&&menu!="Menu_DeleteSave") pending="";
            focus=text; selected=go;
            announceAt=Now+(changed?.35f:.10f);
            if(test||probe) Debug.Log("[WA] focus "+menu+" "+focus);
        }
        if(announceAt>0&&Now>=announceAt){
            if(control is OptionItem&&Busy()&&lastSpeech==lastLine)return;
            announceAt=0;
            string message=string.Join(". ",new[]{pending,focus}.Where(t=>t!=""));
            pending="";
            if(!welcomed&&menu!=""&&menu!="Menu_Loading"){message=Welcome+message;welcomed=true;}
            if(message!="") Say(message,control is OptionItem?5:6,Cue.Focus);
        }
    }
    void Start(){
        started=Now;
        if(!AccessPreferences.Load(Profile(),out detailMode,out roomLevel))
            Say("Не удалось прочитать настройки звука. Включены подробные подсказки и обычная громкость",0,Cue.Action);
#if TEST_BUILD
        if(test||probe)Debug.Log($"[settings] loaded detail={detailMode} room={roomLevel}");
#endif
        InitWorld();
        UnityEngine.SceneManagement.SceneManager.activeSceneChanged+=(from,to)=>{speech.Reset();announceAt=0;pending="";};
        DragonBarkMachine.barkTransitionFromTo+=PoseChanged;
        WalkNWashSceneState.flagChanged+=StationFlagChanged;
        WalkNWashSceneState.dragonStateChanged+=state=>{
            speech.Forget(Cue.Guide);
            if(state!=WalkNWashSceneState.DragonState.WaitingOnBeingWashed)refusedThisVisit=false;
        };
        PlapperHand.RubEvent+=HandRub;
#if TEST_BUILD
        bool seeded=false;
        if(walk&&!campaign&&(manualTest||itemTest||mountTest||picnicTest||(shiftTest||phoneTest||inventoryTest)&&itemLevel>0))UnityEngine.SceneManagement.SceneManager.sceneLoaded+=(scene,mode)=>{
            if(seeded||scene.name.StartsWith("SexScene")||!FindFirstObjectByType<WalkNWashSceneState>())return;
            seeded=true;
            WalkNWashSceneState.SetLevel(picnicTest?9:mountTest?7:manualTest?1:itemLevel);
        };
#endif
    }
    void LateUpdate(){
        var k=Keyboard.current;
#if TEST_BUILD
        if(fourTest&&walk&&virtualKeys!=null)k=virtualKeys;
#endif
        if(!Application.isFocused&&!test&&!probe){if(press.Active)CancelAssist();if(surface)surface.volume=0;QuietRoom();return;}
        if(surface&&(!MenuManager.actions.Player.enabled||Time.timeScale==0))surface.volume=0;
        UI(k);
        PumpSpeech();
        SceneGuide(k);
        Soundscape(k);
#if TEST_BUILD
        if(test||probe) TestTick(Now-started);
        if(talkTest&&probe)TestTalkAudio();
#endif
        if(FourKeys(k)||k==null||sceneHint!=""&&k.hKey.wasPressedThisFrame) return;
        if(menu!=""&&menu!="Menu_Unpaused"&&(k.hKey.wasPressedThisFrame||k.bKey.wasPressedThisFrame)){
            announceAt=0;
            if(k.hKey.wasPressedThisFrame)Say(Title(menu)+". Таб и Шифт Таб — выбор. Ввод — подтвердить. Би — прочитать экран."+
                (menu=="Menu_Options"?" Стрелки влево и вправо — изменить значение. Ввод — переключить или открыть список. В списке Таб — вариант, ввод — выбрать, Эскейп — закрыть. После изменения выберите Сохранить.":""));
            else{
                string status=menu=="Menu_Options"?(SaveAvailable()?"Есть несохранённые изменения":"Сохранить пока нельзя: нет изменений"):ScreenText();
                var disabled=Selectable.allSelectablesArray.Where(x=>x is Button or Toggle or Slider or TMP_Dropdown&&
                    x.isActiveAndEnabled&&!x.IsInteractable()&&x.GetComponentsInParent<CanvasGroup>().All(g=>g.alpha>.01f))
                    .Select(x=>Label(x)+", недоступно");
                Say(string.Join(". ",new[]{Title(menu),status,focus}.Concat(disabled).Where(s=>s!="")));
            }
            return;
        }
        if(k.hKey.wasPressedThisFrame&&ToolManager.IsValid()&&menu=="Menu_Unpaused"&&ExtraHelp())return;
        if(k.hKey.wasPressedThisFrame&&shipment!=null&&ToolManager.IsValid()){
            Say("Доставка. "+DeliveryReport(NameOf(ToolManager.GetCurrentTool()))+". Точка с запятой — выбрать цель. С ломом удерживайте Ар и поворачивайтесь. Кью — проверить цель. Латинская Е — действие. Пи — прогресс.");
            return;
        }
        if(k.hKey.wasPressedThisFrame&&itemKind=="Повязка"&&ToolManager.IsValid()&&
           NameOf(ToolManager.GetCurrentTool()) is "Аптечка" or "Повязка" or "Свободные руки"){
            Say("Аптечка. Точка с запятой — выбрать аптечку, место для неё или повязку. С повязкой в руках удерживайте Ар и поворачивайтесь. Точка с запятой — выбрать участок. Кью — проверить цель. Латинская Е — действие. Ти — запас. Пи — прогресс.");
            return;
        }
        if(k.hKey.wasPressedThisFrame&&mark?.Item is InteractableJukebox){
            SayMark(". Ар — маяк. Кью — цель. Латинская Е — переключить музыку. Между нажатиями подождите секунду. Струя воды отключает включённый автомат и может отбросить вас.");
            return;
        }
        if(k.hKey.wasPressedThisFrame&&ringing){
            Say("Телефон звонит. Апостроф — выбрать телефон. Удерживайте Ар для маяка. Кью — проверить цель. Когда телефон в прицеле, удерживайте латинскую Е. Точка — следующая реплика, Ви — повтор.");
            return;
        }
        if(k.hKey.wasPressedThisFrame&&ToolManager.IsValid()&&ToolManager.GetCurrentTool()?.GetModel() is ToolModelFootstool){
            Say("Табурет. Удерживайте Ар и поворачивайтесь. Ар и О — поправка. Кью — проверить место. Латинская Е — поставить. Обратная косая черта — маяк к табурету. Пробел — прыжок.");
            return;
        }
        if(k.hKey.wasPressedThisFrame&&ToolManager.IsValid()&&ToolManager.GetCurrentTool()?.GetModel() is ToolModelSprayer){
            Say("Распылитель. Высокий тон — пена. Игрек — поиск пены, вместе с О — поправка. Кью — прогноз струи. Удерживайте ввод и водите струёй клавишами Ай, Джей, Кей, Эл. Во время полива Кью сообщает попадание. Короткий нисходящий звук — пены стало меньше. Пи — прогресс.");
            return;
        }
        if(k.hKey.wasPressedThisFrame&&ToolManager.IsValid()&&ToolManager.GetCurrentTool()?.GetModel() is ToolModelSponge){
            Say("Губка. Шифт и Ти — найти ведро. Латинская Е — смочить. Низкий тон — грязь, средний — чисто, высокий — пена. Кью — проверить, достаёте ли вы. Удерживайте ввод и двигайте губкой клавишами Ай, Джей, Кей, Эл. Короткий восходящий звук — чистота выросла. Ти — вода. Пи — прогресс. Игрек — поиск грязи. Игрек и О — доступность и поправка. Эм — маршрут или прямой маяк.");
            return;
        }
        if(k.hKey.wasPressedThisFrame&&ToolManager.IsValid()&&ToolManager.GetCurrentTool()?.GetModel() is ToolModelBucket){
            Say("Ведро. Удерживайте Ар и поворачивайтесь. Двойной сигнал — под краном. Одиночный — площадка. Ай — выше, Кей — ниже. Ар и О — поправка. Кью — проверить цель. Латинская Е — поставить. Ти — запас воды. Шифт и Ти — найти оставленное ведро.");
            return;
        }
        if(k.hKey.wasPressedThisFrame) Say("Таб — выбор, ввод — подтвердить. Би — прочитать экран. Точка — следующая реплика. Ви — повтор реплики. Икс — остановить речь. Эй, эс, ди, дабл ю — ходьба. Ай, джей, кей, эл — обзор. Пробел — прыжок. Левая квадратная скобка — маяк подъёма на дракона, с правым шифтом — спуск. Правая скобка — проверить опору. Эн — следующий ориентир, с шифтом — предыдущий. Точка с запятой, справа от Эл, — предмет задания или место для него. Ар — удерживать для маяка. Эм — маршрут или прямой маяк. Ар и О — уточнить путь. Эф — препятствия. Кью — цель. И — взаимодействие. Запятая — следующая зона, с шифтом — предыдущая. Удерживайте косую черту для маяка зоны. Коротко нажмите латинскую Е для шлепка. Чтобы погладить голову, удерживайте Е и двигайте рукой. Ввод — применить инструмент. Ти — инструмент. Пи — прогресс. Игрек — поиск грязи или пены. Во время сигнала нажмите О для точного наведения. Джи — звук поверхности. Ю — названия областей. Зет — повтор сообщения.");
        else if(k.xKey.wasPressedThisFrame){announceAt=0; Say("");}
        else if(k.vKey.wasPressedThisFrame&&k.shiftKey.isPressed)RepeatEvent();
        else if(k.vKey.wasPressedThisFrame) Say(lastLine==""?"Реплик пока нет":lastLine,lastLineRole,Cue.Dialogue);
        else if(k.periodKey.wasPressedThisFrame) Advance();
        else if(k.zKey.wasPressedThisFrame) Say(lastSpeech,lastRole);
        else if(k.bKey.wasPressedThisFrame) Say(ScreenText()+". "+focus,6);
        else World(k);
    }
#if TEST_BUILD
    string listed="";
    float since;
    void TestTick(float elapsed){
        if(walk){WalkTick(elapsed);return;}
        if(listed!=menu){listed=menu;since=Now;}
        if(Now-since>1.4f){
            since=Now+100;
            Debug.Log("[WA] controls "+string.Join(" | ",Controls().Select(x=>x.name+"="+Label(x))));
            Debug.Log("[WA] screen "+ScreenText()+" voice="+Busy());
            if(probe){
                string[] ids={"AcceptButton","Accept","LoadSlot1","NewGame","Play","Continue"};
                var button=Controls().OfType<Button>().FirstOrDefault(b=>ids.Contains(b.name));
                if(button) button.onClick.Invoke();
            }
        }
        if(probe) ProbeGame();
        if(elapsed>(test?7:50)) Application.Quit();
    }
    float probeAt;
    bool talked;
    int castNext;
    int sample=-1,phase;
    void ProbeContact(WalkNWashSceneState.DragonDescription d){
        if(!gotProgress||pixels==null||vertices.Count==0||phase>7)return;
        if(sample<0)sample=Array.FindIndex(uv,v=>State(v)==2);
        if(sample<0)return;
        var v=uv[sample];
        var p=surfaceFrame.TransformPoint(vertices[sample]);
        Debug.Log($"[WA] contact phase={phase} state={State(v)} clean={clean:F3} foam={soap:F3}");
        var hit=new FluidRenderingForGames.FluidParticleSystem.ParticleCollision{
            position=p,collider=d.collider,normal=Vector3.forward,stretch=Vector3.up,
            heightStrength=.3f,size=.28f,color=Color.white
        };
        if(phase==0){
            var soapAsset=Resources.FindObjectsOfTypeAll<WalkNWashParticleSystemSoap>().First();
            for(int i=0;i<7;i++)soapAsset.OnFluidCollision(hit);
        }
        if(phase==4)Resources.FindObjectsOfTypeAll<WalkNWashParticleSystemWater>().First().OnFluidCollision(hit);
        phase++;
    }
    void ProbeGame(){
        if(Now<probeAt)return;
        probeAt=Now+.4f;
        var runner=FindFirstObjectByType<DialogueRunner>();
        if(castTest&&lastLine!=""){
            Debug.Log($"[cast] role={lastRole} busy={Busy()}");
            if(Busy())return;
            if(castNext==0){castNext++;Say("Привет! Меня зовут Конрад.",2);return;}
            if(castNext==1){castNext++;Say("Добрый день. Я Александр.",3);return;}
            if(castNext==2){
                castNext++;
                if(runner&&runner.IsDialogueRunning)runner.Stop();
                return;
            }
            if(runner&&runner.IsDialogueRunning)return;
            Debug.Log("[cast] dialogue closed");
            Application.Quit();
            return;
        }
        if(runner&&runner.IsDialogueRunning){
            talked=true;
            if(selected&&focus!="")ExecuteEvents.Execute(selected,new BaseEventData(EventSystem.current),ExecuteEvents.submitHandler);
            else runner.RequestNextLine();
        }
        if(!ToolManager.IsValid()||!FindFirstObjectByType<LookController>())return;
        Time.timeScale=2;
        var pos=LookController.GetLookPosition();
        var tool=ToolManager.GetCurrentTool();
        if(!tool)return;
        if(WalkNWashSceneState.GetDragonState()==WalkNWashSceneState.DragonState.WaitingToBeLetIn)
            FindFirstObjectByType<InteractableDragonWindow>()?.Interact(tool);
        if(talked&&!DialogCommands.IsDialogueRunning&&WalkNWashSceneState.GetDragonState()==WalkNWashSceneState.DragonState.WaitingOnIntroDialogue)
            FindFirstObjectByType<InteractableDismissButton>()?.Interact(tool);
        if(!landmark)Choose(tool,pos,Quaternion.Inverse(LookController.GetLookRotation()));
        Debug.Log($"[WA] game {menu} {NameOf(tool)} {surfaceText} mask={width} progress={gotProgress} {WalkNWashSceneState.GetDragonState()}");
        if(WalkNWashSceneState.TryGetActiveDragon(out var d)&&d.skin){
            var target=d.skin.bounds.center;
            var rot=Quaternion.LookRotation(target-pos);
            nextBake=0;
            Surface(Keyboard.current,target-rot*Vector3.forward*3,rot,tool.GetModel());
            ProbeContact(d);
            Debug.Log($"[WA] aimed {surfaceText} pixels={width} {TaskHint()}");
        }
    }
#endif
    void OnApplicationQuit(){
#if MOVIE_BUILD
        if(lesson)CloseLesson();
#endif
        Say("");
    }
}
