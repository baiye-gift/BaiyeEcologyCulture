using Mono.Cecil;
using Mono.Cecil.Cil;

// The presentation package intentionally uses the pinned Steam gameplay binary.
using Baiye.EcologyCulture.Presentation;
if (args.Length != 3 || Path.GetFullPath(args[0]) == Path.GetFullPath(args[1]))
    throw new ArgumentException("Expected baseline, output and presentation DLLs");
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
// The compiler inlined the recipe in both the limiting step and the debit ledger.
var model = module.GetType("Baiye.EcologyCulture.CultureModel");
foreach (var (name, oldValue, value) in new[] {
    ("CarbonPerKg", .98 * 44 / 30, PhotoRecipe.Carbon),
    ("WaterPerKg", .98 * 18 / 30, PhotoRecipe.Water),
    ("OxygenPerKg", .98 * 32 / 30, PhotoRecipe.Oxygen)
}) {
    var field = model.Fields.Single(f => f.Name == name);
    if (!Equals(field.Constant, oldValue)) throw new InvalidDataException(name);
    field.Constant = value;
    foreach (var method in new[]{"StepCore", "GrowthLedger"})
        model.Methods.Single(m => m.Name == method).Body.Instructions
            .Single(i => i.OpCode == OpCodes.Ldc_R8 && Equals(i.Operand, oldValue)).Operand = value;
}
// Limit collection without resizing or discarding the old 5 kg store.
var config = module.GetType("Baiye.EcologyCulture.CultureConfig");
var storage = config.Methods.Single(m=>m.Name==".cctor").Body.Instructions
    .Single(i=>i.OpCode==OpCodes.Ldtoken).Operand as FieldDefinition;
if (storage == null || BitConverter.ToSingle(storage.InitialValue,4)!=5f)
    throw new InvalidDataException("Unexpected CO2 capacity");
var intake = config.Methods.Single(m=>m.Name=="ConfigureBuildingTemplate").Body.Instructions
    .Single(i=>i.OpCode==OpCodes.Stfld && i.Operand is FieldReference f &&
        f.DeclaringType.Name=="ElementConsumer" && f.Name=="consumptionRate").Previous;
if (!Equals(intake.Operand,.25f)) throw new InvalidDataException("Unexpected CO2 intake");
intake.Operand=.004f;
var process=module.GetType("Baiye.EcologyCulture.CultureProcess");
var threshold=process.Methods.Single(m=>m.Name=="UpdateInputs").Body.Instructions
    .Single(i=>Equals(i.Operand,.05) && i.Previous.Operand is MethodReference r &&
        r.Name=="Room" && i.Previous.Previous.OpCode==OpCodes.Ldc_I4_1);
threshold.Operand=5d-.02;
var guide = module.GetType("Baiye.EcologyCulture.CultureCodex").Methods.Single(m => m.Name=="Sections");
foreach (var (prefix, text) in new[]{("基础配方", PhotoRecipe.Chinese), ("Baseline:", PhotoRecipe.English)})
    guide.Body.Instructions.Single(i => i.OpCode == OpCodes.Ldstr && i.Operand is string s &&
        s.StartsWith(prefix, StringComparison.Ordinal) && s.Contains("1.437333")).Operand = text;

// Embed the same pure formatter into the pinned assembly. This avoids a
// dependency cycle between the gameplay and presentation assemblies.
using var ui = AssemblyDefinition.ReadAssembly(args[2], new ReaderParameters { ReadingMode = ReadingMode.Deferred });
var units = ui.MainModule.GetType("BaiyeUnits");
_ = units.Methods.SelectMany(m => m.Body.Instructions).ToArray();
foreach (var method in units.Methods)
{
    method.ReturnType = module.TypeSystem.String;
    method.Parameters.Single().ParameterType = module.TypeSystem.Double;
    foreach (var local in method.Body.Variables)
        local.VariableType = module.ImportReference(local.VariableType);
    foreach (var instruction in method.Body.Instructions)
        if (instruction.Operand is MethodReference call && call.DeclaringType != units)
            instruction.Operand = module.ImportReference(call);
}
ui.MainModule.Types.Remove(units);
units.BaseType = module.TypeSystem.Object;
module.Types.Add(units);
var formatMass = units.Methods.Single(m => m.Name == "Mass");
var formatRate = units.Methods.Single(m => m.Name == "Rate");
foreach (var (name, expected) in new[]{("Progress",3),("Inventory",8),("ProblemDetail",1),("<OnSpawn>b__64_2",3)})
{
    var method = process.Methods.Single(m => m.Name==name);
    var body = method.Body.GetILProcessor();
    int changed = 0;
    foreach (var i in method.Body.Instructions.Where(i=>i.OpCode==OpCodes.Ldstr).ToArray())
    {
        var text = (string)i.Operand;
        if (text=="0.0" && name=="Progress") { i.Operand="0.#"; continue; }
        bool rate = text=="0.0" && name=="<OnSpawn>b__64_2";
        if (text=="0.00" || rate)
        {
            var call=i.Next;
            if (call.Operand is not MethodReference fmt || fmt.Name!="ToString" ||
                fmt.DeclaringType.Name is not ("Single" or "Double"))
                throw new InvalidDataException(name);
            // The existing stack holds a managed ref for value-type ToString.
            bool single=fmt.DeclaringType.Name=="Single";
            i.OpCode=single?OpCodes.Ldind_R4:OpCodes.Ldind_R8;
            i.Operand=null;
            if(single) body.InsertBefore(call,body.Create(OpCodes.Conv_R8));
            if(rate)
            {
                var scale=i.Previous.Previous.Previous.Previous;
                if(!Equals(scale.Operand,1000d)) throw new InvalidDataException("Expected g/s conversion");
                scale.Operand=1d; // Rate takes kg/s
            }
            call.Operand=rate?formatRate:formatMass;
            changed++;
        }
        else if (text.StartsWith(" kg",StringComparison.Ordinal) && text!=" kg · ") i.Operand=text.Substring(3);
        else if (text==" g/s") i.Operand="";
    }
    if(changed!=expected) throw new InvalidDataException(name+" display count: "+changed);
}
foreach (var type in new[]{"CultureCodex","CultureIds","CultureItemCodex","CultureProcess","CultureMod"})
foreach (var method in module.GetType("Baiye.EcologyCulture."+type).Methods.Where(m=>m.HasBody))
foreach (var i in method.Body.Instructions.Where(i=>i.OpCode==OpCodes.Ldstr))
    i.Operand=System.Text.RegularExpressions.Regex.Replace((string)i.Operand,@"(?<![\d.])0\.(25|5|6) kg",
        match=>match.Groups[1].Value switch {"25"=>"250 g","5"=>"500 g",_=>"600 g"});

assembly.Write(args[1], new WriterParameters { DeterministicMvid = true });
