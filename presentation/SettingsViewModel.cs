namespace Baiye.EcologyCulture.Presentation
{
    public sealed class SettingsViewState
    {
        public bool ShowAction,ActionEnabled,SpeciesEnabled;
        public string ActionCaption,Hint,Status;
    }
    public static class SettingsViewModel
    {
        public static string WashRemaining(double elapsed,bool zh)
        {
            int seconds=(int)System.Math.Ceiling(System.Math.Max(0,30-System.Math.Max(0,elapsed)-1e-7));
            return zh?$"循环清洗 · 剩余 {seconds} 秒":$"Washing · {seconds} s remaining";
        }
        public static string Recovery(double mass,double edibleRatio,bool zh)
        {
            double total=System.Math.Max(0,mass);
            double edible=total*System.Math.Min(1,System.Math.Max(0,edibleRatio));
            return zh?$"旧株 {BaiyeUnits.Mass(total)} · 预计成品 {BaiyeUnits.Mass(edible)}，残渣 {BaiyeUnits.Mass(total-edible)}\n不留样 · 清洗 30 秒（仓内需 600 g 水）\n接种需要水和菌泥或污染土"
                :$"Old culture {BaiyeUnits.Mass(total)} · est. food {BaiyeUnits.Mass(edible)}, residue {BaiyeUnits.Mass(total-edible)}\nNo sample retained · 30 s wash (600 g stored water)\nInoculation requires water and slime or polluted dirt";
        }
        public static SettingsViewState Create(bool switching,bool inactive,bool needsChange,bool chinese,string current,string target,string stage)
        {
            var state=new SettingsViewState { SpeciesEnabled=!switching,Status=stage,ShowAction=!switching&&(inactive||needsChange),ActionEnabled=!switching };
            state.ActionCaption=inactive?(chinese?"清洗并重新接种":"Clean and restart"):(chinese?"执行换种":"Change culture");
            if(switching)
                state.Hint=chinese?"回收、过滤、清洗与接种按当前阶段自动进行。":"Recovery, filtering, washing and inoculation advance automatically.";
            else if(inactive)
                state.Hint=(chinese?"重新接种：":"Restart with: ")+target+(chinese?"\n回收 → 清洗 → 重新接种":"\nRecover → Wash → Inoculate");
            else if(needsChange)
                state.Hint=(chinese?"待切换：":"Pending: ")+current+" → "+target+(chinese?"\n回收 → 清洗 → 重新接种":"\nRecover → Wash → Inoculate");
            else
                state.Hint=chinese?"策略立即生效；选择其他藻类后可执行换种。":"Strategy applies immediately. Choose another species to prepare a change.";
            return state;
        }
    }
}
