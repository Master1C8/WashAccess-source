internal sealed class ConversationNotice
{
    string announced;
    bool atCompletion;
    internal bool Due(string current,bool busy,bool done=false){
        if(current==null){announced=null;return false;}
        if(busy||announced==current&&(!done||atCompletion))return false;
        atCompletion=done;
        announced=current;
        return true;
    }
}
