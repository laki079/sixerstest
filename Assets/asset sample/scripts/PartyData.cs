using System.Collections.Generic;
using UnityEngine;

// WHAT THIS FILE IS
// A single saved list of your party members. Both the Loadout scene and the
// Battle scene read from it, so the party is written down in ONE place instead of
// having to be typed into each scene (and possibly getting out of step).
//
// HOW TO USE IT
// Right-click in the Project window > Create > Battle > Party Data, then fill
// in Member Prefabs with your party members, in the order they should stand.
// Then drag this asset into the "Party Data" field on the Loadout Scene object
// AND on Battle System.

// This line adds "Battle > Party Data" to Unity's Create menu.
[CreateAssetMenu(fileName = "NewParty", menuName = "Battle/Party Data")]
public class PartyData : ScriptableObject
{
	// The party members' prefabs, in standing order (the first is the first slot).
	// Each prefab needs a Unit component on it.
	public List<GameObject> memberPrefabs = new List<GameObject>();
}
