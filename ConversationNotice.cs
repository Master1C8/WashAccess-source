internal sealed class ConversationNotice
{
    string announced;
    internal bool Due(string current,bool busy){
        if(current==null){announced=null;return false;}
        if(busy||announced==current)return false;
        announced=current;
        return true;
    }
}
