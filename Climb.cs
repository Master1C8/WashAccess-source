using UnityEngine;
using UnityEngine.InputSystem;
using SkinnedMeshAttachmentSystem;

public sealed partial class WashAccess
{
    static readonly System.Reflection.FieldInfo walkingField=typeof(WalkNWashDragonDescriptor).GetField("walkableAttachments",hidden);
    LocomotionController walker;
    MountableSkinnedAttachments deck;
    SkinnedMeshClusterAttachments footing;
    bool aboard,edgeAlert,atCenter;
    float lastSupport,edgeAt,edgeSpeech,jumpSpeech;
    Vector3 climbPoint;
    int lowPoint=-1;
    bool Support(Vector3 point,out Vector3 where){
        where=point;
        if(!deck||!deck.TryGetComponent<MeshCollider>(out var mesh)||
           !mesh.Raycast(new Ray(point+Vector3.up*.8f,Vector3.down),out var hit,1.5f))return false;
        if(hit.normal.y<walker.SlopeThresholdCosine)return false;
        deck.getSurfaceMotionAt(out var m,hit.point);
        where=hit.point;
        return m.isValid;
    }
    float EdgeDistance(Vector3 direction){
        var point=walker.SurfacePosition;
        for(int step=1;step<=8;step++){
            if(!Support(point+direction*.2f,out point))return step*.2f;
        }
        return 2;
    }
    string FootingReport(Quaternion yaw){
        string Side(Vector3 axis){
            float distance=EdgeDistance(yaw*axis);
            return distance>1.6f?"свободно":$"край через {distance:F1} м";
        }
        return $"Впереди {Side(Vector3.forward)}. Слева {Side(Vector3.left)}. Справа {Side(Vector3.right)}. Сзади {Side(Vector3.back)}.";
    }
    float[] pathCost;
    bool[] visited;
    void SurfaceDistances(int root,int count){
        if(pathCost==null||pathCost.Length!=count){
            pathCost=new float[count];visited=new bool[count];
        }
        for(int i=0;i<count;i++){pathCost[i]=float.PositiveInfinity;visited[i]=false;}
        pathCost[root]=0;
        var anchors=footing.Anchors;
        for(int step=0;step<count;step++){
            int next=-1;
            for(int i=0;i<count;i++)
                if(!visited[i]&&pathCost[i]<float.PositiveInfinity&&(next<0||pathCost[i]<pathCost[next]))next=i;
            if(next<0)break;
            visited[next]=true;
            var p=anchors[next].transform.position;
            for(int i=0;i<count;i++){
                if(visited[i]||footing.Clusters[i].radius<.05f)continue;
                var delta=anchors[i].transform.position-p;
                if(delta.sqrMagnitude>2.7f||Mathf.Abs(delta.y)>1.15f)continue;
                pathCost[i]=Mathf.Min(pathCost[i],pathCost[next]+delta.magnitude);
            }
        }
    }
    bool ClimbTarget(bool reverse){
        var feet=walker.SurfacePosition;
        var anchors=footing.Anchors;
        int low=-1,mid=-1;
        float height=float.MaxValue,closest=float.MaxValue;
        var center=deck.transform.position;
        for(int i=0;i<anchors.Count&&i<footing.Clusters.Count;i++){
            if(footing.Clusters[i].radius<.05f)continue;
            var p=anchors[i].transform.position;
            if(p.y<height){height=p.y;low=i;}
            var delta=p-center;delta.y=0;
            if(delta.sqrMagnitude<closest){closest=delta.sqrMagnitude;mid=i;}
        }
        if(low<0)return false;
        int count=Mathf.Min(anchors.Count,footing.Clusters.Count);
        // A curled tail can put its tip right next to the body, several
        // metres below the back. Follow connected anchors around the bend.
        bool curled=height-center.y<1.2f;
        if(lowPoint<0||lowPoint>=count||anchors[lowPoint].transform.position.y>height+.85f){
            lowPoint=low;
            if(curled){
                SurfaceDistances(mid,count);
                for(int i=0;i<count;i++)
                    if(anchors[i].transform.position.y<=height+.55f&&pathCost[i]<pathCost[lowPoint])lowPoint=i;
            }
        }
        climbPoint=anchors[!aboard||reverse?lowPoint:mid].transform.position;
        if(!aboard)return true;
        // Follow the moving surface in short steps instead of cutting across a bend.
        var goal=climbPoint;
        float best=(goal-feet).sqrMagnitude;
        if(best<1.2f)return true;
        if(curled){
            SurfaceDistances(reverse?lowPoint:mid,count);
            best=float.PositiveInfinity;
        }
        for(int i=0;i<anchors.Count&&i<footing.Clusters.Count;i++){
            if(footing.Clusters[i].radius<.05f)continue;
            var a=anchors[i];
            var p=a.transform.position;
            float d=curled?pathCost[i]:(goal-p).sqrMagnitude;
            if(d>=best||(p-feet).sqrMagnitude>2.7f)continue;
            if(!Support(p,out _))continue;
            climbPoint=p;best=d;
        }
        return true;
    }
    bool ClimbGuide(Keyboard k,Quaternion rot){
        bool guide=k.leftBracketKey.isPressed,report=k.rightBracketKey.wasPressedThisFrame;
        bool ask=report||k.leftBracketKey.wasPressedThisFrame||(guide&&k.oKey.wasPressedThisFrame);
        if(!walker)walker=FindFirstObjectByType<LocomotionController>();
        if(!walker||!WalkNWashSceneState.TryGetActiveDragon(out var d)||!d.collider||!d.barker||
           WalkNWashSceneState.GetDragonState()!=WalkNWashSceneState.DragonState.WaitingOnBeingWashed){
            aboard=edgeAlert=false;deck=null;footing=null;
            if(ask)Say("Подъём доступен во время мойки");
            return false;
        }
        if(!deck||deck.gameObject!=d.collider.gameObject){
            deck=d.collider.GetComponent<MountableSkinnedAttachments>();
            footing=walkingField?.GetValue(d.barker.GetDragonDescriptor()) as SkinnedMeshClusterAttachments;
            lowPoint=-1;aboard=edgeAlert=atCenter=false;
        }
        if(!deck||!footing){if(ask)Say("Нет данных об опоре");return false;}
        var feet=walker.SurfacePosition;
        var yaw=Quaternion.Euler(0,rot.eulerAngles.y,0);
        if(walker.IsGrounded&&walker.HasMount&&walker.ClosestMountPoint.HasValue){
            deck.getSurfaceMotionAt(out var under,feet);
            if(under.isValid&&(under.closest-walker.ClosestMountPoint.Value).sqrMagnitude<.02f){
                lastSupport=Now;
                if(!aboard){aboard=true;edgeSpeech=Now+.45f;Say("Вы на драконе");}
            }
        }
        if(aboard&&Now-lastSupport>.3f&&walker.IsGrounded){
            aboard=edgeAlert=atCenter=false;
            Say("Вы сошли с дракона");
        }
        if(aboard&&walker.IsGrounded&&Now>=edgeAt){
            edgeAt=Now+.09f;
            Vector2 move=MenuManager.actions.Player.Move.ReadValue<Vector2>();
            var dir=yaw*new Vector3(move.x,0,move.y).normalized;
            bool edge=move.sqrMagnitude>.01f&&EdgeDistance(dir)<=.6f;
            if(edge&&!edgeAlert&&Now>=edgeSpeech&&!DialogCommands.IsDialogueRunning){
                Say("Край",0,Cue.Hazard);edgeSpeech=Now+1.1f;edgeAlert=true;
            }
            if(!edge)edgeAlert=false;
        }
        if(!guide&&!report)return false;
        if(!ClimbTarget(k.shiftKey.isPressed)){if(ask)Say("Нет точек опоры");return true;}
        var local=Quaternion.Inverse(yaw)*(climbPoint-feet);
        float rise=local.y;local.y=0;
        bool centered=aboard&&!k.shiftKey.isPressed&&local.magnitude<.45f&&Mathf.Abs(rise)<.4f&&
            Vector3.ProjectOnPlane(feet-deck.transform.position,Vector3.up).magnitude<.75f;
        if(guide&&!centered)Beacon(local);
        if(ask){
            if(aboard&&report)Say("На драконе. "+FootingReport(yaw));
            else if(centered)Say("Центр спины");
            else Say((aboard?(k.shiftKey.isPressed?"К спуску. ":"К центру спины. "):"К нижней точке. ")+
                AimHint(local)+(rise>.4f?$" Выше на {rise:F1} м.":rise<-.4f?$" Ниже на {-rise:F1} м.":""));
        }
        else if(centered&&!atCenter)Say("Центр спины");
        else if(!centered&&walker.IsGrounded&&rise>.4f&&local.magnitude<(aboard?2.8f:1.55f)&&
                Now>jumpSpeech&&Now>edgeSpeech&&!DialogCommands.IsDialogueRunning){
            Say("Прыжок. Пробел");jumpSpeech=Now+3;
        }
        atCenter=centered;
        return true;
    }
}
