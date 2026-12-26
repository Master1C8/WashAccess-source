using UnityEngine;
using UnityEngine.InputSystem;
using com.gatordragongames.washnwalk.tools;

public sealed partial class WashAccess
{
    InteractablePhone phone;
    float nextPhoneCheck;
    bool ringing;
    bool PhoneGuide(Keyboard k,Tool tool,Vector3 pos,Quaternion rot){
        bool ask=k.quoteKey.wasPressedThisFrame;
        if(!ask&&Now<nextPhoneCheck)return false;
        nextPhoneCheck=Now+.2f;
        if(!phone)phone=FindFirstObjectByType<InteractablePhone>();
        bool active=phone&&phone.isActiveAndEnabled&&(bool)canUse.Invoke(phone,new object[]{tool});
        bool changed=active!=ringing;
        ringing=active;
        if(!active){
            if(landmark&&landmark.GetComponent<InteractablePhone>()){
                landmark=null;route.Clear();turn="";
            }
            if(ask)Say("Телефон не звонит");
            return ask;
        }
        if(ask){
            landmark=phone.transform;markName=Describe(phone);
            Plan(pos);
            Say(markName+". "+Bearing(pos,rot)+". Удерживайте Ар для маяка");
            return true;
        }
        if(changed){
            Say("Звонит телефон у окна. Нажмите апостроф для выбора телефона");
            return true;
        }
        return false;
    }
}
