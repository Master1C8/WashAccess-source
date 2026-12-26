using System;
using System.IO;

// Kept next to the profile, outside all of the game's save slots.
internal static class AccessPreferences
{
    internal const string FileName="washaccess-settings-v1.txt";
    internal static bool Load(string directory,out int detail,out int ambience){
        detail=0;ambience=2;
        try{
            var path=Path.Combine(directory,FileName);
            if(!File.Exists(path))return true;
            var value=File.ReadAllText(path).Trim();
            if(value.Length!=3||value[1]!=' '||value[0]<'0'||value[0]>'2'||value[2]<'0'||value[2]>'3')return false;
            detail=value[0]-'0';ambience=value[2]-'0';
            return true;
        }catch(IOException){return false;}
        catch(UnauthorizedAccessException){return false;}
    }
    internal static bool Save(string directory,int detail,int ambience){
        if(detail<0||detail>2||ambience<0||ambience>3)return false;
        var file=Path.Combine(directory,FileName);
        var staging=file+"."+Guid.NewGuid().ToString("N");
        try{
            Directory.CreateDirectory(directory);
            File.WriteAllText(staging,detail+" "+ambience);
            if(File.Exists(file))File.Replace(staging,file,null);
            else File.Move(staging,file);
            return true;
        }catch(IOException){return false;}
        catch(UnauthorizedAccessException){return false;}
        finally{
            try{if(File.Exists(staging))File.Delete(staging);}
            catch(IOException){}
            catch(UnauthorizedAccessException){}
        }
    }
}
