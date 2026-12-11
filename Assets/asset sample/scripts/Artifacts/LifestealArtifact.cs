using System.Collections;
using UnityEngine;

// WHAT THIS FILE IS
// An artifact kind (흡혈): when the holder's attack deals damage to HP, the
// holder heals a part of it. Damage a shield blocked doesn't count.
[CreateAssetMenu(fileName = "NewLifesteal", menuName = "Battle/Artifact/Lifesteal")]
public class LifestealArtifact : Artifact
{
	// How much of the HP damage comes back as healing, in percent (rounded up).
	[Range(0, 100)] public int percent = 50;

	public override IEnumerator OnDealtDamage(Unit holder, Unit target, int hpDamage, BattleSystem battle)
	{
		if (hpDamage <= 0 || holder.IsDead() || holder.currentHP >= holder.maxHP)
			yield break;

		// Mathf.CeilToInt rounds UP, so any hit heals at least 1.
		int amount = Mathf.CeilToInt(hpDamage * percent / 100f);

		battle.AddLog("(" + artifactName + " 발동)");
		yield return battle.ApplyHeal(holder, holder, amount);
	}
}
