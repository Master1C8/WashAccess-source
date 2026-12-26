// ToolModelScreenMovable casts from 10 cm in front of the eye.
internal enum Access { Ready, Distant, Blocked }
internal static class Reach
{
    // Interactable.GetBestInteractable evaluates angle and three-dimensional
    // distance. Hand-operated actions still need their separate contact ray.
    internal static bool InFocusRange(float distance,bool hand)=>!hand&&distance<=3f;
    // Leave 20 cm for motion while turning. The three-metre radius
    // is a sphere, so a high socket requires a closer horizontal approach.
    internal static float StopShort(float vertical){
        return (float)System.Math.Sqrt(System.Math.Max(0,2.8f*2.8f-vertical*vertical));
    }
    internal static Access Classify(bool body,float hit,float sample,bool sponge){
        if(!body||System.Math.Abs(hit+.1f-sample)>=.14f)return Access.Blocked;
        return !sponge||hit<2f?Access.Ready:Access.Distant;
    }
    internal static bool Better(Access candidate,float score,Access current,float best){
        return candidate<current||candidate==current&&score<best;
    }
}
