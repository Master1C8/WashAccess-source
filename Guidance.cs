using System.Collections.Generic;
using UnityEngine;

public sealed partial class WashAccess
{
    readonly Queue<(Vector3 point,string label)> route=new Queue<(Vector3,string)>();
    bool guided=true;
    string turn="";
    static string AimHint(Vector3 local){
        if(local.sqrMagnitude<.001f)return "Вы у цели";
        float horizontal=Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg;
        float vertical=Mathf.Asin(Mathf.Clamp(local.normalized.y,-1,1))*Mathf.Rad2Deg;
        string message="";
        if(Mathf.Abs(horizontal)>3)message+=(horizontal>0?"Вправо ":"Влево ")+Mathf.RoundToInt(Mathf.Abs(horizontal))+". ";
        if(Mathf.Abs(vertical)>3)message+=(vertical>0?"Вверх ":"Вниз ")+Mathf.RoundToInt(Mathf.Abs(vertical))+". ";
        return (message==""?"Точно по центру. ":message)+$"Расстояние {local.magnitude:F1} м.";
    }
    Vector3 anchor;
    float movingSince;
    bool warned;
    void CheckMotion(Vector3 pos){
        if(MenuManager.actions.Player.Move.ReadValue<Vector2>().sqrMagnitude<.1f||(pos-anchor).sqrMagnitude>.09f){
            anchor=pos;
            movingSince=Now;
            warned=false;
        }else if(!warned&&Now-movingSince>1.1f&&!Busy()){
            Say("Движение остановилось. Эф — проверить препятствия.");
            warned=true;
        }
    }
    void Plan(Vector3 pos){
        walkingPath.until=washPath.until=0;
        route.Clear();
        turn="";
        if(!guided||!landmark)return;
        var end=landmark.position;
        // Landmarks in the first wash room. Keep the direct bearing in other scenes.
        var window=FindFirstObjectByType<InteractableDragonWindow>();
        if(!window||Vector3.Distance(window.transform.position,new Vector3(3.06f,2.22f,-13.49f))>.5f)return;
        void Via(float x,float z,string label){
            route.Enqueue((new Vector3(x,0,z),label));
        }
        if(pos.z>9.45f&&pos.y>2.6f&&end.z<9){
            Via(-5.1f,11.2f,"Спуститесь по лестнице");
            Via(-5.1f,8,"Выход с лестницы");
        }
        bool leftRoom=pos.z< -10.5f&&pos.x< -4;
        if(leftRoom&&end.x> -4){
            Via(-6,-8,"Выход в зал");
        }
        if(landmark==window.transform||landmark.GetComponent<InteractablePhone>()){
            if(leftRoom||pos.z> -10.5f)Via(5,-8,"Проход к окну");
            if(leftRoom||pos.z> -12.5f)Via(5,-13.3f,"У окна");
        }else if(!leftRoom&&pos.z< -10.5f&&end.z>=-10.5f){
            Via(5,-12.6f,"К выходу");
            Via(5,-8,"Выход от окна");
        }
        if(pos.z< -1.8f&&end.x< -8&&end.z>0&&markName=="Взять: Распылитель")
            Via(-6,1,"Обойдите стойку с губкой");
        if(shipment!=null&&!frameOpen&&pos.x>1.7f&&end.x<0&&end.z< -9){
            Via(2.55f,-7.15f,"Обойдите ящик с рамой со стороны мойки");
            Via(-.9f,-7.35f,"К ящику со вставкой");
        }
        if(shipment!=null&&!frameOpen&&pos.x<.6f&&markName=="Вернуть: Лом"){
            Via(-.65f,-7.1f,"Отойдите от ящиков к мойке");
            Via(2.85f,-7.45f,"К месту для лома");
        }
        if((markName.StartsWith("Взять: Табурет")||markName.Contains("Спиннер"))&&end.x>7&&pos.z<0){
            Via(4,-8,"К проходу напротив крана");
            Via(4,5,"Вдоль мойки");
        }
        if(pos.z<0&&landmark.TryGetComponent<InteractableToolEquip>(out var socket)&&
           (placeFlag?.GetValue(socket) as string=="PlacedMountForUse"||socket.name=="InteractableDateFoodBasketGet")){
            float side=pos.x<0?-3.6f:3.6f;
            Via(side,-2,"Обойдите дракона сбоку");
            Via(side,3.6f,"К голове дракона");
        }
        if(landmark.GetComponent<InteractableDismissButton>()){
            if(pos.x> -2.6f)Via(-3.9f,-8.6f,"Перед кнопкой ворот");
        }
    }
    Vector3 Guide(Vector3 pos){
        if(!landmark)return pos;
        // Once an ordinary interaction is in range the player's next action
        // is to face it. The physical rack itself need not be walkable.
        if(landmark.TryGetComponent<Interactable>(out var item)&&
            Reach.InFocusRange((landmark.position-pos).magnitude,item.interactsWithHand)){
            route.Clear();turn="";walkingPath.until=0;
            return landmark.position;
        }
        while(route.Count>0){
            var next=route.Peek();
            var point=next.point;
            point.y=pos.y;
            if(Vector3.Distance(pos,point)>1.05f)return Detour(pos,point,next.label);
            route.Dequeue();
        }
        return Detour(pos,landmark.position,"");
    }
    string Bearing(Vector3 pos,Quaternion rot){
        var diff=Guide(pos)-pos;
        if(turn==BlockedRoute)return turn;
        var local=Quaternion.Inverse(Quaternion.Euler(0,rot.eulerAngles.y,0))*diff;
        return (turn==""?"":turn+". ")+Direction(local);
    }
}
