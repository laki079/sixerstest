using System.Collections.Generic;
using UnityEngine;

// WHAT THIS FILE IS
// A single saved list of your party members. Both the Map scene and the
// Battle scene read from it, so the party is written down in ONE place instead of
// having to be typed into each scene (and possibly getting out of step).
//
// It also holds the ROSTER: every character the player may choose from on the
// party select screen at the start of a run.
//
// HOW TO USE IT
// Right-click in the Project window > Create > Battle > Party Data, then fill
// in Roster with all your characters and Member Prefabs with a default party.
// Then drag this asset into the "Party Data" field on Map Screen
// AND on Battle System.

// This line adds "Battle > Party Data" to Unity's Create menu.
[CreateAssetMenu(fileName = "NewParty", menuName = "Battle/Party Data")]
public class PartyData : ScriptableObject
{
	// Every character the player can pick on the party select screen, in the
	// order they are shown. Each prefab needs a Unit component on it.
	public List<GameObject> roster = new List<GameObject>();

	// The DEFAULT party, in standing order (the first is the first slot). Used
	// when no party was picked: when the map has no Party Select Screen, or
	// when you press Play in the Battle scene to test.
	public List<GameObject> memberPrefabs = new List<GameObject>();
}
