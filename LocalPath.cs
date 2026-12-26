using System;

// A bounded eight-way search. Every edge (also every shortcut) must pass
// the caller's swept-volume and floor checks in the current scene.
internal sealed class LocalPath
{
    const int Radius=12, Width=2*Radius+1, Count=Width*Width, Start=Count/2;
    readonly int[] parent=new int[Count];
    readonly float[] cost=new float[Count],estimate=new float[Count];
    readonly bool[] closed=new bool[Count];
    static int X(int i)=>i%Width-Radius;
    static int Z(int i)=>i/Width-Radius;
    // A distant landmark can project its 6 m waypoint into an obstacle.
    // Accept a clear cell on either side at the same horizon. Require at
    // least 4.8 m of forward progress and cap lateral travel at 3.6 m.
    internal static bool Horizon(float dx,float dz,float x,float z){
        float along=(x*dx+z*dz)/6f;
        float lateral=(x*dz-z*dx)/6f;
        return along>=4.8f&&System.Math.Abs(lateral)<=3.6f&&x*x+z*z>=5.5f*5.5f;
    }
    internal bool Find(float x,float z,Func<int,int,int,int,bool> clear,
                       Func<int,int,bool> goal,out int stepX,out int stepZ){
        stepX=stepZ=0;
        for(int i=0;i<Count;i++){
            closed[i]=false;
            cost[i]=estimate[i]=float.PositiveInfinity;
        }
        cost[Start]=estimate[Start]=0;
        for(int iteration=0;iteration<Count;iteration++){
            int best=-1;
            float low=float.PositiveInfinity;
            for(int i=0;i<Count;i++)if(!closed[i]&&estimate[i]<low){low=estimate[i];best=i;}
            if(best<0)return false;
            closed[best]=true;
            int a=X(best),b=Z(best);
            if(best!=Start&&goal(a,b)){
                while(best!=Start&&!clear(0,0,X(best),Z(best)))best=parent[best];
                stepX=X(best);stepZ=Z(best);
                return best!=Start;
            }
            for(int dz=-1;dz<=1;dz++)for(int dx=-1;dx<=1;dx++){
                int u=a+dx,v=b+dz;
                if(Math.Abs(u)>Radius||Math.Abs(v)>Radius)continue;
                int next=best+dz*Width+dx;
                float distance=cost[best]+(dx*dz==0?1:1.414214f);
                if(closed[next]||distance>=cost[next]||!clear(a,b,u,v))continue;
                parent[next]=best;
                cost[next]=distance;
                estimate[next]=distance+(float)Math.Sqrt((x-u)*(x-u)+(z-v)*(z-v));
            }
        }
        return false;
    }
}
