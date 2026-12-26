// Releasing a tap finishes its one step. Releasing a hold stops even mid-step.
internal sealed class AssistPress
{
    internal const float HoldSeconds=.45f;
    float start;
    bool released;
    internal bool Active {get;private set;}
    internal bool Chaining {get;private set;}
    internal void Begin(float now){
        start=now;released=Chaining=false;Active=true;
    }
    internal bool Update(float now,bool down,bool overrideInput){
        if(!Active)return false;
        if(overrideInput)return Active=false;
        if(!released&&now-start>=HoldSeconds)Chaining=true;
        if(!down)released=true;
        if(released&&Chaining)return Active=false;
        return true;
    }
    internal bool CanContinue=>Active&&Chaining&&!released;
    internal void Stop(){Active=Chaining=false;}
}
