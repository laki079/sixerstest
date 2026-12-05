using System.Collections.Generic;
using UnityEngine;

// WHAT THIS FILE IS
// A hand-made map, saved as its own file (an asset), like a Deck Preset.
// The map is rows of NODES from the bottom (row 0) to the top. You start below
// the map and may enter any node in row 0. From a node you may only go on to the
// nodes listed in its "Next Nodes". A battle node with NO next nodes is the
// last fight (the boss): winning it clears the whole run.
//
// HOW TO USE IT
// Right-click in the Project window > Create > Battle > Map. Then add nodes:
//   Type         Battle = a fight; Rest = the party talks, then heals;
//                Empty = nothing happens yet (a placeholder for lore rooms,
//                shops, treasure and so on, coming later)
//   Enemy Setup  the fight, for Battle nodes
//   Row          0 = bottom row, 1 = the row above it, ...
//   Column       0 = left edge, up to "Columns - 1" on the right
//   Next Nodes   the ELEMENT NUMBERS of the nodes you can go to from here
//                (the number Unity shows next to each node, "Element 3" = 3)
// Careful: Next Nodes point at positions in the list, so if you reorder or
// delete nodes, check the numbers again.

// What kind of node it is. New kinds always go at the END of this list
// (Unity saves an enum by its position: 0 = Battle, 1 = Empty, so moving one
// would change every saved node). An old third kind, Loadout, was removed;
// Rest now uses its number (2).
public enum MapNodeType
{
	Battle,
	Empty,
	Rest     // = 2: the party talks, then heals (see RestRoom)
}

// One node on the map.
// [System.Serializable] lets Unity show this small class in the Inspector.
[System.Serializable]
public class MapNode
{
	public MapNodeType type = MapNodeType.Battle;
	public EnemySetup enemySetup;
	public int row;
	public int column;
	public List<int> nextNodes = new List<int>();

	// True if no node follows this one. "=>" is a short way to write a property
	// that just returns one value.
	public bool IsLast => nextNodes.Count == 0;
}

// This line adds the "Battle > Map" entry to Unity's Create menu.
[CreateAssetMenu(fileName = "NewMap", menuName = "Battle/Map")]
public class MapData : ScriptableObject
{
	// Shown at the top of the map screen (Korean).
	public string mapName = "1층";

	// How many columns wide the map is. Nodes sit in columns 0 to Columns - 1.
	public int columns = 5;

	public List<MapNode> nodes = new List<MapNode>();

	// How many rows the map has (the highest row number + 1).
	public int RowCount
	{
		get
		{
			int highest = 0;
			foreach (MapNode node in nodes)
				highest = Mathf.Max(highest, node.row);
			return highest + 1;
		}
	}

	// True if "index" points at a real node in the list.
	public bool IsValidIndex(int index)
	{
		return index >= 0 && index < nodes.Count;
	}
}
