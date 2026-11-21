// WHAT THIS FILE IS
// Remembers which stage (which Enemy Setup in Battle System's Stages list) the
// player is on. Like LoadoutMemory it is "static": shared by the whole game,
// kept when a scene loads (Retry, the Loadout scene, the next battle), and
// forgotten when you stop the game, so every play starts at stage 1.

using UnityEngine;

public static class StageMemory
{
	// Runs automatically every time the game starts (each press of Play).
	// WHY THIS IS NEEDED: this project has "Enter Play Mode Options" on with
	// domain reload turned off (it makes Play start faster). Then Unity does NOT
	// clear static values when you stop the game, so without this the stage
	// number would carry over into the next Play.
	// [RuntimeInitializeOnLoadMethod] is an "attribute": a label that tells
	// Unity to call this method by itself at the moment named in brackets.
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	static void ResetOnPlay()
	{
		CurrentStage = 0;
	}

	// 0 = the first stage. "{ get; private set; }" = anyone can read it, but
	// only this script can change it.
	public static int CurrentStage { get; private set; }

	// Moves on to the next stage. Called by the victory screen's Next button.
	public static void Advance()
	{
		CurrentStage++;
	}

	// Goes back to stage 1.
	public static void Reset()
	{
		CurrentStage = 0;
	}
}
