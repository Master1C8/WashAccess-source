using System;
using UnityEngine;
#if DEMO_BUILD
using UnityEngine.InputSystem;
#endif

public sealed partial class WashAccess
{
#if !DEMO_BUILD
    static readonly bool demo=false,demoCheck=false;
#else
    static readonly bool demo=true,demoCheck=Environment.GetEnvironmentVariable("WASH_DEMO_CHECK")=="1";
    static readonly string[] visionNames={
        "Обычное изображение","Сниженная острота зрения","Туннельное зрение",
        "Потеря центрального зрения","Скотомы","Левосторонняя гемианопсия",
        "Сниженная контрастность","Без зрительной информации"
    };
    static readonly string[] visionNotes={
        "Сравните дальние ориентиры и предметы рядом.",
        "Мелкие детали и надписи сливаются.",
        "Видна только небольшая область в центре.",
        "Рассмотрите края кадра: центр закрыт.",
        "Несколько участков поля зрения выпадают.",
        "Левая половина поля зрения недоступна.",
        "Похожие по яркости предметы труднее различить.",
        "Ориентируйтесь по речи и звуку. Ноль возвращает изображение."
    };
    static readonly Key[] visionKeys={Key.Digit0,Key.Digit3,Key.Digit4,Key.Digit5,Key.Digit6,Key.Digit7,Key.Digit8,Key.Digit9};
    readonly Texture2D[] masks=new Texture2D[8];
    RenderTexture capture,soft;
    bool demoPaused,demoDone,autoVision=true,showHUD=true,showing;
    int vision,maskWidth;
    float nextVision,blackAt,demoElapsed;
    string demoResult="";
    GUIStyle titleStyle,noteStyle;
    void SwitchVision(int index){
        vision=index;
        nextVision=Now+(demoCheck?1.5f:8);
        blackAt=Now+(demoCheck?.3f:2.5f);
        Debug.Log("[demo] view="+index+" "+visionNames[index]);
        if(demoCheck)StartCoroutine(CheckFrame(index));
        if(!DialogCommands.IsDialogueRunning)Say(visionNames[index]);
    }
    int checkedFrames;
    System.Collections.IEnumerator CheckFrame(int index){
        if((checkedFrames&(1<<index))!=0)yield break;
        yield return new WaitForSecondsRealtime(.6f);
        yield return new WaitForEndOfFrame();
        if(vision!=index||menu!="Menu_Unpaused")yield break;
        var frame=ScreenCapture.CaptureScreenshotAsTexture();
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.temporaryCachePath,$"vision-{index}.png"),frame.EncodeToPNG());
        Debug.Log($"[demo] frame {index} {Application.temporaryCachePath}");
        Destroy(frame);checkedFrames|=1<<index;
    }
    void FinishDemo(string message){
        demoDone=true;demoResult=message;autoVision=false;vision=0;showHUD=true;
        Say(message);Debug.Log("[demo] "+message);
        if(demoCheck)Application.Quit();
    }
    bool DemoTick(){
        if(menu=="Menu_AdultWarning"&&!demoCheck)return false;
        if(!showing&&menu=="Menu_Unpaused"&&activeScene=="PlayGame"){
            showing=true;SwitchVision(0);
        }
        if(!showing)return menu!="Menu_Pause";
        if(menu!="Menu_Unpaused"){
            if(virtualKeys!=null)InputSystem.QueueStateEvent(virtualKeys,new UnityEngine.InputSystem.LowLevel.KeyboardState());
            moved=Now;return false;
        }
        foreach(var device in InputSystem.devices){
            if(!(device is Keyboard k)||k==virtualKeys)continue;
            for(int i=0;i<visionKeys.Length;i++)if(k[visionKeys[i]].wasPressedThisFrame){autoVision=false;SwitchVision(i);}
            if(k.minusKey.wasPressedThisFrame){demoPaused=!demoPaused;holdUntil=0;Say(demoPaused?"Автоигра приостановлена":"Автоигра продолжается");}
            if(k.equalsKey.wasPressedThisFrame){autoVision=true;SwitchVision((vision+1)%visionNames.Length);}
            if(k.backspaceKey.wasPressedThisFrame)showHUD=!showHUD;
        }
        if(!demoPaused&&!demoDone){
            demoElapsed+=Time.unscaledDeltaTime;
            if(demoElapsed>420)FinishDemo("Время показа истекло. Перезапустите демонстрацию.");
            else if(autoVision&&Now>=nextVision&&!DialogCommands.IsDialogueRunning)SwitchVision((vision+1)%visionNames.Length);
        }
        return true;
    }
    Texture2D Mask(){
        int w=Mathf.RoundToInt(256f*UnityEngine.Screen.width/UnityEngine.Screen.height);
        if(maskWidth!=w){
            foreach(var t in masks)if(t)Destroy(t);
            Array.Clear(masks,0,masks.Length);maskWidth=w;
        }
        if(masks[vision])return masks[vision];
        var mask=new Texture2D(w,256,TextureFormat.RGBA32,false);
        mask.wrapMode=TextureWrapMode.Clamp;
        var pixels=new Color32[w*256];
        for(int j=0;j<pixels.Length;j++){
            float x=(j%w-w*.5f)/256,y=(j/w-128)/256f;
            float Spot(float dx,float dy,float radius)=>Mathf.SmoothStep(1,0,Mathf.InverseLerp(radius*.68f,radius,Mathf.Sqrt(dx*dx+dy*dy)));
            float opacity=vision switch{
                2=>1-Spot(x,y,.245f),3=>Spot(x,y,.265f),
                4=>Mathf.Max(Spot(x+.19f,y-.11f,.125f),Mathf.Max(Spot(x-.16f,y+.09f,.15f),Spot(x-.36f,y-.21f,.085f))),
                5=>Mathf.SmoothStep(1,0,Mathf.InverseLerp(-.015f,.015f,x)),
                _=>.76f
            };
            byte gray=vision==6?(byte)142:(byte)0;
            pixels[j]=new Color32(gray,gray,gray,(byte)(opacity*255));
        }
        mask.SetPixels32(pixels);mask.Apply(false,true);return masks[vision]=mask;
    }
    void ReleaseCapture(){
        if(capture){capture.Release();Destroy(capture);}
        if(soft){soft.Release();Destroy(soft);}
    }
    void Blur(Rect screen){
        if(!capture||capture.width!=UnityEngine.Screen.width||capture.height!=UnityEngine.Screen.height){
            ReleaseCapture();
            capture=new RenderTexture(UnityEngine.Screen.width,UnityEngine.Screen.height,0);
            soft=new RenderTexture(Mathf.Max(1,UnityEngine.Screen.width/14),Mathf.Max(1,UnityEngine.Screen.height/14),0);
            soft.filterMode=FilterMode.Bilinear;
        }
        var prior=RenderTexture.active;
        try{ScreenCapture.CaptureScreenshotIntoRenderTexture(capture);Graphics.Blit(capture,soft);}
        finally{RenderTexture.active=prior;}
        GUI.DrawTexture(screen,soft);
    }
    void OnGUI(){
        if(!showing||menu!="Menu_Unpaused"||Event.current.type!=EventType.Repaint)return;
        GUI.depth=-10000;
        var screen=new Rect(0,0,UnityEngine.Screen.width,UnityEngine.Screen.height);
        if(vision==7){
            GUI.color=Color.black;
            GUI.DrawTexture(screen,Texture2D.whiteTexture);
            GUI.color=Color.white;
        }
        else if(vision==1)Blur(screen);
        else if(vision!=0)GUI.DrawTexture(screen,Mask());
        if(!showHUD||vision==7&&Now>blackAt)return;
        titleStyle??=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold};
        noteStyle??=new GUIStyle(GUI.skin.label);
        float u=Mathf.Min(UnityEngine.Screen.width/1000f,UnityEngine.Screen.height/560f);
        titleStyle.fontSize=Mathf.RoundToInt(22*u);noteStyle.fontSize=Mathf.RoundToInt(16*u);
        titleStyle.normal.textColor=Color.white;noteStyle.normal.textColor=new Color(.82f,.91f,.96f);
        float top=UnityEngine.Screen.height-111*u;
        GUI.color=new Color(.035f,.06f,.095f,.96f);
        GUI.DrawTexture(new Rect(0,top,UnityEngine.Screen.width,111*u),Texture2D.whiteTexture);
        GUI.color=Color.white;
        void Line(float offset,string text,GUIStyle style)=>GUI.Label(new Rect(22*u,top+offset*u,UnityEngine.Screen.width-44*u,32*u),text,style);
        string status=demoDone?"Конец показа":demoPaused?"Автоигра остановлена":autoVision?"Автопоказ":"Ручной выбор";
        Line(5,visionNames[vision]+"    ·    "+status,titleStyle);
        Line(40,demoDone?demoResult:"Условная симуляция. "+visionNotes[vision],noteStyle);
        Line(72,"0  Оригинал     3–9  Фильтр     =  Автопоказ     −  Пауза автоигры     Backspace  Скрыть подсказки",noteStyle);
    }
#endif
}
