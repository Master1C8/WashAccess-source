using System;
using UnityEngine;
using com.gatordragongames.washnwalk.tools;

public sealed partial class WashAccess
{
    // Keep the selected component, not a description or a component looked
    // up later by transform. More than one interaction can share a transform.
    sealed class Landmark
    {
        internal readonly Interactable Item;
        internal readonly Transform Point;
        internal Landmark(Interactable item){Item=item;Point=item.transform;}
        internal Landmark(Transform head){Point=head;}
        internal bool Active=>Point&&Point.gameObject.activeInHierarchy&&
            (Item is null ? WalkNWashSceneState.TryGetActiveDragon(out var d)&&d.headTransform==Point :
             Item&&Item.isActiveAndEnabled&&(!(Item is InteractableWetSponge dip)||dip.bucket));
        // The jukebox is also a navigation point during its one-second cooldown.
        internal bool Available(Tool tool)=>Active&&
            (Item is null||Item is InteractableJukebox||tool&&Usable(Item,tool));
        internal string Name=>!Active?"":Item is null?"Голова дракона":Describe(Item);
    }
    Landmark mark;
    Transform landmark=>mark?.Point;
    string markName=>mark?.Name??"";

    void SelectMark(Landmark next,Vector3 pos){
        mark=next;
        Plan(pos);
    }
    void SelectMark(Interactable item,Vector3 pos)=>SelectMark(new Landmark(item),pos);

    // Resolve live descriptions again on dispatch. A later selection, including
    // reselecting the same object, invalidates the earlier announcement.
    void SayMark(string suffix,string prefix="",Cue kind=Cue.Request){
        SaySelected(item=>item.Name+suffix,prefix,kind);
    }
    void SaySelected(Func<Landmark,string> describe,string prefix="",Cue kind=Cue.Request){
        var selected=mark;
        if(selected==null)return;
        string Read(){
            if(mark!=selected||!ToolManager.IsValid()||!selected.Available(ToolManager.GetCurrentTool()))return null;
            return prefix+describe(selected);
        }
        SayLive(Read,kind);
    }
    static void SayLive(Func<string> read,Cue kind=Cue.Request){
        string ReadPlain()=>Plain(read());
        string text=ReadPlain();
        if(text!="")Say(text,0,kind,ReadPlain);
    }
    static bool CurrentTool(Tool tool)=>tool&&ToolManager.IsValid()&&ToolManager.GetCurrentTool()==tool;
    void SayFocused(Interactable item,Tool tool,Cue kind){
        var selected=mark;
        string Read(){
            if(!CurrentTool(tool)||!item||!item.isActiveAndEnabled||Interactable.GetCachedInteractable()!=item)return null;
            if(kind==Cue.Hint&&detailMode!=0&&(detailMode!=1||selected!=mark||mark?.Item!=item))return null;
            if(!(item is InteractableJukebox)&&!Usable(item,tool))return null;
            return Target(item,LookController.GetLookPosition(),LookController.GetLookRotation());
        }
        SayLive(Read,kind);
    }
    void SayBearing(Vector3 pos,Quaternion rot,string extra=""){
        SayMark(". "+Bearing(pos,rot)+extra);
    }
}
