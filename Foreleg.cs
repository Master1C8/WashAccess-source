using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed partial class WashAccess
{
    // A held manual scan has its own subset of the normal surface mask.
    // It never turns, moves, presses Enter or edits the mask.
    readonly List<int> legPixels=new List<int>();
    readonly List<int> otherLegPixels=new List<int>();
    int legMissing=-1,legBest=int.MaxValue,legFoam;
    float legProgress;
    bool foreleg,legDone;
    string legSide;
    void ClearLeg(){
        foreleg=legDone=false;legSide=null;
        legPixels.Clear();otherLegPixels.Clear();
        legMissing=-1;legBest=int.MaxValue;
    }
    Vector3 LegPoint(int id){
        var sample=dirtSamples[id];
        int i=sample.face;
        var a=vertices[indices[i]];
        return surfaceFrame.TransformPoint(a+(vertices[indices[i+1]]-a)*sample.weights.x+(vertices[indices[i+2]]-a)*sample.weights.y);
    }
    void SelectForeleg(Vector3 pos){
        if(dirtSamples.Count==0)MapPixels(false,dirtSamples);
        var hand=bones.Where(t=>t&&(t.name=="hand.l"||t.name=="hand.r"))
            .OrderBy(t=>legMovie?t.position.x:(t.position-pos).sqrMagnitude).FirstOrDefault();
        if(!hand){foreleg=false;return;}
        legSide=hand.name.Substring(4);
        var weights=skin.sharedMesh.boneWeights;
        var limb=bones.Select(b=>b&&!b.name.Contains("toes")&&
            System.Text.RegularExpressions.Regex.IsMatch(b.name,"arm|hand|thumb|middle|ring|pinky")?
            b.name.EndsWith(legSide)?1:b.name.EndsWith(legSide==".l"?".r":".l")?2:0:0).ToArray();
        for(int id=0;id<dirtSamples.Count;id++){
            var s=dirtSamples[id];
            int j=s.weights.x>s.weights.y?1:2;
            if(1-s.weights.x-s.weights.y>Mathf.Max(s.weights.x,s.weights.y))j=0;
            int side=limb[weights[indices[s.face+j]].boneIndex0];
            if(side==1)legPixels.Add(id);
            if(side==2)otherLegPixels.Add(id);
        }
        if(!legMovie)Say(legSide==".l"?"Радар. Левая передняя лапа":"Радар. Правая передняя лапа",0,Cue.Guide);
#if MOVIE_BUILD
        Debug.Log($"[leg] {hand.name} {hand.position} dirty={legPixels.Count} mapped={dirtSamples.Count} opposite={otherLegPixels.Count}");
#endif
    }
    void LegRadar(Vector3 pos,Quaternion aim){
        if(legSide==null)SelectForeleg(pos);
        if(legSide==null)return;
        candidates.Clear();
        var inv=Quaternion.Inverse(aim);
        legMissing=legFoam=0;
        foreach(int id in legPixels){
            var p=Sample(dirtSamples[id].tex);
            if(p.g>20){legFoam++;continue;}
            legMissing++;
            var v=LegPoint(id)-pos;
            var cell=Vector3Int.RoundToInt(v*9);
            var local=inv*v;
            float score=local.magnitude-.77f*local.z+.28f*(1-p.b/255f);
            if(!candidates.TryGetValue(cell,out var old)||old.score>score)candidates[cell]=(local,score);
        }
        float best=1000;
        radarClear=false;
        foreach(var c in candidates.Values){
            var delta=aim*c.local;
            float dist=delta.magnitude;
            bool clear=Physics.Raycast(pos+.1f*delta.normalized,delta.normalized,out var hit,dist+.12f,385)&&Mathf.Abs(hit.distance+.1f-dist)<.105f;
            float score=c.score+(clear?0:8)+(dist>2.01f?4:0);
            if(score>=best)continue;
            best=score;radarPoint=pos+delta;radarClear=clear;radarAim=c.local;radarAt=Now;
        }
        if(radarPoint.HasValue){
            radarAdvice=radarClear?(radarAim.magnitude<=2.01f?"В пределах досягаемости":"Подойдите по маяку"):"Пятно закрыто. Смените сторону";
            Beacon(radarAim);
        }else if(!legDone&&!legMovie){
            legDone=true;
            Say(legPixels.Count==0?"Нет отмеченных пятен на передней лапе":"Все отмеченные пятна на лапе покрыты пеной",0,Cue.Action);
        }
        if(legMissing<legBest){legProgress=Now;legBest=legMissing;}
    }
}
