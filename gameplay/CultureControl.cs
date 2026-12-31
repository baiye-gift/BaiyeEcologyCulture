using System;
using KSerialization;
using static Baiye.EcologyCulture.CultureIds;

namespace Baiye.EcologyCulture;

public sealed partial class CultureProcess
{
    [Serialize] private bool gasMigrated;
    [Serialize] private bool checkExistingPipe;
    [Serialize] private bool isolated;
    [Serialize] private CulturePolicy queuedPolicy;
    [Serialize] private CultureSpecies queuedSpecies;
    [Serialize] private bool queuedChange;
    [Serialize] private double lastHarvest;
    private CultureSecondaryEndpoints ports;
    private bool piped, wrongGas, pipeEmpty, statisticsReady, workedSinceTick;

    private double growthSum, intakeSum, useSum, averageGrowth, averageIntake, averageUse;
    private float paidWatts;
    private double waterSum, organicSum, averageWater, averageOrganic;
    private double intakeWindow;
    public bool Isolated => isolated;
    public bool Queued => queuedChange || queuedPolicy != CulturePolicy.Preserve;
    private bool RecentlyPaid => spawned && Operational && GameClock.Instance.GetTime()-lastWork < .35f;
    public bool Standby => RecentlyPaid && Activity.Maintaining;

    public string Strategy(CulturePolicy value) => value == CulturePolicy.Food && State.Species == CultureSpecies.Green
        ? Text("经济培养","Economy") : PolicyName(value);

    public void CancelQueue()
    {
        queuedChange = false;
        queuedPolicy = CulturePolicy.Preserve; // retired enum value is the empty command
    }

    private void ResetWindow()
    {
        bucketOxygen = bucketProduct = bucketTime = growthSum = useSum = intakeSum = 0;
        averageOxygen = averageGrowth = averageUse = averageIntake = averageProduct = 0;
        waterSum = organicSum = averageWater = averageOrganic = intakeWindow = 0;
        statisticsReady = false;
    }

    private void BeginSwitch(CultureSpecies species)
    {
        StopAmbient();
        State = CultureModel.RequestSwitch(State,species,CultureTrait.Base,false);
        ResetWindow();
        lastHarvest = 0;
    }

    private void SetPolicy(CulturePolicy value)
    {
        if (value == State.Policy) return;
        State.Policy = value;
        ResetWindow();
    }

    private void ApplyQueue()
    {
        if (!Queued) return;
        if (Inactive || State.Switching) { CancelQueue(); return; }
        // Existing mass, species and current policy are serialized together. Keep them
        // locked through every pending 4 kg harvest, including a second blocked batch.
        if (CultureModel.Ready(State)) return;
        if (queuedChange) BeginSwitch(queuedSpecies);
        else SetPolicy(queuedPolicy);
        CancelQueue();
    }

    private bool loadedChamber, networkReady;
    private UnityEngine.GameObject watched;
    private int watchHandle;
    private double reserved;
    private static readonly System.Collections.Generic.HashSet<CultureProcess> requests = new();

    [System.Runtime.Serialization.OnDeserialized]
    private void Loaded() { loadedChamber = true; }

    private UnityEngine.GameObject Pipe => Grid.IsValidCell(ports.Cell)
        ? Grid.Objects[ports.Cell,(int)ObjectLayer.GasConduit] : null;

    private void WatchPipe(UnityEngine.GameObject pipe)
    {
        if (ReferenceEquals(watched,pipe)) return;
        if (watched != null) Unsubscribe(watched,ref watchHandle);
        watched = pipe;
        if (watched != null) watchHandle = Subscribe(watched,(int)GameHashes.DeconstructComplete,PipeRemoved);
    }

    private void PipeRemoved(object data)
    {
        checkExistingPipe = false;
        isolated = false;
        networkReady = false;
        StopAmbient();
        WatchPipe(null);
    }

    public void AcceptPipe()
    {
        if (!isolated || watched == null || Pipe != watched || Game.Instance.gasConduitFlow == null ||
            !Game.Instance.gasConduitFlow.HasConduit(ports.Cell)) return;
        checkExistingPipe = false;
        isolated = false;
        WatchPipe(null);
        CheckPipe();
    }

    public static bool ResolvedPipe(bool grid, bool flow, bool quarantine, bool sink) =>
        grid == flow && (quarantine || !grid || sink);

    private void CheckPipe()
    {
        networkReady = false;
        var flow = Game.Instance.gasConduitFlow;
        if (Game.Instance.IsLoading() || flow == null || !Grid.IsValidCell(ports.Cell))
        { StopAmbient(); return; }
        var pipe = Pipe;
        bool exists = pipe != null, inFlow = flow.HasConduit(ports.Cell);
        if (checkExistingPipe && (exists || inFlow)) isolated = true;
        if (isolated && exists) WatchPipe(pipe);
        if (exists != inFlow) { StopAmbient(); return; }
        if (!gasMigrated)
        {
            checkExistingPipe = false;
            gasMigrated = true;
        }
        // Absence during network rebuild is never permission to take over a trunk.
        if (!isolated) ports.RegisterEndpoints();
        if (!ResolvedPipe(exists,inFlow,isolated,ports.Connected)) { StopAmbient(); return; }
        bool connected = !isolated && exists;
        if (piped != connected)
        {
            StopAmbient();
            piped = connected;
            averageIntake = intakeSum = intakeWindow = 0;
        }
        networkReady = true;
        var contents = piped ? flow.GetContents(ports.Cell) : default;
        pipeEmpty = contents.mass <= 0;
        wrongGas = !pipeEmpty && contents.element != SimHashes.CarbonDioxide;
    }

    public static double Allowance(bool pipe, double stored, double reserved = 0) =>
        Math.Max(0,Math.Min(pipe ? .002 : .0008,(pipe ? .2 : .02)-stored-reserved));

    private void StopAmbient() => requests.Remove(this);

    // Keep unpaid/unsent requests out of the simulator. Submit one bounded
    // request immediately before NewGameFrame, whose StepTheSim dispatches
    // mass callbacks before energy settlement. No continuous consumer or replay.
    internal static void SubmitAmbient()
    {
        if (requests.Count == 0) return;
        foreach (var owner in requests)
            if (owner != null) owner.SubmitOne();
        requests.Clear();
    }

    private void SubmitOne()
    {
        if (!spawned || !networkReady || !Operational || piped || reserved > 0 ||
            (!isolated && (Pipe != null || Game.Instance.gasConduitFlow.HasConduit(ports.Cell)))) return;
        var amount = (float)Allowance(false,Mass(1,"CarbonDioxide"),reserved);
        int cell = Grid.PosToCell(transform.GetPosition() + new UnityEngine.Vector3(0,1,0));
        if (amount < 1e-8f || !Grid.IsValidCell(cell)) return;
        reserved = amount;
        var handle = Game.Instance.massConsumedCallbackManager.Add((portion,_) =>
        {
            reserved = 0;
            if (portion.mass <= 0) return;
            if (this == null || !spawned || stores[1] == null)
            {
                if (Grid.IsValidCell(cell)) SimMessages.EmitMass(cell,portion.elemIdx,portion.mass,
                    portion.temperature,portion.diseaseIdx,portion.diseaseCount);
                return;
            }
            stores[1].AddGasChunk(SimHashes.CarbonDioxide,portion.mass,portion.temperature,
                portion.diseaseIdx,portion.diseaseCount,true,false);
            if (!piped) intakeSum += portion.mass;
        }, null, "BaiyeCultureCO2");
        SimMessages.ConsumeMass(cell,SimHashes.CarbonDioxide,amount,(byte)3,handle.index);
    }

    private void Replenish(bool allowed)
    {
        StopAmbient();
        if (!allowed || !networkReady || !Operational) return;
        var flow = Game.Instance.gasConduitFlow;
        if (flow == null || !Grid.IsValidCell(ports.Cell)) return;
        var amount = (float)Allowance(piped,Mass(1,"CarbonDioxide"),reserved);
        if (amount < 1e-8f || reserved > 0) return;
        if (!piped) { requests.Add(this); return; }
        if (Pipe == null || !flow.HasConduit(ports.Cell) || !ports.Connected) return;
        var packet = flow.GetContents(ports.Cell);
        if (packet.mass <= 0 || packet.element != SimHashes.CarbonDioxide) return;
        var taken = flow.RemoveElement(ports.Cell,Math.Min(amount,packet.mass));
        if (taken.mass <= 0) return;
        stores[1].AddGasChunk(taken.element,taken.mass,taken.temperature,taken.diseaseIdx,taken.diseaseCount,
            keep_zero_mass:true,do_disease_transfer:false);
        intakeSum += taken.mass;
    }

    public string Dashboard()
    {
        if (!spawned) return "";
        double stored = Mass(1,"CarbonDioxide");
        string source = !networkReady ? Text("等待管网就绪","Waiting for network") : isolated ? Text("环境 · 旧管未接入","Ambient · pipe isolated")
            : !piped ? (stored >= .019999 ? Text("环境 · 储备已足","Ambient · full") : Text("环境吸气","Ambient")) : wrongGas ? Text("入口气体不符，请过滤","Wrong gas · filter inlet")
            : stored >= .199999 ? Text("管道 · 储备已满","Pipe · full")
            : pipeEmpty ? Text("管道 · 等待供气","Pipe · empty") : Text("管道供气","Pipe");
        string info = (RecentlyPaid ? paidWatts : 0)+" W · "+source+"\nCO₂ "+BaiyeUnits.Mass(stored)
            +Text(" · 目标 "," · Target ")+(piped ? "200 g" : "20 g")+Text(" · 上限 "," · Max ")+(piped?"10 g/s":"4 g/s");
        int inlet = consumers[0].GetComponent<Building>().GetUtilityInputCell();
        if (Grid.IsValidCell(inlet) && Game.Instance.liquidConduitFlow != null) {
            var liquid = Game.Instance.liquidConduitFlow.GetContents(inlet);
            if (liquid.mass > 0 && !CultureSafety.Accepts(liquid.element))
                info += Text("\n入口液体不符，仅接收水或盐水","\nWrong liquid. Use Water or Salt Water.");
        }
        if (output.HasForeignLiquid) info += Text("\n请清空出料格以排出旧仓错液","\nClear output for bottled legacy liquid.");
        if (Queued) info += Text("\n待采收 → ","\nAfter harvest → ")+(queuedChange?Species(queuedSpecies):Strategy(queuedPolicy));
        if (State.Stage != CultureStage.Grow) return info;
        var rate = CultureModel.BasicRate(State.Species,State.Policy)*(State.Policy == CulturePolicy.Oxygen ? 2 : 1.5);
        var actual = Standby || !RecentlyPaid ? 0 : averageGrowth;
        info += Text("\n母株 ","\nCulture ")+State.LiveKg.ToString("0.##")+" / "+CultureModel.Threshold(State.Policy)+" kg";
        info += Text("\n额定 / 预计 ","\nRated / est. ");
        if (State.Species == CultureSpecies.Green)
            info += BaiyeUnits.Rate(rate)+" / "+BaiyeUnits.Rate(actual);
        else
        {
            double kcal = State.Species == CultureSpecies.Spirulina ? 4000 : 2000;
            double factor = kcal*CultureModel.EdibleFraction(State.Species,State.Trait)*600;
            info += (rate*factor).ToString("0")+" / "+(actual*factor*State.Health).ToString("0")+Text(" 千卡/周期"," kcal/cycle")
                +Text("\n约 ","\nEst. ")+(actual*factor*State.Health/1000).ToString("0.##")+Text(" 人 · 分批采收，请冷藏"," dupes · refrigerate batches")
                +Text("\n上批 ","\nLast ")+(lastHarvest*kcal).ToString("0")+Text(" · 留仓 "," · Stored ")+(Mass(4,Product(State.Species))*kcal).ToString("0")+" kcal";
        }
        if (statisticsReady)
            info += Text("\n5 秒折水 / 有机料 ","\n5s water / organics ")+BaiyeUnits.Rate(averageWater)+" / "+BaiyeUnits.Rate(averageOrganic);
        return info + (statisticsReady ? Text("\n5 秒进气 / 耗气 ","\n5s intake / use ")+BaiyeUnits.Rate(averageIntake)+" / "+BaiyeUnits.Rate(averageUse)
            : Text("\n统计中…","\nMeasuring…"));
    }
}

[HarmonyLib.HarmonyPatch(typeof(Game), "UnsafeSim200ms")]
internal static class CultureIntakeFrame
{
    private static void Prefix(float dt)
    {
        if (dt > 0) CultureProcess.SubmitAmbient();
    }
}
