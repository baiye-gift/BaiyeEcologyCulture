using HarmonyLib;
using KMod;
using UnityEngine;

namespace Baiye.EcologyCulture.Presentation
{
    public sealed class PresentationMod : UserMod2
    {
        public override void OnLoad(Harmony harmony)
        {
            base.OnLoad(harmony);
            Debug.Log("[BaiyeEcologyCulture] F presentation 0.1.13 loaded; compatible plant encyclopedia selector.");
        }
    }

    [HarmonyPatch(typeof(CultureSettingsSideScreen),"Build")]
    internal static class BuildSettings
    {
        private static bool Prefix(CultureSettingsSideScreen __instance)
        {
            var view=__instance.gameObject.AddOrGet<CultureSettingsPresenter>();
            return !view.TryBuild(__instance);
        }
    }
    [HarmonyPatch(typeof(CultureSettingsSideScreen),"RefreshView")]
    internal static class RefreshSettings
    {
        private static bool Prefix(CultureSettingsSideScreen __instance,CultureProcess ___process)
        {
            var view=__instance.GetComponent<CultureSettingsPresenter>();
            if(view==null||!view.Ready)return true;
            view.Refresh(___process);return false;
        }
    }
    [HarmonyPatch(typeof(CultureSettingsSideScreen),"CloseDropdowns")]
    internal static class CloseSettings
    {
        private static void Prefix(CultureSettingsSideScreen __instance)
        { __instance.GetComponent<CultureSettingsPresenter>()?.CloseDropdowns(); }
    }
    [HarmonyPatch(typeof(CultureSettingsSideScreen),"ClearTarget")]
    internal static class ClearSettings
    {
        private static void Postfix(CultureSettingsSideScreen __instance)
        { __instance.GetComponent<CultureSettingsPresenter>()?.Refresh(null); }
    }
    [HarmonyPatch(typeof(CultureVisuals),"Sim200ms")]
    internal static class TintCultureFlow
    {
        private static readonly KAnimHashedString[] Flow={"flow0","flow1","bubble0","bubble1","bubble2","bubble3"};
        private static readonly Color32 Green=new Color32(255,255,255,255),Blue=new Color32(174,255,255,255),Olive=new Color32(255,235,166,255);
        private static readonly KAnimHashedString Warning="warning";
        private static void Postfix(CultureProcess ___process,KBatchedAnimController ___anim,MeterController ___cells)
        {
            if(___process==null||___anim==null)return;
            var marks=___process.gameObject.AddOrGet<InstrumentMarks>();
            var species=___process.State.Species;
            bool selected=___process.GetComponent<KSelectable>()?.IsSelected==true;
            int severity=___process.State.Health>=.8?0:___process.State.Health>.1?1:2;
            if(marks.Begin((int)species*10+severity+(selected?100:0))){
                var mint=new Color(.72f,1f,.83f);
                if(selected){
                    if(species==CultureSpecies.Green){
                        marks.Draw(mint,.043f,-1.72f,2.29f,-1.72f,2.49f,-1.84f,2.60f);
                        marks.Draw(mint,.043f,-1.72f,2.45f,-1.60f,2.56f);
                    }else if(species==CultureSpecies.Spirulina)
                        marks.Draw(mint,.043f,-1.84f,2.31f,-1.61f,2.39f,-1.84f,2.50f,-1.61f,2.59f);
                    else marks.Draw(mint,.043f,-1.72f,2.31f,-1.85f,2.45f,-1.72f,2.59f,-1.59f,2.45f,-1.72f,2.31f);
                }
                if(severity!=0){
                    var alert=severity==2?new Color(1,.37f,.2f):new Color(1,.79f,.23f);
                    marks.Draw(alert,.048f,-1.88f,2.71f,-1.73f,2.98f,-1.58f,2.71f,-1.88f,2.71f);
                    if(severity==2)marks.Draw(alert,.05f,-1.9f,2.68f,-1.56f,2.98f);
                }
            }
            var color=___process.State.Species==CultureSpecies.Spirulina?Blue:___process.State.Species==CultureSpecies.Saline?Olive:Green;
            ___cells?.SetPositionPercent(GrowthViewModel.Position(___process.State.LiveKg,CultureModel.Threshold(___process.State.Policy)));
            ___cells?.SetSymbolTint("meter_cells",color);
            // Clear cyan circulation is water, not a second algae concentration.
            foreach(var symbol in Flow)___anim.SetSymbolTint(symbol,Color.white);
            ___anim.SetSymbolTint(Warning,___process.State.Health>=.8?new Color32(164,220,113,255):___process.State.Health>.1?new Color32(255,175,60,255):new Color32(255,83,48,255));
        }
    }
}
