using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

bool english=args.SequenceEqual(new[]{"--english"});
var bundle=english?"WashAccess English.app":"WashAccess.app";
var managed=bundle+"/Contents/Resources/Data/Managed/";
using var mod = ModuleDefinition.ReadModule(managed+"WashAccess.dll");
using var game = ModuleDefinition.ReadModule(managed+"Assembly-CSharp.dll");
var owner = mod.GetType("WashAccess");
var methods = owner.Methods;
if (methods.Any(m => m.Name is "WalkTick" or "TestTick" or "TestTalkAudio" or "FourTrial" or "StopAfterRyan" or "BeaconTrial"))
    throw new Exception("Test driver in the player bundle");
MethodDefinition Method(TypeDefinition type, string name) =>
    type.Methods.Single(x => x.Name == name);
bool Calls(MethodDefinition from, string type, string name) =>
    from.Body.Instructions.Any(x => x.OpCode.Code is Code.Call or Code.Callvirt &&
        x.Operand is MethodReference target && target.DeclaringType.FullName == type && target.Name == name);
void Require(bool condition, string message) {
    if (!condition) throw new InvalidDataException(message);
}
foreach(var actor in new[]{"LocomotionAnimationBridge","WalkNWashStepHandler"})
    Require(Calls(Method(game.GetType(actor),"PlayStepSFX"),"WashAccess","GroundContact"),
        "Missing grounded foot contact for "+actor);
if(english){
    Require(Calls(Method(owner,"speak"),"WashAccess","English") &&
        Calls(Method(owner,"PumpSpeech"),"WashAccess","RenderVoice") &&
        Calls(Method(owner,"RenderVoice"),"UnityEngine.AudioSource","Play") &&
        Calls(Method(owner,"RenderVoice"),"WashAccess","englishCopy"),
        "Missing in-game English speech path");
}
var keys=Method(owner,"FourKeys");
Require(Calls(Method(owner,"LateUpdate"),"WashAccess","FourKeys") &&
    Calls(keys,"WashAccess","HelpKeys") && Calls(keys,"WashAccess","Situation") &&
    Calls(keys,"WashAccess","Recommend") && Calls(keys,"WashAccess","AssistTick"),
    "Missing F1–F4 dispatch");
foreach(var number in Enumerable.Range(1,4))
    Require(Calls(keys,"UnityEngine.InputSystem.Keyboard",$"get_f{number}Key"),$"Missing F{number}");
var controller=Method(game.GetType("PlayerController"),"Update");
Require(Calls(controller,"WashAccess","AssistMove") && Calls(controller,"WashAccess","AssistLook") &&
    Calls(controller,"WashAccess","AssistPosture") && !Calls(Method(game.GetType("WalkNWashSceneState"),"NextLevel"),"WashAccess","StopAfterRyan"),
    "Missing assistance in player movement");
foreach(var name in new[]{"Interacter","com.gatordragongames.washnwalk.tools.ToolTest"}){
    var type=game.GetType(name);
    foreach(var method in name=="Interacter"?new[]{"OnAttackStarted"}:
        new[]{"OnPlapStarted","OnPlapCanceled","OnAttackStarted","OnAttackCanceled"}){
        var handler=Method(type,method);
        Require(handler.IsPrivate && handler.Parameters.Count==1 &&
            handler.Parameters[0].ParameterType.FullName=="UnityEngine.InputSystem.InputAction/CallbackContext" &&
            !handler.Body.Instructions.Any(i=>i.OpCode.Code is Code.Ldarg_1 or Code.Ldarga or Code.Ldarga_S ||
                i.Operand is ParameterDefinition),"Input callback contract changed for "+name+"."+method);
    }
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
// Check the installed assemblies in both language builds. A new game
// interaction must have an explicit description before this check can pass.
var mark = owner.NestedTypes.Single(t=>t.Name=="Landmark");
var targets = game.Types.Where(t=>t.BaseType?.FullName=="Interactable" && !t.IsAbstract).ToArray();
var describe = Method(owner,"Describe");
Require(targets.Length>0 && mark.Fields.All(f=>f.FieldType.FullName!="System.String") &&
    Calls(Method(mark,"get_Name"),"WashAccess","Describe") &&
    Calls(Method(owner,"get_markName"),mark.FullName,"get_Name") &&
    Calls(Method(owner,"World"),"WashAccess","SayMark"),"Missing live landmark description");
foreach(var target in targets)
    Require(describe.Body.Instructions.Any(i=>i.OpCode.Code==Code.Isinst &&
        i.Operand is TypeReference type && type.FullName==target.FullName),
        "Missing beacon description for "+target.FullName);
foreach(var selector in new[]{"Choose","ChooseExtra","ChooseItem","ChooseStation","PhoneGuide","SelectMusic","StartStep","AssistTick"})
    Require(Calls(Method(owner,selector),"WashAccess","SelectMark"),"Missing selection binding in "+selector);
foreach(var scanner in new[]{"ScanPlaces","ScanTargets"})
    Require(Calls(Method(owner,scanner),"WashAccess","SayLive"),"Missing live scan in "+scanner);
Require(Calls(Method(mod.GetType("SpeechQueue"),"Next"),"SpeechQueue/Line","Resolve") &&
    (!english||Calls(Method(owner,"RenderVoice"),"SpeechQueue","ReadyToPlay") &&
        Calls(Method(mod.GetType("SpeechQueue"),"ReadyToPlay"),"SpeechQueue/Line","Resolve")),
    "Missing speech refresh");
Console.Error.WriteLine($"Verified live beacon bindings for {targets.Length} interaction types");
foreach(var file in new[]{managed+"WashAccess.dll",managed+"Assembly-CSharp.dll",bundle+"/Contents/Frameworks/WashVoice.dylib"})
    Console.Error.WriteLine($"{Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)))} {file}");
Console.Write(prompt);
