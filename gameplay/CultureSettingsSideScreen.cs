using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Baiye.EcologyCulture;

public sealed class CultureSettingsSideScreen : SideScreenContent
{
	private sealed class ButtonView
	{
		public GameObject Root;

		public LocText Label;

		public ToolTip Tooltip;
	}

	private sealed class Option : IListableOption
	{
		private readonly string name;

		public int Value { get; }

		public Option(int value, string name)
		{
			Value = value;
			this.name = name;
		}

		public string GetProperName()
		{
			return name;
		}
	}

	public const int MainSelectorCount = 2;

	[SerializeField]
	public LayoutElement ButtonTemplate;

	[SerializeField]
	public LocText LabelTemplate;

	private CultureProcess process;

	private bool built;

	private float nextRefresh;

	private DropDown policy;

	private DropDown species;

	private KButton change;

	private GameObject contentBody;

	private RectTransform contentRect;

	private LayoutElement panelSize;

	private readonly List<DropDown> dropdowns = new List<DropDown>();

	private readonly Dictionary<KButton, ButtonView> buttons = new Dictionary<KButton, ButtonView>();

	public override bool IsValidForTarget(GameObject target)
	{
		if (target != null)
		{
			return target.GetComponent<CultureProcess>() != null;
		}
		return false;
	}

	public override int GetSideScreenSortOrder()
	{
		return 90;
	}

	public override string GetTitle()
	{
		return CultureIds.Text("培养设置", "Culture settings");
	}

	public override void SetTarget(GameObject target)
	{
		CultureProcess cultureProcess = ((target == null) ? null : target.GetComponent<CultureProcess>());
		if (cultureProcess != process)
		{
			CloseDropdowns();
		}
		process = cultureProcess;
		if (!(process == null))
		{
			Build();
			RefreshView();
			Debug.Log("[BaiyeEcologyCulture] Settings target: " + target.name + ", stage=" + process.State.Stage.ToString() + ", switching=" + process.State.Switching);
		}
	}

	public override void ClearTarget()
	{
		CloseDropdowns();
		process = null;
	}

	private void Update()
	{
		if (process != null && base.isActiveAndEnabled && Time.unscaledTime >= nextRefresh)
		{
			nextRefresh = Time.unscaledTime + 0.5f;
			RefreshView();
		}
	}

	private void CloseDropdowns()
	{
		foreach (DropDown dropdown in dropdowns)
		{
			if (dropdown != null)
			{
				dropdown.Close();
			}
		}
	}

	protected override void OnShow(bool show)
	{
		if (!show)
		{
			CloseDropdowns();
		}
		base.OnShow(show);
		if (show && process != null)
		{
			RefreshView();
		}
	}

	private void Build()
	{
		if (!built)
		{
			built = true;
			panelSize = base.gameObject.AddOrGet<LayoutElement>();
			panelSize.ignoreLayout = false;
			panelSize.minWidth = 280f;
			panelSize.preferredWidth = 280f;
			panelSize.flexibleWidth = 0f;
			panelSize.flexibleHeight = 0f;
			panelSize.minHeight = 90f;
			panelSize.preferredHeight = 90f;
			ScrollRect scrollRect = base.gameObject.AddOrGet<ScrollRect>();
			scrollRect.horizontal = false;
			scrollRect.vertical = true;
			scrollRect.movementType = ScrollRect.MovementType.Clamped;
			GameObject gameObject = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
			gameObject.transform.SetParent(base.transform, worldPositionStays: false);
			gameObject.layer = base.gameObject.layer;
			Stretch(gameObject.GetComponent<RectTransform>());
			gameObject.GetComponent<Image>().color = Color.clear;
			contentBody = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
			contentBody.layer = base.gameObject.layer;
			contentBody.transform.SetParent(gameObject.transform, worldPositionStays: false);
			ContentContainer = contentBody;
			contentRect = contentBody.GetComponent<RectTransform>();
			contentRect.anchorMin = new Vector2(0f, 1f);
			contentRect.anchorMax = Vector2.one;
			contentRect.pivot = new Vector2(0.5f, 1f);
			contentRect.sizeDelta = Vector2.zero;
			contentBody.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
			scrollRect.viewport = gameObject.GetComponent<RectTransform>();
			scrollRect.content = contentRect;
			VerticalLayoutGroup component = contentBody.GetComponent<VerticalLayoutGroup>();
			component.padding = new RectOffset(8, 8, 8, 8);
			component.spacing = 5f;
			component.childControlWidth = true;
			component.childControlHeight = true;
			component.childForceExpandWidth = true;
			component.childForceExpandHeight = false;
			policy = Selector(contentBody, from CulturePolicy v in new[]{CulturePolicy.Oxygen,CulturePolicy.Food}
				select new Option((int)v, CultureProcess.PolicyName(v)), delegate(int v)
			{
				process.SelectPolicy((CulturePolicy)v);
			});
			species = Selector(contentBody, from CultureSpecies v in Enum.GetValues(typeof(CultureSpecies))
				select new Option((int)v, CultureIds.Species(v)), delegate(int v)
			{
				process.SelectSpecies((CultureSpecies)v);
			});
			change = Button(contentBody, delegate
			{
				process.ChangeCulture();
			});
		}
	}

	private KButton Button(GameObject parent, System.Action action)
	{
		GameObject gameObject = Util.KInstantiateUI(ButtonTemplate.gameObject, parent, force_active: true);
		KButton componentInChildren = gameObject.GetComponentInChildren<KButton>(includeInactive: true);
		LayoutElement component = gameObject.GetComponent<LayoutElement>();
		component.ignoreLayout = false;
		component.minHeight = 34f;
		component.preferredHeight = 34f;
		component.flexibleWidth = 1f;
		component.flexibleHeight = 0f;
		ButtonView view = new ButtonView
		{
			Root = gameObject,
			Label = gameObject.GetComponentInChildren<LocText>(includeInactive: true),
			Tooltip = gameObject.GetComponentInChildren<ToolTip>(includeInactive: true)
		};
		buttons.Add(componentInChildren, view);
		componentInChildren.ClearOnClick();
		componentInChildren.onClick += delegate
		{
			if (!(process == null))
			{
				string text = view.Label.text;
				Debug.Log("[BaiyeEcologyCulture] Settings action begin: " + text + ", stage=" + process.State.Stage);
				action();
				RefreshView();
				Debug.Log("[BaiyeEcologyCulture] Settings action end: " + text + ", stage=" + process.State.Stage.ToString() + ", switching=" + process.State.Switching + ", settingsActive=" + base.gameObject.activeInHierarchy + ", detailsActive=" + (DetailsScreen.Instance != null && DetailsScreen.Instance.gameObject.activeInHierarchy));
			}
		};
		return componentInChildren;
	}

	private DropDown Selector(GameObject parent, IEnumerable<Option> options, Action<int> selected)
	{
		KButton kButton = Button(parent, delegate
		{
		});
		DropDown dropDown = kButton.gameObject.AddComponent<DropDown>();
		dropdowns.Add(dropDown);
		dropDown.openButton = kButton;
		dropDown.selectedLabel = buttons[kButton].Label;
		dropDown.dropdownAlignmentTarget = kButton.GetComponent<RectTransform>();
		dropDown.addEmptyRow = false;
		dropDown.targetDropDownContainer = GameScreenManager.Instance.ssOverlayCanvas.gameObject;
		GameObject gameObject = new GameObject("CultureOptions", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
		gameObject.layer = base.gameObject.layer;
		gameObject.SetActive(value: false);
		gameObject.transform.SetParent(dropDown.targetDropDownContainer.transform, worldPositionStays: false);
		RectTransform component = gameObject.GetComponent<RectTransform>();
		component.pivot = new Vector2(0f, 1f);
		component.sizeDelta = new Vector2(300f, 160f);
		gameObject.GetComponent<Image>().color = new Color(0.16f, 0.17f, 0.22f, 1f);
		GameObject gameObject2 = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
		gameObject2.layer = base.gameObject.layer;
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		Stretch(gameObject2.GetComponent<RectTransform>());
		GameObject obj = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
		obj.layer = base.gameObject.layer;
		obj.transform.SetParent(gameObject2.transform, worldPositionStays: false);
		RectTransform component2 = obj.GetComponent<RectTransform>();
		component2.anchorMin = new Vector2(0f, 1f);
		component2.anchorMax = new Vector2(1f, 1f);
		component2.pivot = new Vector2(0.5f, 1f);
		component2.sizeDelta = Vector2.zero;
		VerticalLayoutGroup component3 = obj.GetComponent<VerticalLayoutGroup>();
		component3.childControlWidth = true;
		component3.childControlHeight = true;
		component3.childForceExpandWidth = true;
		component3.childForceExpandHeight = false;
		obj.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		ScrollRect component4 = gameObject.GetComponent<ScrollRect>();
		component4.viewport = gameObject2.GetComponent<RectTransform>();
		component4.content = component2;
		component4.horizontal = false;
		component4.vertical = true;
		GameObject gameObject3 = Util.KInstantiateUI(ButtonTemplate.GetComponentInChildren<KButton>(includeInactive: true).gameObject, gameObject);
		gameObject3.name = "OptionTemplate";
		gameObject3.SetActive(value: false);
		LayoutElement layoutElement = gameObject3.AddOrGet<LayoutElement>();
		layoutElement.minHeight = 34f;
		layoutElement.preferredHeight = 34f;
		layoutElement.minWidth = 300f;
		gameObject3.GetComponent<KButton>().ClearOnClick();
		DropDownEntry dropDownEntry = gameObject3.AddComponent<DropDownEntry>();
		dropDownEntry.label = gameObject3.GetComponentInChildren<LocText>(includeInactive: true);
		dropDownEntry.button = gameObject3.GetComponent<KButton>();
		dropDownEntry.tooltip = gameObject3.GetComponentInChildren<ToolTip>(includeInactive: true);
		dropDown.rowEntryPrefab = gameObject3;
		dropDown.contentContainer = component2;
		dropDown.scrollRect = gameObject;
		dropDown.Initialize(options, delegate(IListableOption option, object data)
		{
			if (!(process == null) && option != null)
			{
				selected(((Option)option).Value);
				RefreshView();
			}
		}, null, delegate(DropDownEntry r, object data)
		{
			if (r.tooltip != null)
			{
				r.tooltip.SetSimpleTooltip((r.entryData is Option option) ? option.GetProperName() : "");
			}
		}, displaySelectedValueWhenClosed: false);
		return dropDown;
	}

	private static void Stretch(RectTransform r)
	{
		r.anchorMin = Vector2.zero;
		r.anchorMax = Vector2.one;
		r.offsetMin = Vector2.zero;
		r.offsetMax = Vector2.zero;
	}

	private void Caption(KButton b, string caption, string tip, bool enabled = true)
	{
		ButtonView buttonView = buttons[b];
		buttonView.Label.SetText(caption);
		b.isInteractable = enabled;
		buttonView.Tooltip?.SetSimpleTooltip(tip);
	}

	private static void SelectorCaption(DropDown d, string name, string value, bool enabled = true)
	{
		d.selectedLabel.SetText(name + "：" + value + CultureIds.Text(" [选择]", " [select]"));
		d.openButton.isInteractable = enabled;
		if (!enabled)
		{
			d.Close();
		}
	}

	private void ResizePanel()
	{
		if (base.gameObject.activeInHierarchy && !(contentRect == null))
		{
			LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
			KCanvasScaler component = GameScreenManager.Instance.ssOverlayCanvas.GetComponent<KCanvasScaler>();
			float num = ((component == null) ? 1f : Mathf.Max(0.01f, component.GetCanvasScale()));
			float max = Mathf.Max(180f, (float)Screen.height / num - 150f);
			float num2 = Mathf.Clamp(LayoutUtility.GetPreferredHeight(contentRect), 60f, max);
			if (Mathf.Abs(panelSize.preferredHeight - num2) > 0.5f)
			{
				panelSize.minHeight = num2;
				panelSize.preferredHeight = num2;
				LayoutRebuilder.MarkLayoutForRebuild(GetComponent<RectTransform>());
			}
		}
	}

	private void RefreshView()
	{
		if (built && !(process == null))
		{
			CultureProcess cultureProcess = process;
			SelectorCaption(policy, CultureIds.Text("培养策略", "Strategy"), cultureProcess.Strategy(cultureProcess.State.Policy));
			SelectorCaption(species, CultureIds.Text("培养藻类", "Culture species"), CultureIds.Species(cultureProcess.SelectedSpecies), !cultureProcess.State.Switching);
			buttons[change].Root.SetActive(!cultureProcess.State.Switching && (cultureProcess.Inactive || cultureProcess.NeedsChange));
			string text = (cultureProcess.Inactive ? CultureIds.Text("清洗并重新接种：", "Clean and restart: ") : CultureIds.Text("执行换种：", "Change culture: "));
			Caption(change, text + CultureIds.Species(cultureProcess.SelectedSpecies), CultureIds.Text("回收真实旧培养物、过滤与 30 秒循环清洗，再用水和营养料接种所选藻类。", "Recover actual old biomass, filter and wash for 30 s, then inoculate the selected species using water and medium."));
			ResizePanel();
		}
	}
}
