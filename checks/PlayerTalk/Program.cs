using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

const string managed = "WashAccess.app/Contents/Resources/Data/Managed/";
using var mod = ModuleDefinition.ReadModule(managed+"WashAccess.dll");
using var game = ModuleDefinition.ReadModule(managed+"Assembly-CSharp.dll");
var owner = mod.GetType("WashAccess");
var methods = owner.Methods;
if (methods.Any(m => m.Name is "WalkTick" or "TestTick" or "TestTalkAudio"))
    throw new Exception("Test driver in the player bundle");
MethodDefinition Method(TypeDefinition type, string name) =>
    type.Methods.Single(x => x.Name == name);
bool Calls(MethodDefinition from, string type, string name) =>
    from.Body.Instructions.Any(x => x.OpCode.Code is Code.Call or Code.Callvirt &&
        x.Operand is MethodReference target && target.DeclaringType.FullName == type && target.Name == name);
void Require(bool condition, string message) {
    if (!condition) throw new InvalidDataException(message);
}
var prompt = Regex.Match(File.ReadAllText("Conversation.cs"),"const string TalkPrompt\\s*=\\s*\"([^\"]+)\"").Groups[1].Value;
Require(prompt.Length > 0 && (string)owner.Fields.SingleOrDefault(f=>f.Name=="TalkPrompt")?.Constant == prompt,
    "Missing or stale conversation prompt. Run bash build.sh");
var check = Method(owner,"CheckTalk");
var window = (string)owner.Fields.Single(f=>f.Name=="WindowPrompt").Constant;
Require(window.Contains("у окна") && check.Body.Instructions.Any(i=>i.OpCode.Code==Code.Ldstr && (string)i.Operand==window),
    "Missing window invitation");
foreach (var route in new[]{"World","PoseGuide"})
    Require(Calls(Method(owner,route),"WashAccess","TalkStatus"),"Missing status in "+route);
Require(Calls(Method(owner,"World"),"WashAccess","CheckTalk") &&
    Calls(check,"WalkNWashSceneState","HasAvailableDialogue") &&
    Calls(check,"UnityEngine.AudioSource","Play") && Calls(check,"WashAccess","Say") &&
    check.Body.Instructions.Any(i=>i.OpCode.Code==Code.Ldstr && (string)i.Operand==prompt),
    "Missing conversation alert path");
Require(Calls(Method(game.GetType("WalkNWashSceneState"),"ConsumeDialogue"),"WashAccess","TalkConsumed"),
    "Missing dialogue consumption hook");
Require(Calls(Method(owner,"Radar"),"WashAccess","ProbeStain") &&
    Calls(Method(owner,"Radar"),"WashAccess","GuideStain") &&
    Calls(Method(owner,"Guide"),"WashAccess","Detour") &&
    Calls(Method(owner,"FindStep"),"LocalPath","Find"),"Missing accessible approach controls");
Require(Calls(Method(owner,"Start"),"AccessPreferences","Load") &&
    Calls(Method(owner,"PersistAudio"),"AccessPreferences","Save") &&
    Calls(Method(owner,"Soundscape"),"BreathMotion","Follow") &&
    Calls(Method(owner,"Soundscape"),"WashAccess","RoomResponse"),"Missing settings or spatial audio hooks");
foreach(var file in new[]{managed+"WashAccess.dll",managed+"Assembly-CSharp.dll","WashAccess.app/Contents/Frameworks/WashVoice.dylib"})
    Console.Error.WriteLine($"{Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)))} {file}");
Console.Write(prompt);
