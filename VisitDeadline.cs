#if TEST_BUILD
// Bounded test phases. Completing manual work must leave time for the game
// to animate the departure, write its save and return to the next visitor.
internal sealed class VisitDeadline
{
    internal static bool RyanFrame(int level,bool exited)=>level==0||level==1&&exited;
    float limit;
    int phase;
    internal void Reset(){limit=0;phase=0;}
    // Only measurable improvements buy time. Cap each original phase at
    // twice its budget even if tiny gains keep arriving.
    internal static bool OutOfTime(float elapsed,float budget,float sinceGain){
        return elapsed>budget&&(elapsed>2*budget||sinceGain>105);
    }
    internal bool Expired(float elapsed,float budget,int milestone,float sinceGain=float.PositiveInfinity){
        if(limit==0)limit=budget;
        if(phase==0&&milestone==0)return OutOfTime(elapsed,budget,sinceGain);
        if(milestone>phase&&(elapsed<=limit||phase==0&&!OutOfTime(elapsed,budget,sinceGain))){
            phase=milestone;
            float grace=phase==1?150:90;
            limit=System.Math.Max(limit,elapsed+grace);
        }
        return elapsed>limit;
    }
}
#endif
// Arrival starts a fresh dwell interval. A blocked or oscillating walk
// cannot earn more time by revisiting the same distance.
internal sealed class StationTimer
{
    float closest=float.PositiveInfinity;
    bool arrived;
    internal void Reset(){closest=float.PositiveInfinity;arrived=false;}
    internal bool Advanced(float distance,bool moving){
        if(arrived)return false;
        if(!moving){arrived=true;return true;}
        if(distance>=closest-.25f)return false;
        closest=distance;
        return true;
    }
}
