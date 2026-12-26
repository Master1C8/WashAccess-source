using Mono.Cecil;
using Mono.Cecil.Cil;

var source = args[0];
var target = args[1];
var resolver = new DefaultAssemblyResolver();
resolver.AddSearchDirectory(source);
ModuleDefinition Load(string path) => ModuleDefinition.ReadModule(path, new ReaderParameters { AssemblyResolver = resolver });
using var access = Load(Path.Combine(target,"WashAccess.dll"));
using var game = Load(Path.Combine(source,"Assembly-CSharp.dll"));
using var yarn = Load(Path.Combine(source,"YarnSpinner.Unity.dll"));
using var core = Load(Path.Combine(source,"UnityEngine.CoreModule.dll"));
const string decalLibrary="com.naelstrof.skinnedmeshdecals.dll";
using var decals = Load(Path.Combine(source,decalLibrary));
var alive=core.GetType("UnityEngine.Object").Methods.Single(m=>m.Name=="op_Implicit");
// A timed effect can still tick after its scene has been unloaded.
var effect=game.GetType("CumEffectSingleton").Methods.Single(m=>m.Name=="SpawnOrReactivateOn"&&
    m.Parameters[0].ParameterType.FullName=="UnityEngine.Transform");
var effectIL=effect.Body.GetILProcessor();
var effectStart=effect.Body.Instructions.First();
effectIL.InsertBefore(effectStart,effectIL.Create(OpCodes.Ldarg_0));
effectIL.InsertBefore(effectStart,effectIL.Create(OpCodes.Call,game.ImportReference(alive)));
effectIL.InsertBefore(effectStart,effectIL.Create(OpCodes.Brtrue,effectStart));
effectIL.InsertBefore(effectStart,effectIL.Create(OpCodes.Ldnull));
effectIL.InsertBefore(effectStart,effectIL.Create(OpCodes.Ret));
void Inject(ModuleDefinition module, string type, string method, string hook, bool argument = false) {
    var destination = module.GetType(type).Methods.Single(x=>x.Name==method);
    var callback = access.GetType("WashAccess").Methods.Single(x=>x.Name==hook);
    var il = destination.Body.GetILProcessor();
    var first = destination.Body.Instructions.First();
    if(argument) il.InsertBefore(first, il.Create(OpCodes.Ldarg_1));
    il.InsertBefore(first, il.Create(OpCodes.Call, module.ImportReference(callback)));
}
Inject(game,"MenuManager","RegisterMenu","Install");
Inject(game,"WalkNWashSceneState","ConsumeDialogue","TalkConsumed");
// Both animation handlers reach the material lookup only after a successful foot raycast.
foreach(var name in new[]{"LocomotionAnimationBridge","WalkNWashStepHandler"}){
    var method=game.GetType(name).Methods.Single(m=>m.Name=="PlayStepSFX");
    var lookup=method.Body.Instructions.Single(i=>i.Operand is MethodReference r&&r.Name=="GetDatabase");
    var groundHit=method.Body.Variables.Single(v=>v.VariableType.FullName=="UnityEngine.RaycastHit");
    var il=method.Body.GetILProcessor();
    il.InsertBefore(lookup,il.Create(OpCodes.Ldloc,groundHit));
    il.InsertBefore(lookup,il.Create(name=="WalkNWashStepHandler"?OpCodes.Ldc_I4_1:OpCodes.Ldc_I4_0));
    il.InsertBefore(lookup,il.Create(OpCodes.Call,game.ImportReference(access.GetType("WashAccess").Methods.Single(m=>m.Name=="GroundContact"))));
}
// Only the placement branch releases the held object.
var equip=game.GetType("InteractableToolEquip").Methods.Single(m=>m.Name=="Interact");
var release=equip.Body.Instructions.Single(i=>i.Operand is MethodReference r&&r.Name=="UnequipTool");
var eil=equip.Body.GetILProcessor();
var socketArg=eil.Create(OpCodes.Ldarg_0);
var toolArg=eil.Create(OpCodes.Ldarg_1);
eil.InsertAfter(release,socketArg);
eil.InsertAfter(socketArg,toolArg);
eil.InsertAfter(toolArg,eil.Create(OpCodes.Call,game.ImportReference(access.GetType("WashAccess").Methods.Single(m=>m.Name=="PlacedObject"))));
foreach(var method in game.GetType("InteractableJukebox").Methods.Where(m=>m.Name=="Interact"||m.Name=="Sprayed")){
    var change=method.Body.Instructions.Single(i=>i.Operand is MethodReference r&&r.Name=="SetMusicEnabled");
    var il=method.Body.GetILProcessor();
    var reason=il.Create(method.Name=="Sprayed"?OpCodes.Ldc_I4_1:OpCodes.Ldc_I4_0);
    il.InsertAfter(change,reason);
    il.InsertAfter(reason,il.Create(OpCodes.Call,game.ImportReference(access.GetType("WashAccess").Methods.Single(m=>m.Name=="MusicChanged"))));
}
// Standalone narrative scenes have no player controller or tools. Keep the
// cursor and face cleanup, skipping only calls whose receiver is absent.
var complete=game.GetType("DialogCommands").Methods.Single(m=>m.Name=="OnDialogueComplete");
var dialogIL=complete.Body.GetILProcessor();
foreach(var call in complete.Body.Instructions.Where(i=>i.Operand is MethodReference m &&
        (m.Name=="set_HasCutscene"||m.Name=="EnableInteraction")).ToArray()){
    var argsStart=((MethodReference)call.Operand).Name=="set_HasCutscene"?call.Previous:call;
    dialogIL.InsertBefore(argsStart,dialogIL.Create(OpCodes.Dup));
    dialogIL.InsertBefore(argsStart,dialogIL.Create(OpCodes.Call,game.ImportReference(alive)));
    dialogIL.InsertBefore(argsStart,dialogIL.Create(OpCodes.Brtrue,argsStart));
    dialogIL.InsertBefore(argsStart,dialogIL.Create(OpCodes.Pop));
    dialogIL.InsertBefore(argsStart,dialogIL.Create(OpCodes.Br,call.Next));
}
// A queued decal may outlive its renderer across scene loads. Consume it
// normally, but return false when Unity has already destroyed its target.
var command=decals.GetType("SkinnedMeshDecals.DecalCommand");
var apply=command.Methods.Single(m=>m.Name=="TryApply");
var decalIL=apply.Body.GetILProcessor();
var afterInvalidation=apply.Body.Instructions.Single(i=>i.OpCode==OpCodes.Stfld&&
    i.Operand is FieldReference f&&f.Name=="valid").Next;
decalIL.InsertBefore(afterInvalidation,decalIL.Create(OpCodes.Ldarg_0));
decalIL.InsertBefore(afterInvalidation,decalIL.Create(OpCodes.Ldfld,command.Fields.Single(f=>f.Name=="decalableRenderer")));
decalIL.InsertBefore(afterInvalidation,decalIL.Create(OpCodes.Call,decals.ImportReference(alive)));
decalIL.InsertBefore(afterInvalidation,decalIL.Create(OpCodes.Brtrue,afterInvalidation));
decalIL.InsertBefore(afterInvalidation,decalIL.Create(OpCodes.Ldc_I4_0));
decalIL.InsertBefore(afterInvalidation,decalIL.Create(OpCodes.Ret));
// After the last visitor, currentLevel equals the level count. Let the
// scene use its own spawn point instead of indexing a nonexistent level.
var flow = game.GetType("LevelFlow");
var spawn = flow.Methods.Single(m=>m.Name=="GetPlayerSpawnTransformName");
var spawnIL = spawn.Body.GetILProcessor();
var firstSpawn = spawn.Body.Instructions.First();
spawnIL.InsertBefore(firstSpawn,spawnIL.Create(OpCodes.Ldarg_1));
spawnIL.InsertBefore(firstSpawn,spawnIL.Create(OpCodes.Ldarg_0));
spawnIL.InsertBefore(firstSpawn,spawnIL.Create(OpCodes.Call,flow.Methods.Single(m=>m.Name=="GetLevelCount")));
spawnIL.InsertBefore(firstSpawn,spawnIL.Create(OpCodes.Bne_Un,firstSpawn));
spawnIL.InsertBefore(firstSpawn,spawnIL.Create(OpCodes.Ldnull));
spawnIL.InsertBefore(firstSpawn,spawnIL.Create(OpCodes.Ret));
// Some Ryan hitboxes have no assigned interactable. Water also invokes Hit,
// which otherwise dereferences the missing field before checking the hit type.
var plap = game.GetType("HitboxPlapInteractable");
var hit = plap.Methods.Single(m=>m.Name=="Hit");
var hitIL = hit.Body.GetILProcessor();
var startHit = hit.Body.Instructions.First();
hitIL.InsertBefore(startHit,hitIL.Create(OpCodes.Ldarg_0));
hitIL.InsertBefore(startHit,hitIL.Create(OpCodes.Ldfld,plap.Fields.Single(f=>f.Name=="interactable")));
hitIL.InsertBefore(startHit,hitIL.Create(OpCodes.Brtrue,startHit));
hitIL.InsertBefore(startHit,hitIL.Create(OpCodes.Ret));
// OnEnable may run before SettingsManager.Awake. Bind the two intro sliders
// once, on their first visible frame, after all Awake calls have completed.
game.GetType("IntroSettingsSlider").Methods.Single(m=>m.Name=="OnEnable").Name="Start";
Inject(yarn,"Yarn.Unity.DialogueRunner","RunLocalisedLine","Line",true);
// Preserve the original controller, including posture, interaction and cutscene gates.
var playerUpdate=game.GetType("PlayerController").Methods.Single(m=>m.Name=="Update");
var controls=playerUpdate.Body.GetILProcessor();
var motion=playerUpdate.Body.Instructions.Single(i=>i.Operand is MethodReference r&&r.Name=="ReadValue");
var look=playerUpdate.Body.Instructions.First(i=>i.Operand is MethodReference r&&r.Name=="set_LookInput");
Instruction Assist(string name)=>controls.Create(OpCodes.Call,game.ImportReference(access.GetType("WashAccess").Methods.Single(m=>m.Name==name)));
controls.InsertAfter(motion,Assist("AssistMove"));
controls.InsertBefore(look,Assist("AssistLook"));
var posture=playerUpdate.Body.Instructions.Single(i=>i.Operand is MethodReference r&&r.Name=="ComputePosture");
controls.InsertAfter(posture,Assist("AssistPosture"));
// Only diagnostic builds define this callback. Stop after the game's own save,
// before NextLevel starts any follow-up scene or spawns another visitor.
if(access.GetType("WashAccess").Methods.Any(m=>m.Name=="StopAfterRyan")){
    var next=game.GetType("WalkNWashSceneState").Methods.Single(m=>m.Name=="NextLevel");
    var save=next.Body.Instructions.Single(i=>i.Operand is MethodReference r&&r.Name=="Save"&&r.DeclaringType.Name=="Flags");
    var after=save.Next;
    var finish=next.Body.GetILProcessor();
    finish.InsertBefore(after,finish.Create(OpCodes.Call,game.ImportReference(access.GetType("WashAccess").Methods.Single(m=>m.Name=="StopAfterRyan"))));
    finish.InsertBefore(after,finish.Create(OpCodes.Brfalse,after));
    finish.InsertBefore(after,finish.Create(OpCodes.Ret));
}
var delta = game.GetType("MenuManager").Methods.Single(m=>m.Name=="GetMouseDelta");
var processor = delta.Body.GetILProcessor();
var ret = delta.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ret);
processor.InsertBefore(ret,processor.Create(OpCodes.Call,game.ImportReference(access.GetType("WashAccess").Methods.Single(m=>m.Name=="AddLook"))));
// Keep mod and test saves separate even if Unity reuses an old macOS preferences path.
var file = game.GetType("FileManager").Methods.Single(m=>m.Name=="GetFullSandboxDirectory");
var path = file.Body.Instructions.Single(i=>i.Operand is MethodReference r && r.Name=="get_persistentDataPath");
path.Operand = game.ImportReference(access.GetType("WashAccess").Methods.Single(m=>m.Name=="Profile"));
game.Write(Path.Combine(target,"Assembly-CSharp.dll"));
yarn.Write(Path.Combine(target,"YarnSpinner.Unity.dll"));
decals.Write(Path.Combine(target,decalLibrary));
