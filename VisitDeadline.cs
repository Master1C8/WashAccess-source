#if TEST_BUILD
// Bounded test phases. Completing manual work must leave time for the game
// to animate the departure, write its save and return to the next visitor.
internal sealed class VisitDeadline
{
    float limit;
    int phase;
    internal void Reset(){limit=0;phase=0;}
    internal bool Expired(float elapsed,float budget,int milestone){
        if(limit==0)limit=budget;
        if(milestone>phase&&elapsed<=limit){
            phase=milestone;
            float grace=phase==1?150:90;
            limit=System.Math.Max(limit,elapsed+grace);
        }
        return elapsed>limit;
    }
}
#endif
