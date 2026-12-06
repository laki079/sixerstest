using System.Collections;
using UnityEngine;

// =====================================================================
// WHAT THIS FILE IS
// The BASE for every artifact. An artifact is a passive item that one party
// member holds for the rest of the run (it is lost on defeat or Retry).
//
// HOW ARTIFACTS ARE BUILT
// This class lists the "moments" an artifact can react to, as methods that do
// nothing by default. Each kind of artifact is its own small script that
// "inherits" from this one and fills in only the moments it cares about:
//   MaxHPBonus      how much extra max HP the holder gets
//   OnBattleStart   runs once when a battle begins
//   IgnoresClash    can the holder's card ignore a same-number clash?
//   OnBattleWon     runs once after a battle is won
//   ModifyCardStrength  change how strong a played card is
//   OnDealtDamage   runs after the holder's attack hits someone
//   OnHitByAttack   runs after an enemy's attack hits the holder
// BattleSystem asks every artifact at each of these moments. So a NEW kind of
// artifact is just one new script file, and BattleSystem does not change.
// (If an idea needs a moment that isn't here yet, add it here once.)
//
// "abstract" means you can't make an Artifact asset directly, only the kinds
// made from it (see HealAfterWinArtifact, MaxHPArtifact, NoEnemyWhiffArtifact).
// "virtual" marks a method that those kinds are allowed to replace; they do it
// by writing the same method with "override".
//
// HOW TO MAKE ONE
// Right-click in the Project window > Create > Battle > Artifact > (a kind),
// then fill in the name, description and that kind's own numbers.
// =====================================================================
public abstract class Artifact : ScriptableObject
{
	// What the player sees (Korean).
	public string artifactName = "새 유물";

	// [TextArea] gives a bigger, multi-line box in the Inspector.
	[TextArea]
	public string description = "";

	// Optional picture, shown in the artifact rows (coming in a later step).
	public Sprite icon;

	// How rare it is as a reward (see RewardPool): rarer = offered less often.
	public Rarity rarity = Rarity.Common;

	// ---------- THE MOMENTS ----------
	// Every artifact keeps working even while its holder is knocked out.

	// Extra max HP for the holder. Added when each battle starts (and shown on
	// the map). 0 = no bonus.
	public virtual int MaxHPBonus()
	{
		return 0;
	}

	// Runs once when a battle begins, after HP and placed effects are in place.
	//   holder = the party member who has this artifact
	//   battle = the battle, for things like writing to the log
	public virtual void OnBattleStart(Unit holder, BattleSystem battle)
	{
	}

	// Asked when the holder's card has the same number as another card (a clash,
	// which normally cancels both). Return true and the holder's card is NOT
	// cancelled by that card. (The other card is still cancelled.)
	//   other          = the unit that played the other card
	//   otherIsEnemy   = true if that unit is on the other team
	public virtual bool IgnoresClash(Unit holder, Unit other, bool otherIsEnemy)
	{
		return false;
	}

	// Runs once after a battle is won. A holder who was knocked out has already
	// been put back on their feet with 1 HP when this runs.
	public virtual void OnBattleWon(Unit holder, BattleSystem battle)
	{
	}

	// Asked for EVERY card played (by anyone, either team) just before it takes
	// effect. Return the card's new STRENGTH: the damage, heal, shield, or
	// rounds of 강화/약화. Its SPEED and the clash check still use the printed
	// number. Return "strength" unchanged to do nothing.
	//   cardOwner    = who played the card
	//   ownerIsEnemy = true if they are on the other team from the holder
	//   strength     = the strength so far (other artifacts may have changed it)
	public virtual int ModifyCardStrength(Unit holder, Unit cardOwner, bool ownerIsEnemy, Card card, int strength)
	{
		return strength;
	}

	// The next two are coroutines (IEnumerator), so they can play an
	// animation (a heal, a hit) before the battle goes on. "yield break" =
	// "do nothing and finish at once".

	// Runs after one of the HOLDER's attacks hits (an attack card, or an
	// attack effect like 관통). hpDamage = how much got past the shield (0 if
	// the shield blocked it all).
	public virtual IEnumerator OnDealtDamage(Unit holder, Unit target, int hpDamage, BattleSystem battle)
	{
		yield break;
	}

	// Runs after an enemy's attack hits the HOLDER (even if a shield blocked it
	// all). hpDamage = how much got past the shield.
	public virtual IEnumerator OnHitByAttack(Unit holder, Unit attacker, int hpDamage, BattleSystem battle)
	{
		yield break;
	}
}
