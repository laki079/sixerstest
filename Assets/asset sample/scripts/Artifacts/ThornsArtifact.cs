using System.Collections;
using UnityEngine;

// WHAT THIS FILE IS
// An artifact kind (가시): when an enemy's attack hits the holder, the
// attacker takes some damage back, even if the holder's shield blocked the
// hit. (Like every artifact it works even if the hit knocked the holder out.)
// Damage done back this way never sets off another 가시, so two of them can't
// bounce damage forever.
[CreateAssetMenu(fileName = "NewThorns", menuName = "Battle/Artifact/Thorns")]
public class ThornsArtifact : Artifact
{
	// How much damage the attacker takes. A shield on the attacker soaks it up
	// first, like any damage.
	public int damage = 2;

	public override IEnumerator OnHitByAttack(Unit holder, Unit attacker, int hpDamage, BattleSystem battle)
	{
		if (attacker.IsDead())
			yield break;

		yield return battle.ApplyDirectDamage(holder, attacker, damage, artifactName);
	}
}
