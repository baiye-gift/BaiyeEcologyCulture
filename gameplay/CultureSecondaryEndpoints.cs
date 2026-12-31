using System.Collections.Generic;

namespace Baiye.EcologyCulture;

public sealed class CultureSecondaryEndpoints : KMonoBehaviour, ISecondaryInput
{
	private readonly List<FlowUtilityNetwork.NetworkItem> endpoints = new();
	public bool HasSecondaryConduitType(ConduitType type) => type == ConduitType.Gas;
	public CellOffset GetSecondaryConduitOffset(ConduitType type) => new CellOffset(-1,2);

	internal int Cell => Grid.OffsetCell(GetComponent<Building>().NaturalBuildingCell(),GetSecondaryConduitOffset(ConduitType.Gas));

	// A marker alone does not register a network sink. Defer until save migration.
	internal bool Connected => endpoints.Count == 1 &&
		Conduit.GetNetworkManager(ConduitType.Gas).GetNetworkForCell(Cell) is FlowUtilityNetwork network &&
		network.sinks.Contains(endpoints[0]);

	internal void RegisterEndpoints()
	{
		if (endpoints.Count == 0) Register(ConduitType.Gas,Endpoint.Sink,Cell);
	}

	private void Register(ConduitType type, Endpoint direction, int cell)
	{
		if (!Grid.IsValidCell(cell))
		{
			return;
		}
		foreach (FlowUtilityNetwork.NetworkItem endpoint in endpoints)
		{
			if (endpoint.ConduitType == type && endpoint.EndpointType == direction && endpoint.Cell == cell)
			{
				return;
			}
		}
		FlowUtilityNetwork.NetworkItem item = new FlowUtilityNetwork.NetworkItem(type, direction, cell, base.gameObject);
		Conduit.GetNetworkManager(type).AddToNetworks(cell, item, is_endpoint: true);
		endpoints.Add(item);
		Debug.Log("[BaiyeEcologyCulture] Secondary endpoint registered: " + type.ToString() + " " + direction.ToString() + " cell=" + cell);
	}

	private void RemoveEndpoints()
	{
		foreach (FlowUtilityNetwork.NetworkItem endpoint in endpoints)
		{
			Conduit.GetNetworkManager(endpoint.ConduitType).RemoveFromNetworks(endpoint.Cell, endpoint, is_endpoint: true);
		}
		endpoints.Clear();
	}

	protected override void OnCleanUp()
	{
		RemoveEndpoints();
		base.OnCleanUp();
	}
}
