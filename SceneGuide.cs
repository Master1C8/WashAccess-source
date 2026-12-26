using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed partial class WashAccess
{
    string activeScene="",sceneHint="";
    float hintAt,findHoldAt;
    Key continueKey;
    string[] credits;
    int creditIndex;
    static readonly System.Reflection.FieldInfo holdActionField=typeof(HoldToContinue).GetField("holdAction",hidden);

    void SceneGuide(Keyboard keyboard){
        string name=SceneManager.GetActiveScene().name;
        if(name!=activeScene){
            activeScene=name;
            sceneHint=name switch {
                "SexSceneRyanConrad"=>"Сюжетная сцена. Райан и Конрад.",
                "SexScene1"=>"Сюжетная сцена. Райан.",
                "SexScene2"=>"Сюжетная сцена. Александр.",
                "SexScene3"=>"Сюжетная сцена. Конрад.",
                "EndScene"=>"Титры. Таб — следующая строка, Шифт Таб — предыдущая.",
                _=>""
            };
            continueKey=Key.None;
            credits=null;creditIndex=-1;
            findHoldAt=Now;
            hintAt=Now+.8f;
#if TEST_BUILD
            if(walk)Debug.Log("[scene] "+name);
#endif
        }
        if(sceneHint=="")return;
        if(name=="EndScene"&&keyboard!=null&&keyboard.tabKey.wasPressedThisFrame){
            if(credits==null||credits.Length==0)credits=FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None)
                .Where(t=>t.isActiveAndEnabled).OrderByDescending(t=>t.transform.position.y).ThenBy(t=>t.transform.position.x)
                .Select(t=>Plain(t.text)).Where(s=>s!="").ToArray();
            if(credits.Length>0){
                creditIndex=keyboard.shiftKey.isPressed?(creditIndex<=0?credits.Length-1:creditIndex-1):(creditIndex+1)%credits.Length;
                hintAt=0;Say($"Титры, {creditIndex+1} из {credits.Length}. "+credits[creditIndex]);
            }
            return;
        }
        if(name!="EndScene"&&continueKey==Key.None&&Now>=findHoldAt){
            findHoldAt=Now+.5f;
            var hold=FindFirstObjectByType<HoldToContinue>();
#if TEST_BUILD
            if(walk&&replayEnd)Debug.Log("[skip] hold="+hold+" action="+(hold?holdActionField?.GetValue(hold):null));
#endif
            if(hold&&hold.isActiveAndEnabled&&holdActionField?.GetValue(hold) is InputActionReference action&&action.action.enabled){
                var key=action.action.controls.OfType<UnityEngine.InputSystem.Controls.KeyControl>()
                    .FirstOrDefault(c=>c.device==keyboard);
                if(key!=null){
                    continueKey=key.keyCode;
                    sceneHint+=" Чтобы пропустить, удерживайте клавишу "+key.displayName+" одну секунду.";
                    if(hintAt==0)hintAt=Now+.2f;
                }
            }
        }
        if(keyboard!=null&&keyboard.hKey.wasPressedThisFrame||hintAt>0&&Now>=hintAt&&!Busy()){
            hintAt=0;
            Say(sceneHint);
        }
    }
}
