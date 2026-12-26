#if TEST_BUILD
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using com.gatordragongames.washnwalk.tools;

// Run only in the disposable bucket walk, after the real 100% -> 90% dip.
// The remaining values are controlled inputs. No progress or save is granted.
public sealed partial class WashAccess
{
    int beaconFrame;
    Landmark retained,lightProbe;
    // Ryan's scene has no light switch. Exercise the stock component on
    // disposable objects, including two distinct switches on one transform.
    void CheckLight(){
        var go=new GameObject("Beacon probe");
        var lamp=new GameObject("Probe light");
        lamp.transform.SetParent(go.transform);
        var other=new GameObject("Other light");
        other.transform.SetParent(go.transform);
        var a=go.AddComponent<InteractableLightToggle>();
        var b=go.AddComponent<InteractableLightToggle>();
        lightTarget.SetValue(a,lamp);
        lightTarget.SetValue(b,other);
        lightProbe=new Landmark(b);
        var first=new Landmark(a);
        string on="Освещение включено. Выключить",off="Освещение выключено. Включить";
        if(lightProbe.Name!=on)throw new Exception("Initial light state: "+lightProbe.Name);
        b.Interact(ToolManager.GetCurrentTool());
        if(lightProbe.Name!=off||first.Name!=on)throw new Exception("Wrong shared-transform target");
        b.enabled=false;
        if(lightProbe.Active||lightProbe.Name!="")throw new Exception("Disabled target still named");
        b.enabled=true;
        b.Interact(ToolManager.GetCurrentTool());
        if(lightProbe.Name!=on)throw new Exception("Reactivated target not refreshed");
        Destroy(b);
        Debug.Log("[beacon] light fixture on/off/disabled/on");
    }
    bool BeaconTrial(List<Key> keys){
        if(Environment.GetEnvironmentVariable("WASH_BEACON")!="1")return false;
        if(!(mark?.Item is InteractableWetSponge dip)||!dip.bucket||retained!=null&&retained!=mark){
            Debug.LogError("[beacon] FAIL lost selection");Application.Quit();return true;
        }
        var bucket=dip.bucket;
        int n=beaconFrame++;
        if(n==0){
            retained=mark;
            Debug.Log("[beacon] after real dip "+Percent(bucket.fillAmount));
            // The driver supplies the previous turn. Guide resolves the direct
            // approach from the real position, then World handles the key.
            turn="Обход препятствия";keys.Add(Key.R);
        }
        if(n==3||n==12){
            bucket.SetFillAmount(n==3?.50f:.20f);
            Debug.Log("[beacon] before "+markName);
        }
        if(n==5||n==14||n==21||n==27){
            bucket.SetFillAmount(n==5?.30f:n==14?.11f:n==21?0:1);
            Debug.Log("[beacon] R "+Percent(bucket.fillAmount));
            turn="Обход препятствия";keys.Add(Key.R);
        }
        if(n==8||n==17||n==24||n==30){
            Debug.Log("[beacon] O "+Percent(bucket.fillAmount));
            keys.Add(Key.O);
        }
        if(n<33)return true;
        if(n==33){
            bucket.SetFillAmount(.90f);
            CheckLight();
            return true;
        }
        if(n==34){
            if(!lightProbe.Point||lightProbe.Active||lightProbe.Name!="")throw new Exception("Destroyed component retained");
            Destroy(lightProbe.Point.gameObject);
            Debug.Log("[beacon] removed component cannot become a head target");
            return true;
        }
        var objects=FindObjectsByType<Interactable>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        foreach(var group in objects.GroupBy(x=>x.GetType().Name)){
            int active=0;
            foreach(var item in group){
                var check=new Landmark(item);
                if(check.Active){
                    active++;
                    if(check.Name!=Describe(item))throw new Exception("Stale "+group.Key);
                }else if(check.Name!="")throw new Exception("Inactive "+group.Key);
            }
            Debug.Log($"[beacon] {group.Key} active={active}/{group.Count()}");
        }
        if(WalkNWashSceneState.TryGetActiveDragon(out var d)&&d.headTransform&&
           new Landmark(d.headTransform).Name=="Голова дракона")Debug.Log("[beacon] head");
        return false;
    }
}
#endif
