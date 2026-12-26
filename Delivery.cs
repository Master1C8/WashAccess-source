using System.Linq;
using UnityEngine;
using com.gatordragongames.washnwalk.tools;
using SceneState=WalkNWashSceneState;

public sealed partial class WashAccess
{
    static readonly System.Reflection.FieldInfo crateOpened=typeof(InteractableCrate).GetField("opened",hidden);
    InteractableCrate[] shipment;
    InteractableCrate frameBox,insertBox;
    bool frameOpen,insertOpen,assembled;
    int OpenCount=>(frameOpen?1:0)+(insertOpen?1:0);
    static bool Opened(InteractableCrate c)=>c&&crateOpened?.GetValue(c) is true;
    string DeliveryHint(string held){
        if(held=="Вставка станка")return frameOpen?"Соедините вставку с рамой":"Верните вставку в ящик и возьмите лом";
        if(held=="Станок")return "Отнесите собранный станок на склад";
        if(held=="Лом")return OpenCount==2?"Верните лом":frameOpen?"Вскройте ящик со вставкой":
            insertOpen?"Вскройте ящик с рамой":"Удерживайте Ар и поворачивайтесь к ящикам";
        if(held!="Свободные руки")return "Сначала освободите руки";
        return assembled?"Возьмите собранный станок":OpenCount==2?"Возьмите вставку из ящика":"Возьмите лом у ворот";
    }
    string DeliveryReport(string held)=>$"Открыто ящиков: {OpenCount} из 2. "+DeliveryHint(held);
    void UpdateDelivery(string held){
        if(!Delivery()){
            if(shipment!=null){
                shipment=null;
                if(SceneState.GetFlag("HasMountFrame")&&SceneState.GetFlag("PlacedMount")){
                    landmark=null;toolName=held;
                    Say("Станок на складе. Доставка завершена");
                }
            }
            return;
        }
        if(shipment==null){
            shipment=FindObjectsByType<InteractableCrate>(FindObjectsSortMode.None)
                .Where(c=>c.name.StartsWith("ShipmentCrateMountFrame")).ToArray();
            frameBox=shipment.FirstOrDefault(c=>!c.name.EndsWith("(1)"));
            insertBox=shipment.FirstOrDefault(c=>c.name.EndsWith("(1)"));
            if(!frameBox||!insertBox){shipment=null;return;}
            frameOpen=Opened(frameBox);insertOpen=Opened(insertBox);
            assembled=SceneState.GetFlag("BuiltMount");
        }
        string message=null;
        if(!frameOpen&&Opened(frameBox)){frameOpen=true;message="Ящик с рамой открыт";}
        if(!insertOpen&&Opened(insertBox)){insertOpen=true;message="Ящик со вставкой открыт";}
        if(!assembled&&SceneState.GetFlag("BuiltMount")){assembled=true;message="Станок собран";}
        if(message==null&&held!=toolName&&toolName!=""){
            message=held switch {
                "Лом"=>"Лом в руках",
                "Вставка станка"=>"Вставка в руках",
                "Станок"=>"Станок в руках",
                "Свободные руки" when toolName=="Лом"=>"Лом возвращён",
                _=>null
            };
        }
        if(message==null)return;
        toolName=held;landmark=null;
        stage=DeliveryReport(held);
        Say(message+". "+stage);
    }
}
