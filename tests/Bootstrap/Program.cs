using System;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;

if(args.Length!=2)throw new Exception("Expected project root and game Managed path");
string root=Path.GetFullPath(args[0]),managed=Path.GetFullPath(args[1]);
string output=Path.Combine(root,"dist/BaiyeEcologyCulture");
AppDomain.CurrentDomain.AssemblyResolve+=(sender,e)=>{
    string file=new AssemblyName(e.Name).Name+".dll";
    foreach(string dir in new[]{managed,output}){string path=Path.Combine(dir,file);if(File.Exists(path))return Assembly.LoadFrom(path);}
    return null;
};
var original=Assembly.LoadFrom(Path.Combine(output,"BaiyeEcologyCulture.dll"));
var presentation=Assembly.LoadFrom(Path.Combine(output,"BaiyeEcologyCulture.Presentation.dll"));
int n=0;void Check(bool value,string message){if(!value)throw new Exception(message);n++;}
Assembly.LoadFrom(Path.Combine(managed,"Assembly-CSharp.dll"));
// Exercise the shipped assembly, including both inlined limiting and accounting paths.
Type Gameplay(string name) => original.GetType("Baiye.EcologyCulture."+name,true);
var model=Gameplay("CultureModel");
dynamic state=Activator.CreateInstance(Gameplay("CultureState"));
state.LiveKg=12d;
state.Stage=(dynamic)Enum.Parse(Gameplay("CultureStage"),"Grow");
state.Policy=(dynamic)Enum.Parse(Gameplay("CulturePolicy"),"Oxygen");
dynamic input=Activator.CreateInstance(Gameplay("CultureInput"));
input.Organic=input.ProductRoom=input.Water=input.OxygenRoom=20d;
input.Fertilizer=0d;
dynamic Step() => model.GetMethod("Step").Invoke(null,new object[]{state,input,.2,true});
void Near(double x,double y) => Check(Math.Abs(x-y)<1e-8,$"{x} != {y}");
var basic=Step();
Near(basic.Oxygen,0);
Check(basic.LiveAdded>0,"No baseline growth");
input.CO2=.0002;
var bonus=Step();
Near(bonus.PhotoGain,.01);
Near(bonus.Oxygen,.01);
Near(bonus.CO2,.0002);
Near(bonus.Water-basic.Water,.0196);
Near(bonus.Organic-basic.Organic,.001);
Near(bonus.Residue-basic.Residue,.0008);
Near(bonus.Inputs,bonus.Outputs);
input.CO2=1d;
input.Water=basic.Water+.0098;
Near(Step().Oxygen,.005);
input.Water=20d;
input.OxygenRoom=.003;
Near(Step().Oxygen,.003);
input.OxygenRoom=0d;
Near(Step().LiveAdded,basic.LiveAdded);
input.OxygenRoom=20d;
input.SaltWater=20d;
input.Water=0d;
var brine=Step();
Near(brine.Inputs,brine.Outputs);
Near(brine.Salt,brine.SaltWater*.07);
Near(brine.Oxygen,brine.CO2*50);
Check(Gameplay("CultureProcess").GetField("averageOxygen",BindingFlags.Instance|BindingFlags.NonPublic)?.FieldType==typeof(double),"Missing rate field");
var recipe=presentation.GetType("Baiye.EcologyCulture.Presentation.PhotoRecipe",true);
foreach(bool zh in new[]{true,false}){
    var guide=string.Join("\n",(string[])Gameplay("CultureCodex").GetMethod("Sections").Invoke(null,new object[]{zh}));
    Check(guide.Contains("1.96 kg")&&guide.Contains("20 g")&&!guide.Contains("1.437333"),"Guide recipe mismatch");
    var panel=(string)AccessTools.Method(recipe,"Summary").Invoke(null,new object[]{.1,zh});
    Check(panel.Contains("2 g/s")&&panel.Contains("196 g/s")&&panel.Contains("100 g/s")&&panel.Contains(zh?"1 名复制人":"1 dupe"),"Panel values");
}
string Rate(double v) => (string)AccessTools.Method(recipe,"Rate").Invoke(null,new object[]{v});
Check(Rate(0)=="0 g/s" && Rate(1)=="1 kg/s" && Rate(.000002)=="2 mg/s" && Rate(1e-10).StartsWith("＜"),"Rate precision");
Console.WriteLine("PASS packaged photosynthesis, resource limits, brine, bilingual guide and panel");
var species = original.GetType("Baiye.EcologyCulture.CultureSpeciesPages", true);
var target = (MethodInfo)AccessTools.Method(species,"TargetMethod").Invoke(null,null);
var result = AccessTools.Method(species,"Postfix").GetParameters().Single();
Check(target != null && target.ReturnType == result.ParameterType && target.GetParameters().Length == 0,
    "Incompatible species encyclopedia target");
Console.WriteLine("Plant encyclopedia -> " + target.DeclaringType.FullName + "." + target.Name);
var gameplay = original.GetTypes().Where(t=>t.GetCustomAttributes<HarmonyPatch>().Any()).ToArray();
Check(gameplay.Length == 14, "Unexpected gameplay patch count");
foreach (var type in gameplay.Where(t=>t!=species)){
    var info = type.GetCustomAttributes<HarmonyPatch>().First().info;
    Check(AccessTools.Method(info.declaringType,info.methodName,info.argumentTypes)!=null,"Missing gameplay patch: "+type.Name);
}
Check(presentation.GetTypes().Count(t=>t.BaseType?.FullName=="KMod.UserMod2")==1,"Exactly one UserMod2 per presentation assembly");
var bindings=presentation.GetTypes().Select(t=>(Type:t,Patch:t.GetCustomAttributes<HarmonyPatch>().FirstOrDefault())).Where(p=>p.Patch!=null).ToArray();
Check(bindings.Length==7,"Five UI and two harvest patches");
var outputMethods=bindings.Where(x=>x.Patch.info.declaringType.FullName=="Baiye.EcologyCulture.CultureOutput").Select(x=>x.Patch.info.methodName).OrderBy(x=>x);
Check(outputMethods.SequenceEqual(new[]{"Drop","Due"}),"Unexpected harvest hooks");
foreach(var binding in bindings){
    var info=binding.Patch.info;var method=AccessTools.Method(info.declaringType,info.methodName);
    Check(method!=null,"Missing native patch target: "+info.methodName);
    Check(method.DeclaringType.FullName is "Baiye.EcologyCulture.CultureSettingsSideScreen" or "Baiye.EcologyCulture.CultureVisuals" or "Baiye.EcologyCulture.CultureOutput","Unexpected patch scope");
    var callback=binding.Type.GetMethods(BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).Single(m=>m.Name is "Prefix" or "Postfix");
    foreach(var parameter in callback.GetParameters()){
        if(method.DeclaringType.Name=="CultureOutput"){
            if(parameter.Name=="__result") Check(parameter.ParameterType==method.ReturnType.MakeByRefType(),"Output return mismatch");
            else Check(method.GetParameters().Any(p=>p.Name==parameter.Name && p.ParameterType==parameter.ParameterType),"Output argument mismatch");
        }
        if(parameter.Name.StartsWith("___")){
            var field=AccessTools.Field(method.DeclaringType,parameter.Name.Substring(3));
            Check(field!=null&&field.FieldType==parameter.ParameterType,"Harmony field injection mismatch: "+parameter.Name);
        }else if(parameter.Name=="__instance")Check(parameter.ParameterType==method.DeclaringType,"Harmony instance type mismatch");
    }
}
if (Environment.GetEnvironmentVariable("BAIYE_HARVEST_SMOKE")=="1") {
    AppContext.SetData("MonoMod.DMDType","cecil");
    // ONI Harmony serializes its own in-memory patch table in this isolated test process.
    AppContext.SetSwitch("System.Runtime.Serialization.EnableUnsafeBinaryFormatterSerialization",true);
    var host = new Harmony("Baiye.EcologyCulture.HarvestSmoke");
    try {
        foreach (var b in bindings.Where(x=>x.Patch.info.declaringType.Name=="CultureOutput"))
            host.CreateClassProcessor(b.Type).Patch();
        Check(host.GetPatchedMethods().Count()==2,"Harvest patches not installed");
        foreach(var type in gameplay.Where(t=>t.Name is "CultureWaterFilter" or "CultureIntakeFrame" or "SugarCommit" or "SugarCapacity"))
            host.CreateClassProcessor(type).Patch();
        Check(host.GetPatchedMethods().Count()==6,"intake and sugar guards not installed");
        var ready = presentation.GetType("Baiye.EcologyCulture.Presentation.CalorieBatch",true).GetMethod("ReadyKg",BindingFlags.Static|BindingFlags.NonPublic);
        foreach(float density in new[]{4000f,2000f})
            Check((float)ready.Invoke(null,new object[]{3257f/density,density})==3250f/density,"packaged food batch");
        Console.WriteLine("PASS managed harvest Harmony patches and packaged portion calculations");
    } finally {host.UnpatchAll(host.Id);}
}
Console.WriteLine($"PASS {n} native-assembly target/field/bootstrap metadata contracts; runtime patching and UI require the game host");
