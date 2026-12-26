#if MOVIE_BUILD
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using com.gatordragongames.washnwalk.tools;
#endif
public sealed partial class WashAccess
{
#if !MOVIE_BUILD
    static readonly bool legMovie=false;
#else
    static readonly bool legMovie=System.Environment.GetEnvironmentVariable("WASH_LEG")=="1";
    int legSite;
    float legAt,legLog,legFinish,legNext;
    bool rewet,askedLegAim;
    bool readyToUse,heardDirt,heardScrub;
    float beaconUntil,strokeAt,restUntil;
    string movieTarget="";
    bool ListenToBeacon(string wanted){
        if(!recording)return false;
        if(movieTarget!=wanted){
            movieTarget=wanted;
            MovieEvent("guide",wanted=="Взять: Губка"?"turn":"bucket");
            beaconUntil=Now+4.7f;
        }
        if(Now>=beaconUntil)return false;
        moved=Now;return true;
    }
    static readonly Vector2[] legStops={
        new Vector2(-1.77f,1.13f),new Vector2(-1.65f,.02f),new Vector2(-.13f,-.12f),
        new Vector2(-1.68f,-.1f),new Vector2(-1.55f,2.15f),new Vector2(-.04f,2.35f),new Vector2(-1.58f,1.4f)
    };
    bool LegWash(List<Key> keys,Vector3 pos,Quaternion rot,ToolModelSponge sponge,ref string wanted){
        float fill=(float)water.GetValue(sponge);
        if(legAt==0&&fill<.1f)return false;
        if(legAt==0){legAt=legProgress=Now;MovieEvent("leg","start");}
        if(Now-legAt>190){Debug.Log("[leg] timeout");Application.Quit();return true;}
        if(fill<.09f&&legMissing!=0&&!rewet){
            rewet=true;movieTarget="";heardDirt=false;heardScrub=false;
            MovieEvent("guide","dry");movieWait=Now+3.3f;return true;
        }
        if(rewet&&fill>.9f){rewet=false;legProgress=Now;}
        if(rewet){
            if(pos.x> -1.38f){keys.Add(Key.LeftCtrl);MoveTo(keys,new Vector2(-1.8f-pos.x,0),rot);moved=Now;return true;}
            wanted="Смочить губку";return false;
        }
        moved=Now;
        if(lesson&&!virtualKeys.yKey.isPressed)keys.Add(Key.LeftShift);
        keys.Add(Key.Y);
        if(!heardDirt){heardDirt=true;MovieEvent("guide","locate");restUntil=Now+4.3f;}
        if(lesson&&!askedLegAim&&radarPoint.HasValue&&legPixels.Count>0&&Now>legAt+2.8f&&!Busy()){
            keys.Add(Key.O);askedLegAim=true;restUntil=Now+2;return true;
        }
        if(lesson&&askedLegAim&&!heardScrub&&Now<legAt+12&&Busy())restUntil=Now+.8f;
        if(Now<restUntil){if(heardScrub&&pos.x> -3)keys.Add(Key.LeftCtrl);legProgress=Now;return true;}
        if(lesson&&legMissing>=0&&legPixels.Count>0&&(legMissing==0||legMissing*100<legPixels.Count&&Now-legProgress>18)){
            keys.Clear();lessonContact=true;lessonNext=Now+4;MovieEvent("leg",legMissing==0?"covered":"pass");return true;
        }
        if(legMissing==0&&legPixels.Count>0){
            if(legFinish==0){legFinish=Now;MovieEvent("leg","covered");}
            if(Now-legFinish>9){
                Debug.Log($"[leg] complete {legFoam}/{legPixels.Count}");Application.Quit();return true;
            }
        }else legFinish=0;
        var stop=legFinish>0?new Vector2(-2.28f,1.37f):legStops[legSite];
        var travel=stop-new Vector2(pos.x,pos.z);
        if(travel.magnitude>.35f)MoveTo(keys,travel,rot);
        if(travel.magnitude>.55f&&Now-legProgress<6)legNext=Now+1.4f;
        if(travel.magnitude<1.7f||pos.x> -1.5f)keys.Add(Key.LeftCtrl);
        var target=radarPoint??new Vector3(-.5f,.68f,1.1f);
        var diff=target-pos;
        var off=(Vector2)offset.GetValue(sponge);
        var aim=rot*Quaternion.Euler(-off.y,off.x,0);
        var angles=Quaternion.LookRotation(diff).eulerAngles;
        float yaw=Mathf.DeltaAngle(aim.eulerAngles.y,angles.y);
        float pitch=Mathf.DeltaAngle(aim.eulerAngles.x,angles.x);
        if(Mathf.Abs(yaw)>2)keys.Add(yaw>0?Key.L:Key.J);
        if(Mathf.Abs(pitch)>2)keys.Add(pitch>0?Key.K:Key.I);
        float err=Mathf.Max(Mathf.Abs(yaw),Mathf.Abs(pitch));
        bool use=legFinish==0&&radarPoint.HasValue&&diff.magnitude<2.06f&&err<27&&(travel.magnitude<.55f||radarClear);
        if(use&&!heardScrub){
            heardScrub=true;MovieEvent("guide","scrub");
            keys.Clear();keys.Add(Key.Y);keys.Add(Key.LeftCtrl);
            restUntil=Now+4;return true;
        }
        if(use){
            if(strokeAt==0)strokeAt=Now;
            if(Now-strokeAt>2.45f){
                strokeAt=0;restUntil=Now+.85f;
                keys.Clear();keys.Add(Key.Y);keys.Add(Key.LeftCtrl);return true;
            }
            keys.Add(Key.Enter);
        }else strokeAt=0;
        if(err>(use?6:19))keys.Add(Key.RightShift);
        if(Now>legLog){
            legLog=Now+1;
            Debug.Log($"[leg] t={Now-movieStart:F1} missing={legMissing} site={legSite} water={fill:F2} pos={pos} aim={target} clear={radarClear} err={err:F0} use={use} dt={Time.deltaTime:F3}");
            if(legMissing>0&&legMissing<900)Debug.Log("[remain] "+string.Join(" ",legPixels.Where(id=>Sample(dirtSamples[id].tex).g<=20).GroupBy(id=>Vector3Int.RoundToInt(LegPoint(id)*4)).OrderByDescending(g=>g.Count()).Take(8).Select(g=>$"{g.Key}:{g.Count()}")));
        }
        if(Now-legProgress>2.2f&&Now>legNext&&legFinish==0){
            legSite=(legSite+1)%legStops.Length;legNext=Now+2.5f;
        }
        return true;
    }
#endif
}
