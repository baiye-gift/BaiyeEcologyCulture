using UnityEngine;

namespace Baiye.EcologyCulture;

public sealed class CultureVisuals : KMonoBehaviour, ISim200ms
{
	private MeterController cells;

	private MeterController products;

	private MeterController water;

	private KBatchedAnimController anim;

	private CultureProcess process;

	private bool? active;

	private string currentLoop;

	private int seenHarvest;

	private Storage waterStorage;

	protected override void OnSpawn()
	{
		base.OnSpawn();
		anim = GetComponent<KBatchedAnimController>();
		process = GetComponent<CultureProcess>();
		waterStorage = GetComponents<Storage>()[0];
		cells = new MeterController(anim, "meter_cells_target", "meter_cells", Meter.Offset.Infront, Grid.SceneLayer.NoLayer, "meter_cells_target")
		{
			interpolateFunction = MeterController.StandardLerp
		};
		products = new MeterController(anim, "meter_products_target", "meter_products", Meter.Offset.Infront, Grid.SceneLayer.NoLayer, "meter_products_target")
		{
			interpolateFunction = MeterController.StandardLerp
		};
		water = new MeterController(anim, "meter_water_target", "meter_water", Meter.Offset.Infront, Grid.SceneLayer.NoLayer, "meter_water_target")
		{
			interpolateFunction = MeterController.StandardLerp
		};
	}

	public void Sim200ms(float dt)
	{
		cells.SetPositionPercent(Mathf.Clamp01((float)(process.State.LiveKg / 20.0)));
		products.SetPositionPercent(Mathf.Clamp01(process.Products.ExactMassStored() / 50f));
		water.SetPositionPercent(Mathf.Clamp01(waterStorage.ExactMassStored() / 40f));
		Color color = ((process.State.Species == CultureSpecies.Spirulina) ? new Color(0.42f, 0.86f, 0.81f) : ((process.State.Species == CultureSpecies.Saline) ? new Color(0.82f, 0.84f, 0.51f) : new Color(0.56f, 0.86f, 0.58f)));
		cells.SetSymbolTint("meter_cells", color);
		anim.SetSymbolTint(new KAnimHashedString("warning"), (Color32)((process.State.Health >= 0.8) ? Color.white : ((process.State.Health > 0.1) ? new Color(1f, 0.66f, 0.18f) : new Color(1f, 0.3f, 0.1f))));
		float time = GameClock.Instance.GetTime();
		bool flag = process.Activity.Running(time, process.Operational);
		string text = CultureActivity.Loop(process.State, process.Activity.Maintaining);
		bool flag2 = seenHarvest != process.Activity.HarvestSequence;
		seenHarvest = process.Activity.HarvestSequence;
		if (flag && flag2)
		{
			anim.Play("harvesting");
			anim.Queue(text, KAnim.PlayMode.Loop);
		}
		else if (flag && active != true)
		{
			anim.Play("working_pre");
			anim.Queue(text, KAnim.PlayMode.Loop);
		}
		else if (flag && text != currentLoop)
		{
			anim.Play(text, KAnim.PlayMode.Loop);
		}
		else
		{
			if (active == flag)
			{
				return;
			}
			if (active == true)
			{
				anim.Play("working_pst");
				anim.Queue("off", KAnim.PlayMode.Loop);
			}
			else
			{
				anim.Play("off", KAnim.PlayMode.Loop);
			}
		}
		active = flag;
		currentLoop = text;
	}

	protected override void OnCleanUp()
	{
		cells?.Unlink();
		products?.Unlink();
		water?.Unlink();
		base.OnCleanUp();
	}
}
