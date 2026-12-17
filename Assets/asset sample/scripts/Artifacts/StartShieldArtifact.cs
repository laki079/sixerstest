using UnityEngine;

// WHAT THIS FILE IS
// An artifact kind: at the start of every battle the holder gets a shield.
// Like any shield it stays until damage uses it up (see Battle System's
// "Shields Expire Each Round" for the old one-round rule).
[CreateAssetMenu(fileName = "NewStartShield", menuName = "Battle/Artifact/Start Shield")]
public class StartShieldArtifact : Artifact
{
	// How big the shield is.
	public int shield = 5;

	public override void OnBattleStart(Unit holder, BattleSystem battle)
	{
		// A holder knocked out in an earlier battle is back up by now (1 HP),
		// but check anyway.
		if (holder.IsDead())
			return;

		holder.AddShield(shield);
		battle.ShowShieldNumber(holder, shield);
		battle.RefreshHUD(holder);
		battle.AddLog("(" + holder.unitName + "이(가) " + artifactName + "(으)로 " + shield + "의 방어막을 얻었습니다)");
	}
}
