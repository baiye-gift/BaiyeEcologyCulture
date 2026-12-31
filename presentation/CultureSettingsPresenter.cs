using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Baiye.EcologyCulture.Presentation
{
    // One presenter belongs to one native side-screen instance. No global target
    // or changes to DetailsScreen registration, other buildings, or gameplay.
    public sealed class CultureSettingsPresenter : MonoBehaviour
    {
        private sealed class Option : IListableOption
        {
            public readonly int Value;private readonly string name; public Func<string> Dynamic;
            public Option(int value,string label){Value=value;name=label;}
            public string GetProperName()=>Dynamic?.Invoke()??name;
        }
        private sealed class ButtonView
        { public GameObject Root;public KButton Button;public LocText Label;public ToolTip Tip; }
        private static readonly Color Ink=new Color(.19f,.20f,.24f),Muted=new Color(.37f,.38f,.41f);
        private CultureSettingsSideScreen host;
        private CultureProcess target;
        private GameObject content,viewport;
        private RectTransform contentRect;
        private LayoutElement size;
        private LocText current,status,hint,photo;
        private static readonly System.Reflection.FieldInfo AverageOxygen =
            HarmonyLib.AccessTools.Field(typeof(CultureProcess),"averageOxygen");


        private DropDown policy,species;
        private ButtonView action,connect,cancel;
        private bool confirmPipe;
        private readonly List<DropDown> dropdowns=new List<DropDown>();
        private readonly List<GameObject> popups=new List<GameObject>();
        private readonly List<TextStyleSetting> styles=new List<TextStyleSetting>();
        private bool failed;
        private string lastLayout;
        private int lastScreenHeight;
        private static readonly System.Reflection.FieldInfo BlockField=HarmonyLib.AccessTools.Field(typeof(CultureProcess),"block");
        public bool Ready {get;private set;}
        private static string T(string zh,string en)=>CultureIds.Text(zh,en);

        public bool TryBuild(CultureSettingsSideScreen screen)
        {
            if(Ready)return true;if(failed)return false;host=screen;
            try{Build();Ready=true;return true;}
            catch(Exception error)
            {
                failed=true;CloseDropdowns();DestroyPopups();
                if(viewport!=null)Destroy(viewport);
                Debug.LogWarning("[BaiyeEcologyCulture] Presentation layout unavailable; using original settings. "+error);
                return false;
            }
        }
        private void Build()
        {
            size=host.gameObject.AddOrGet<LayoutElement>();size.ignoreLayout=false;
            size.minWidth=260;size.preferredWidth=280;size.flexibleWidth=0;size.flexibleHeight=0;
            size.minHeight=150;size.preferredHeight=150;
            var scroll=host.gameObject.AddOrGet<ScrollRect>();scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;
            viewport=Node("CulturePresentationViewport",host.gameObject,typeof(Image),typeof(RectMask2D));
            Stretch(viewport.GetComponent<RectTransform>());viewport.GetComponent<Image>().color=new Color(.94f,.94f,.92f,1);
            content=Node("CulturePresentationContent",viewport,typeof(VerticalLayoutGroup),typeof(ContentSizeFitter));
            contentRect=content.GetComponent<RectTransform>();Top(contentRect);
            var layout=content.GetComponent<VerticalLayoutGroup>();Configure(layout);layout.padding=new RectOffset(10,10,9,9);layout.spacing=7;
            content.GetComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport=viewport.GetComponent<RectTransform>();scroll.content=contentRect;host.ContentContainer=content;
            var header=Row(content,25);Label(header,T("当前培养","Current"),76,14);
            current=Label(header,"",-1,14,false,FontStyles.Bold);
            status=Label(content,"",-1,12,true);
            var rule=Node("Divider",content,typeof(Image),typeof(LayoutElement));rule.GetComponent<Image>().color=new Color(.68f,.69f,.70f,.7f);rule.GetComponent<Image>().raycastTarget=false;
            Height(rule,1);
            policy=Selector(T("培养策略","Strategy"),new[]{CulturePolicy.Oxygen,CulturePolicy.Food}.Select(v=>new Option((int)v,CultureProcess.PolicyName(v)){Dynamic=()=>(target==null?CultureProcess.PolicyName(v):target.Strategy(v))+(v==CulturePolicy.Oxygen?" 240 W":" 120 W")}),v=>target.SelectPolicy((CulturePolicy)v));
            species=Selector(T("培养藻类","Species"),Enum.GetValues(typeof(CultureSpecies)).Cast<CultureSpecies>().Select(v=>new Option((int)v,CultureIds.Species(v))),v=>target.SelectSpecies((CultureSpecies)v));
            hint=Label(content,"",-1,12,true);
            action=Button(content,()=>{
                if(!target.State.Switching && (target.NeedsChange || target.Inactive))target.ChangeCulture();
            });
            cancel=Button(content,()=>target.CancelQueue());
            cancel.Label.SetText(T("撤销待执行操作","Cancel pending change"));
            connect=Button(content,()=>{
                if(confirmPipe) {target.AcceptPipe();confirmPipe=false;}
                else confirmPipe=true;
            });
            connect.Tip?.SetSimpleTooltip(T("接入会改变管网流向并停止环境吸气。再次点击确认。","May redirect gas flow and stop ambient intake. Click again to confirm."));
            photo=Label(content,"",-1,13);
        }
        public void Refresh(CultureProcess process)
        {
            if(!Ready)return;if(process!=target){confirmPipe=false;CloseDropdowns();lastLayout=null;host.GetComponent<ScrollRect>().verticalNormalizedPosition=1f;}target=process;if(target==null)return;
            var p=target;bool zh=T("中","en")=="中";
            var model=SettingsViewModel.Create(p.State.Switching,p.Inactive,p.NeedsChange,zh,CultureIds.Species(p.State.Species),CultureIds.Species(p.SelectedSpecies),Stage(p));
            current.SetText(CultureIds.Species(p.State.Species));
            string summary=model.Status+" · "+T("健康 ","Health ")+p.State.Health.ToString("P0")+" · "+BaiyeUnits.Mass(p.State.LiveKg);
            if(BlockField?.GetValue(p) is CultureBlock block && block!=CultureBlock.None)
                summary+="\n"+p.ProblemDetail();
            status.SetText(summary);
            cancel.Root.SetActive(p.Queued);
            connect.Root.SetActive(p.Isolated);
            if(!p.Isolated)confirmPipe=false;
            connect.Label.SetText(confirmPipe?T("确认改变管路流向？","Confirm rerouting?"):T("接入现有气管","Use existing pipe"));
            policy.openButton.isInteractable=!p.State.Switching;
            policy.selectedLabel.SetText(p.Strategy(p.State.Policy)+"  ▼");
            species.selectedLabel.SetText(CultureIds.Species(p.SelectedSpecies)+"  ▼");
            species.openButton.isInteractable=model.SpeciesEnabled;
            if(!model.SpeciesEnabled)species.Close();
            action.Root.SetActive(model.ShowAction);action.Button.isInteractable=model.ActionEnabled;
            action.Label.SetText(model.ActionCaption);
            action.Tip?.SetSimpleTooltip(T("回收真实旧培养物、过滤与 30 秒循环清洗，再接种所选藻类。","Recover actual old biomass, filter and wash for 30 seconds, then inoculate the selected species."));
            string help=p.Queued?T("采收完成后执行排队操作。","Change after pending harvests."):model.Hint;
            if(model.ShowAction){
                double ratio=p.State.Stage==CultureStage.Grow && !p.Inactive
                    ? CultureModel.EdibleFraction(p.State.Species,p.State.Trait)*p.State.Health : 0;
                help=help.Split('\n')[0]+"\n"+SettingsViewModel.Recovery(p.State.LiveKg,ratio,zh);
            } else if(p.State.Switching) {
                help=T("目标株 · ","Target · ")+CultureIds.Species(p.State.TargetSpecies)+"\n"+model.Hint;
            }
            hint.SetText(help);
            double oxygen=(double)AverageOxygen.GetValue(p);
            string detail=p.Dashboard()+"\n"+PhotoRecipe.Summary(oxygen,zh);
            string layout=summary+"|"+help+"|"+model.ShowAction+"|"+detail+"|"+p.Queued+p.Isolated;
            if(layout!=lastLayout)photo.SetText(detail);
            if(host.gameObject.activeInHierarchy && (lastLayout!=layout || lastScreenHeight!=Screen.height)){
                lastLayout=layout;lastScreenHeight=Screen.height;Resize();
            }
        }
        private static string Stage(CultureProcess p)
        {
            if(p.Inactive&&!p.State.Switching)return T("已失活 · 需要重新接种","Inactive · restart required");
            switch(p.State.Stage)
            {
                case CultureStage.Inoculate:return T("接种进度 ","Inoculation ")+Math.Min(1,p.State.LiveKg/2).ToString("P0");
                case CultureStage.Recover:case CultureStage.SaveSample:return T("阶段：回收旧培养物","Stage: recovering old culture");
                case CultureStage.Drain:return T("阶段：仓内过滤","Stage: filtering");
                case CultureStage.Clean:return SettingsViewModel.WashRemaining(p.State.Seconds,T("中","en")=="中");
                default:return p.Standby?T("自动待机","Standby"):T("阶段：培养","Stage: cultivation");
            }
        }
        private DropDown Selector(string label,IEnumerable<Option> options,System.Action<int> selected)
        {
            var row=Row(content,36);Label(row,label,76,14);var view=Button(row,null);
            var d=view.Button.gameObject.AddComponent<DropDown>();dropdowns.Add(d);
            d.openButton=view.Button;d.selectedLabel=view.Label;d.dropdownAlignmentTarget=view.Button.GetComponent<RectTransform>();d.addEmptyRow=false;
            d.targetDropDownContainer=GameScreenManager.Instance.ssOverlayCanvas.gameObject;
            var popup=Node("BaiyeCulturePresentationOptions",d.targetDropDownContainer,typeof(Image),typeof(ScrollRect));popups.Add(popup);popup.SetActive(false);
            var rect=popup.GetComponent<RectTransform>();rect.pivot=new Vector2(0,1);rect.sizeDelta=new Vector2(220,112);
            popup.GetComponent<Image>().color=new Color(.20f,.21f,.27f,1);
            var mask=Node("Viewport",popup,typeof(RectMask2D));Stretch(mask.GetComponent<RectTransform>());
            var list=Node("Content",mask,typeof(VerticalLayoutGroup),typeof(ContentSizeFitter));var cr=list.GetComponent<RectTransform>();Top(cr);
            var layout=list.GetComponent<VerticalLayoutGroup>();Configure(layout);layout.spacing=2;layout.padding=new RectOffset(3,3,3,3);
            list.GetComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            var sr=popup.GetComponent<ScrollRect>();sr.viewport=mask.GetComponent<RectTransform>();sr.content=cr;sr.horizontal=false;sr.vertical=true;sr.movementType=ScrollRect.MovementType.Clamped;
            var entry=Util.KInstantiateUI(host.ButtonTemplate.GetComponentInChildren<KButton>(true).gameObject,popup,false);entry.name="OptionTemplate";entry.SetActive(false);Height(entry,34);
            var entryLayout=entry.AddOrGet<LayoutElement>();entryLayout.minWidth=200;entryLayout.flexibleWidth=1;
            var rowEntry=entry.AddComponent<DropDownEntry>();rowEntry.label=entry.GetComponentInChildren<LocText>(true);rowEntry.button=entry.GetComponent<KButton>();rowEntry.tooltip=entry.GetComponentInChildren<ToolTip>(true);rowEntry.button.ClearOnClick();
            ApplyStyle(rowEntry.label,Color.white,14,FontStyles.Normal,false);rowEntry.label.alignment=TextAlignmentOptions.Left;
            d.rowEntryPrefab=entry;d.contentContainer=cr;d.scrollRect=popup;
            d.Initialize(options,(option,data)=>{if(target==null||option==null)return;selected(((Option)option).Value);Refresh(target);},refreshAction:(r,data)=>{r.tooltip?.SetSimpleTooltip(r.entryData is Option o?o.GetProperName():"");},displaySelectedValueWhenClosed:false);
            return d;
        }
        private ButtonView Button(GameObject parent,System.Action callback)
        {
            var root=Util.KInstantiateUI(host.ButtonTemplate.gameObject,parent,true);Height(root,34);
            var layout=root.AddOrGet<LayoutElement>();layout.minWidth=0;layout.preferredWidth=-1;layout.flexibleWidth=1;
            var view=new ButtonView{Root=root,Button=root.GetComponentInChildren<KButton>(true),Label=root.GetComponentInChildren<LocText>(true),Tip=root.GetComponentInChildren<ToolTip>(true)};
            ApplyStyle(view.Label,Color.white,14,FontStyles.Normal,false);view.Label.alignment=TextAlignmentOptions.Center;
            view.Button.ClearOnClick();if(callback!=null)view.Button.onClick+=()=>{if(target==null)return;callback();Refresh(target);};return view;
        }
        private void ApplyStyle(LocText text,Color color,int font,FontStyles weight,bool wrapping)
        {
            // Native LocText reapplies TextStyleSetting on enable. Give both style
            // owners the same private copy; never mutate the shared button style.
            var style=ScriptableObject.CreateInstance<TextStyleSetting>();
            style.Init(text.font,font,color,wrapping);style.style=weight;styles.Add(style);
            text.allowOverride=true;text.textStyleSetting=style;
            text.gameObject.AddOrGet<SetTextStyleSetting>().SetStyle(style);
        }
        private LocText Label(GameObject parent,string value,float width,int font,bool muted=false,FontStyles weight=FontStyles.Normal)
        {
            var root=Util.KInstantiateUI(host.LabelTemplate.gameObject,parent,false);var text=root.GetComponent<LocText>();
            text.key="";text.raycastTarget=false;ApplyStyle(text,muted?Muted:Ink,font,weight,true);text.alignment=TextAlignmentOptions.Left;text.SetText(value);root.SetActive(true);
            var layout=root.AddOrGet<LayoutElement>();layout.ignoreLayout=false;layout.minWidth=width<0?0:width;layout.preferredWidth=width;layout.flexibleWidth=width<0?1:0;layout.minHeight=18;layout.preferredHeight=-1;layout.flexibleHeight=0;return text;
        }
        private GameObject Row(GameObject parent,float height)
        {
            var row=Node("Row",parent,typeof(HorizontalLayoutGroup),typeof(LayoutElement));Height(row,height);
            var group=row.GetComponent<HorizontalLayoutGroup>();group.spacing=6;group.childControlWidth=true;group.childControlHeight=true;group.childForceExpandWidth=false;group.childForceExpandHeight=true;return row;
        }
        private GameObject Node(string name,GameObject parent,params Type[] extra)
        {
            var types=new List<Type>{typeof(RectTransform)};types.AddRange(extra);var go=new GameObject(name,types.ToArray());go.layer=host.gameObject.layer;go.transform.SetParent(parent.transform,false);return go;
        }
        private static void Configure(VerticalLayoutGroup group){group.childControlWidth=true;group.childControlHeight=true;group.childForceExpandWidth=true;group.childForceExpandHeight=false;}
        private static void Height(GameObject go,float value){var l=go.AddOrGet<LayoutElement>();l.ignoreLayout=false;l.minHeight=value;l.preferredHeight=value;l.flexibleHeight=0;}
        private static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=Vector2.zero;r.offsetMax=Vector2.zero;}
        private static void Top(RectTransform r){r.anchorMin=new Vector2(0,1);r.anchorMax=Vector2.one;r.pivot=new Vector2(.5f,1);r.sizeDelta=Vector2.zero;}
        private void Resize()
        {
            if(!host.gameObject.activeInHierarchy)return;LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
            var scaler=GameScreenManager.Instance.ssOverlayCanvas.GetComponent<KCanvasScaler>();float scale=scaler==null?1:Mathf.Max(.01f,scaler.GetCanvasScale());
            float height=Mathf.Clamp(LayoutUtility.GetPreferredHeight(contentRect),90,Mathf.Max(180,Screen.height/scale-150));
            if(Mathf.Abs(size.preferredHeight-height)>.5f){size.minHeight=height;size.preferredHeight=height;LayoutRebuilder.MarkLayoutForRebuild(host.GetComponent<RectTransform>());}
        }
        public void CloseDropdowns(){foreach(var d in dropdowns)if(d!=null)d.Close();}
        private void DestroyPopups(){foreach(var popup in popups)if(popup!=null)Destroy(popup);popups.Clear();}
        private void OnEnable(){lastLayout=null;}
        private void OnDisable(){CloseDropdowns();}
        private void OnDestroy(){CloseDropdowns();DestroyPopups();foreach(var style in styles)if(style!=null)Destroy(style);styles.Clear();}
    }
}
