using System;
using Baiye.EcologyCulture.Presentation;

int count=0;
void Check(bool condition,string message){if(!condition)throw new Exception(message);count++;}
foreach (float density in new[]{4000f,2000f}) {
    float carry=0;
    double input=0,output=0;
    foreach(int kcal in new[]{1,48,1,3257,4683,10,12800,5200}) {
        carry+=kcal/density;
        input+=kcal;
        float kg=CalorieBatch.ReadyKg(carry,density);
        Check(kg>=0 && kg<=carry,"overdraw");
        Check(Math.Abs(kg*density-50*Math.Round(kg*density/50))<.002,"partial calorie batch");
        carry-=kg;output+=kg*density;
        Check(carry*density<50.002 && Math.Abs(input-output-carry*density)<.005,"lost remainder");
    }
    for(int units=1;units<=2000;units++) {
        float kg=units*50f/density;
        Check(CalorieBatch.ReadyKg(kg,density)==kg,"exact batch held");
        Check(CalorieBatch.ReadyKg(MathF.BitDecrement(kg),density)<kg,"rounded up");
    }
    Check(CalorieBatch.ReadyKg(3257f/density,density)==3250f/density,"3257 example");
    Check(CalorieBatch.ReadyKg(4683f/density,density)==4650f/density,"4683 example");
}
var unchanged=SettingsViewModel.Create(false,false,false,true,"绿藻","绿藻","培养中");
Check(!unchanged.ShowAction,"Unchanged healthy culture must not offer destructive replacement");
Check(unchanged.SpeciesEnabled,"A running unchanged culture can draft another species");
var draft=SettingsViewModel.Create(false,false,true,true,"螺旋藻","盐生藻","培养中");
Check(draft.ShowAction&&draft.ActionEnabled,"Draft species change requires an explicit enabled action");
Check(draft.Hint.Contains("螺旋藻")&&draft.Hint.Contains("盐生藻"),"Draft hint must distinguish current biomass from target species");
Check(draft.ActionCaption=="执行换种","Draft selection cannot claim a change has already started");
var inactive=SettingsViewModel.Create(false,true,false,true,"螺旋藻","螺旋藻","已失活");
Check(inactive.ShowAction&&inactive.ActionCaption=="清洗并重新接种","Inactive same-species culture still offers restart");
var switching=SettingsViewModel.Create(true,true,true,true,"螺旋藻","盐生藻","清洗中");
Check(!switching.SpeciesEnabled&&!switching.ShowAction&&!switching.ActionEnabled,"In-progress switch overrides both inactive and draft states");
Check(switching.Status=="清洗中","Actual stage remains visible while switching");
var english=SettingsViewModel.Create(false,false,true,false,"Spirulina","Saline algae","Growing");
Check(english.ActionCaption=="Change culture"&&english.Hint.Contains("Saline algae"),"English view keeps selected target and meaningful action");
Check(SettingsViewModel.Create(false,true,true,false,"Green algae","Spirulina","Inactive").Hint.Contains("Spirulina"),"Restart hint follows selected species, not an assumed base strain");
Check(GrowthViewModel.Position(0,12)==0,"Empty culture cannot show decorative biomass");
int NativeFrame(float percent)=>Math.Min(50,(int)(percent*51+.001f));
Check(NativeFrame(GrowthViewModel.Position(.05,12))>=2,"Real inoculum must select the first visible native frame");
Check(NativeFrame(GrowthViewModel.Position(12,12))==50&&NativeFrame(GrowthViewModel.Position(18,18))==50,"Food and oxygen reach mature art at their actual harvest thresholds");
Check(GrowthViewModel.Position(8,12)>.6&&GrowthViewModel.Position(8,12)<1,"Harvest retains mother biomass rather than clearing the bed");
Check(GrowthViewModel.Position(2,16)<GrowthViewModel.Position(8,16),"Growth follows actual biomass, not elapsed display time");
Check(NativeFrame(GrowthViewModel.Position(100,12))==50&&GrowthViewModel.Position(-1,12)==0,"Visual ratios stay in native meter bounds");
Check(SettingsViewModel.WashRemaining(10.4,true).Contains("20 秒"),"round up remaining wash time");
Check(SettingsViewModel.WashRemaining(31,false).Contains("0 s"),"wash cannot be negative");
Check(SettingsViewModel.Recovery(4,.5,true).Contains("成品 2 kg"),"estimated recovery");
Check(SettingsViewModel.Recovery(4,0,false).Contains("residue 4 kg"),"inactive culture goes to residue");
Console.WriteLine($"PASS {count} presentation state and live-biomass contracts");
