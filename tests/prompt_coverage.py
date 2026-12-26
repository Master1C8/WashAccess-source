"""Exercise real prompt composition against previously captured first-visit inputs."""
from pathlib import Path
import re
import sys
import subprocess
import tempfile

root=Path(__file__).resolve().parents[1]
src='\n'.join((root/name).read_text() for name in ('FourKeys.cs','Conversation.cs'))
constants='\n'.join(re.findall(r'const string (?:KeyGuide|TalkPrompt|WindowPrompt|LineKeys|Welcome|SelectKeys)="[^"]*";',src))
spoken=set()
recorded=set()
strict='--compare' in sys.argv
for filename in sys.argv[1:]:
    if filename=='--compare':continue
    log=Path(filename).read_text()
    if strict:recorded.update(re.findall(r'^\[take\] \d+ spoken \d+ \d+ \d+ (.*)$',log,re.M))
    # Loading can be queued in the preceding menu and start after capture begins.
    spoken.update(re.findall(r'^\[WA\] (Загрузка)$',log.split('[lesson] begin')[0],re.M))
    spoken.update(re.findall(r'^\[take\] \d+ speech (.*)$',log,re.M))
if not spoken:raise ValueError('Pass at least one English capture log')
spoken.update(['Проход не найден. Эф — препятствия. Эм — прямой маяк. Эф — проверить препятствия.', 'Шаг выполнен. Эф три — что дальше.', 'Начальные настройки. Screen Brightness, 0, от -3 до 3',
               'Движение остановилось. Эф — проверить препятствия.', 'Ответ 2 из 3. Continue'])
with tempfile.TemporaryDirectory(dir=root/'obj') as d:
    p=Path(d)
    (p/'Prompts.csproj').write_text('''<Project Sdk="Microsoft.NET.Sdk">
      <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework>
      <DefineConstants>ENGLISH_BUILD</DefineConstants></PropertyGroup>
      <ItemGroup><Compile Include="../../English.cs" /></ItemGroup></Project>''')
    (p/'Program.cs').write_text('''using System;
namespace UnityEngine {
    public static class Debug {
        public static void LogWarning(string text){Console.Error.WriteLine(text);Environment.ExitCode=1;}
    }
}
public sealed partial class WashAccess {
'''+constants+'''
    public static void Main(){
        string text;
        while((text=Console.ReadLine())!=null){
            var result=English(text);
            Console.WriteLine(result);
            if(result.Length==0)throw new Exception("Empty prompt");
        }
    }
}''')
    result=subprocess.run(['dotnet','run','--project',d],input='\n'.join(sorted(spoken)),stdout=subprocess.PIPE,text=True,check=True)
    if strict:
        if not recorded:raise ValueError('Missing recorded speech')
        actual=set(result.stdout.splitlines())
        if '...' in actual or '…' in actual:actual.add('Ryan pauses.')
        if recorded-actual:raise ValueError(sorted(recorded-actual))
        print(len(recorded),'distinct recorded phrases match current prompt formatting')
print(len(spoken),'distinct inputs covered by the English prompt formatter')
