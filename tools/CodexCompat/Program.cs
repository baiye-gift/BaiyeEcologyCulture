using Mono.Cecil;
using Mono.Cecil.Cil;

// The presentation package intentionally uses the pinned Steam gameplay binary.
// Change only the plant-page selector, without recompiling unrelated legacy gameplay.
if (args.Length != 2 || Path.GetFullPath(args[0]) == Path.GetFullPath(args[1]))
    throw new ArgumentException("Expected baseline DLL and separate output DLL");
using var assembly = AssemblyDefinition.ReadAssembly(args[0]);
var module = assembly.MainModule;
var patch = module.GetType("Baiye.EcologyCulture.CultureSpeciesPages");
var attribute = patch.CustomAttributes.Single(a => a.AttributeType.FullName == "HarmonyLib.HarmonyPatch");
if (attribute.ConstructorArguments.Count != 2 ||
    attribute.ConstructorArguments[0].Value.ToString() != "CodexEntryGenerator" ||
    attribute.ConstructorArguments[1].Value.ToString() != "GeneratePlantEntries")
    throw new InvalidDataException("Unexpected species patch in baseline");

var types = module.TypeSystem;
var harmony = attribute.AttributeType.Scope;
var marker = new MethodReference(".ctor", types.Void, attribute.AttributeType) { HasThis = true };
patch.CustomAttributes[patch.CustomAttributes.IndexOf(attribute)] = new CustomAttribute(marker);
var methodInfo = new TypeReference("System.Reflection", "MethodInfo", module, types.CoreLibrary);
var typeArray = new ArrayType(new TypeReference("System", "Type", module, types.CoreLibrary));
var lookup = new MethodReference("Method", methodInfo, new TypeReference("HarmonyLib", "AccessTools", module, harmony));
lookup.Parameters.Add(new ParameterDefinition(types.String));
lookup.Parameters.Add(new ParameterDefinition(typeArray));
lookup.Parameters.Add(new ParameterDefinition(typeArray));
var selector = new MethodDefinition("TargetMethod", MethodAttributes.Private | MethodAttributes.Static, methodInfo);
patch.Methods.Add(selector);
var il = selector.Body.GetILProcessor();
void Resolve(string path)
{
    il.Emit(OpCodes.Ldstr, path);
    il.Emit(OpCodes.Ldnull);
    il.Emit(OpCodes.Ldnull);
    il.Emit(OpCodes.Call, lookup);
}
// AccessTools.Method("type:method") returns null on the older host.
var done = il.Create(OpCodes.Ret);
Resolve("CodexEntryGenerator_Plants:GenerateEntries");
il.Emit(OpCodes.Dup);
il.Emit(OpCodes.Brtrue_S, done);
il.Emit(OpCodes.Pop);
Resolve("CodexEntryGenerator:GeneratePlantEntries");
il.Append(done);
assembly.Write(args[1], new WriterParameters { DeterministicMvid = true });
