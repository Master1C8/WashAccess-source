using System;

// Follow slow chest movement relative to the animated character root.
// Gross pose changes and walking must not become loud breaths.
internal sealed class BreathMotion
{
    float previous,velocity,weight,quiet=1;
    bool tracking;
    internal float Weight=>weight;
    // Align cycles with the looping animation, including short idle clips.
    internal static float Phase(float normalized,float length,float pitch){
        float cycles=length*pitch/4.4f;
        float perLoop=cycles>=1?(float)Math.Round(cycles):1f/(float)Math.Round(1/cycles);
        float time=normalized*perLoop;
        return time-(float)Math.Floor(time);
    }
    internal void Reset(){tracking=false;velocity=weight=0;quiet=1;}
    internal void Follow(float height,float dt,bool stationary,ref float inhale,ref float exhale){
        float slope=tracking&&dt>0?(height-previous)/dt:0;
        previous=height;tracking=true;
        if(!stationary||dt>.35f||Math.Abs(slope)>.32f){
            velocity=0;quiet=1;
        }else{
            velocity+=(slope-velocity)*Math.Min(1,dt*7);
            quiet=Math.Abs(velocity)>.002f?0:quiet+dt;
        }
        weight=Math.Max(0,Math.Min(1,weight+(quiet<.35f&&stationary?dt*3:-dt*3)));
        float strength=Math.Min(1,Math.Abs(velocity)*38);
        inhale+=weight*((velocity>0?strength:0)-inhale);
        exhale+=weight*((velocity<0?strength:0)-exhale);
    }
}

internal static class Acoustics
{
    internal static int DelaySamples(float direct,float reflected,int rate){
        return (int)Math.Round(Math.Max(0,reflected-direct)*rate/343f);
    }
    internal static float GateCutoff(float openness)=>900+15100*openness;
    internal static float RainGain(float openness)=>.37f+.63f*openness;
}
