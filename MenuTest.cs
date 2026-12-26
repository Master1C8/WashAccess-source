#if TEST_BUILD
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public sealed partial class WashAccess
{
    static readonly bool uiTest=Environment.GetEnvironmentVariable("WASH_UI")=="1";
    string auditMenu;
    float auditAt;
    int auditPhase;
    bool dumped;
    readonly HashSet<Selectable> visitedUI=new HashSet<Selectable>();
    int editStep;
    int pauseStage;
    int saveStage;
    string beforeEdit;
    void DumpControls(){
        Debug.Log($"[ui] {menu} scene={activeScene} focus={focus}");
        foreach(var c in Selectable.allSelectablesArray){
            var path=string.Join("/",c.GetComponentsInParent<Transform>().Take(4).Reverse().Select(t=>t.name));
            Debug.Log($"[control] {c.GetType().Name} {path} enabled={c.IsInteractable()} label={Label(c)}");
            if(c is Slider s)Debug.Log($"[range] {s.minValue} {s.value} {s.maxValue}");
            if(c is Toggle||c is TMP_Dropdown)Debug.Log("[row] "+string.Join("|",(c is Toggle?c.transform.parent.parent:c.transform.parent).GetComponentsInChildren<TMP_Text>().Select(t=>t.name+"="+t.text)));
        }
        Debug.Log("[text] "+ScreenText());
    }
    void MenuTest(List<Key> keys){
        if(auditMenu!=menu){auditMenu=menu;auditAt=Now+.85f;dumped=false;return;}
        if(Now<auditAt)return;
        if(!dumped){DumpControls();dumped=true;}
        auditAt=Now+.32f;
        void Select(string name){
            if(selected&&selected.name==name){keys.Add(Key.Enter);auditAt=Now+.7f;}
            else keys.Add(Key.Tab);
        }
        switch(menu){
            case "Menu_AdultWarning":Select("AcceptButton");break;
            case "Menu_IntroSettings":
                if(!replayEnd&&visitedUI.Count<4){if(selected)visitedUI.Add(selected.GetComponent<Selectable>());keys.Add(Key.Tab);break;}
                Select("Accept");break;
            case "Menu_SlotsLoad" when !replayEnd:Select("LoadSlot3");break;
            case "Menu_Main" when !replayEnd:Debug.Log("[ui] fresh done");Application.Quit();break;
            case "Menu_SlotsLoad":Select(auditPhase==0?"DeleteSlot1":"LoadSlot2");break;
            case "Menu_DeleteSave":
                if(auditPhase==0){keys.Add(Key.Tab);auditPhase++;}else Select("Back");
                break;
            case "Menu_Main" when activeScene=="StartScene":Select(auditPhase<2?"Options":auditPhase==2?"Continue":"Credits");break;
            case "Menu_Options":
                if(activeScene=="PlayGame"){
                    var toggle=selected?selected.GetComponent<Toggle>():null;
                    if(saveStage<2){
                        if(!toggle){keys.Add(Key.Tab);break;}
                        if(saveStage==0)beforeEdit=focus;
                        keys.Add(Key.Enter);saveStage++;break;
                    }
                    if(saveStage==2){
                        if(focus!=beforeEdit||!SaveAvailable()){Debug.Log("[ui] failed restore");Application.Quit();return;}
                        saveStage++;
                    }
                    if(saveStage==3){
                        if(selected&&selected.name=="Save")saveStage++;
                        Select("Save");break;
                    }
                    if(!SaveAvailable()&&selected&&selected.name=="Back")Debug.Log("[ui] saved");
                    pauseStage=2;Select("Back");break;
                }
                if(auditPhase==2){Select("Back");break;}
                var c=selected?selected.GetComponent<Selectable>():null;
                if(editStep==1){
                    Debug.Log("[edit] "+beforeEdit+" -> "+focus);
                    keys.Add(c is Slider?Key.RightArrow:Key.Enter);editStep=2;break;
                }
                if(editStep==3){beforeEdit=focus;Debug.Log("[list] "+focus+" count="+Controls().Length);keys.Add(Key.Tab);editStep++;break;}
                if(editStep==4){Debug.Log("[next] "+focus);if(beforeEdit==focus)Debug.Log("[ui] failed next");keys.Add(Key.LeftShift);keys.Add(Key.Tab);editStep++;break;}
                if(editStep==5){if(beforeEdit!=focus)Debug.Log("[ui] failed previous");keys.Add(beforeEdit.StartsWith("Авто,")?Key.Enter:Key.Escape);editStep=2;auditAt=Now+.55f;break;}
                if(editStep==2){editStep=0;keys.Add(Key.Tab);break;}
                if(c&&visitedUI.Add(c)){
                    if(c is Slider or Toggle){beforeEdit=focus;keys.Add(c is Slider?Key.LeftArrow:Key.Enter);editStep=1;break;}
                    if(c is TMP_Dropdown){keys.Add(Key.Enter);editStep=3;auditAt=Now+.55f;break;}
                }
                if(visitedUI.Count>=20){DumpControls();auditPhase=2;break;}
                keys.Add(Key.Tab);
                break;
            case "Menu_Unpaused" when activeScene=="PlayGame":
                if(pauseStage==3||pauseStage==4){Debug.Log("[ui] resumed "+pauseStage);pauseStage++;}
                keys.Add(Key.Escape);break;
            case "Menu_Main" when activeScene=="PlayGame":
            case "Menu_Pause":
                auditPhase=3;
                if(pauseStage<2)Select("Options");
                else if(pauseStage==2){if(selected&&selected.name=="Resume")pauseStage=3;Select("Resume");}
                else if(pauseStage==4)Select("Unstick");
                else Select("Quit");
                break;
        }
        if(activeScene=="EndScene"){
            if(auditPhase==3){keys.Add(Key.Tab);auditPhase++;return;}
            Debug.Log("[ui] credits");Application.Quit();
        }
    }
}
#endif
