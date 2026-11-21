using UnityEngine;

// WHAT THIS FILE IS
// An artifact kind: after every won battle, the holder heals some HP.
// (A holder who was knocked out first gets up with 1 HP, then heals.)
//
// ": Artifact" means this class INHERITS from Artifact: it gets the name,
// description and icon fields and all the "moments", and replaces only the one
// it needs (OnBattleWon) using "override".
[CreateAssetMenu(fileName = "NewHealAfterWin", menuName = "Battle/Artifact/Heal After Win")]
public class HealAfterWinArtifact : Artifact
{
	// How much HP the holder gets back after each win.
	public int healAmount = 3;

	public override void OnBattleWon(Unit holder, BattleSystem battle)
	{
		int before = holder.currentHP;
		holder.Heal(healAmount); // Unit.Heal never goes above max HP
		int healed = holder.currentHP - before;

		battle.RefreshHUD(holder);

		if (healed > 0)
			battle.AddLogLine("(" + holder.unitName + "이(가) " + artifactName + "(으)로 " + healed + " 회복했습니다)");
	}
}
