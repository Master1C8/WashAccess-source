using UnityEngine;
using com.gatordragongames.washnwalk.tools;

public sealed partial class WashAccess
{
    InteractableJukebox jukebox;
    float musicReady;
    Collider musicTrigger;
    bool waterRisk;
    float warnAfter;
    void CheckMusicRisk(){
        if(!nozzle||!MusicManager.GetMusicEnabled()){waterRisk=false;return;}
        if(!jukebox)jukebox=FindFirstObjectByType<InteractableJukebox>();
        if(!jukebox||(nozzle.position-jukebox.transform.position).sqrMagnitude>324){waterRisk=false;return;}
        if(!musicTrigger){
            foreach(var trigger in FindObjectsByType<HitboxTrigger>(FindObjectsSortMode.None)){
                if(!trigger.name.StartsWith("jukebox_collider")||!trigger.TryGetComponent<Collider>(out var shape))continue;
                musicTrigger=shape;break;
            }
        }
        if(!musicTrigger)return;
        bool risk=false;
        var start=nozzle.position;
        for(int i=1;i<=18;i++){
            var end=SprayPath(i*.05f);
            var delta=end-start;
            if(musicTrigger.Raycast(new Ray(start,delta.normalized),out _,delta.magnitude)){risk=true;break;}
            if(Physics.Linecast(start,end,385))break;
            start=end;
        }
        if(risk&&!waterRisk&&Now>warnAfter&&!DialogCommands.IsDialogueRunning){
            Say("На пути струи музыкальный автомат. Вас может отбросить");
            warnAfter=Now+4;
        }
        waterRisk=risk;
    }
    static string MusicState()=>MusicManager.GetMusicEnabled()?"Музыка включена":"Музыка выключена";
    public static void MusicChanged(bool sprayed){
        if(!self)return;
        self.musicReady=sprayed?0:Time.time+1;
        self.nearby="";
        Say(sprayed?"Вода попала в автомат. Музыка выключена":MusicState());
#if TEST_BUILD
        if(jukeTest){
            if(sprayed)self.waterOff=true;
            else self.switches++;
        }
#endif
    }
    string MusicAction(){
        if(Time.time<musicReady)return "Кнопка пока недоступна";
        return (MusicManager.GetMusicEnabled()?"Выключить":"Включить")+" музыку. Нажмите E";
    }
    void SelectMusic(Vector3 pos,Quaternion rot){
        if(!jukebox)jukebox=FindFirstObjectByType<InteractableJukebox>();
        if(!jukebox||!jukebox.isActiveAndEnabled){Say("Музыкальный автомат недоступен");return;}
        landmark=jukebox.transform;
        markName="Музыкальный автомат";
        Plan(pos);
        Say(markName+". "+MusicState()+". "+Bearing(pos,rot));
    }
    static string WaterWarning()=>MusicManager.GetMusicEnabled()&&ToolManager.GetCurrentTool()?.GetModel() is ToolModelSprayer?
        ". Осторожно, струя отключит автомат и может отбросить вас":"";
}
