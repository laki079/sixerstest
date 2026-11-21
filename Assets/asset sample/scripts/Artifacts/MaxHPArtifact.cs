using UnityEngine;

// WHAT THIS FILE IS
// An artifact kind: the holder's max HP goes up. When the holder receives it,
// their current HP goes up by the same amount too.
[CreateAssetMenu(fileName = "NewMaxHP", menuName = "Battle/Artifact/Max HP")]
public class MaxHPArtifact : Artifact
{
	// How much extra max HP the holder gets.
	public int bonus = 5;

	public override int MaxHPBonus()
	{
		return bonus;
	}
}
