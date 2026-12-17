using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// WHAT THIS FILE IS
// An ability kind (꽃잎) for the layer 1 boss. The boss is a flower with one
// petal per entry in "Petals" (6 by default). The petal at the TOP of its
// picture is the CURRENT petal (its "form"), and that petal's effect is ON for
// as long as it stays at the top, however long that is:
//   - petal 1 is at the top when the battle starts;
//   - every time the boss loses another 1/6 of its max HP (with 6 petals), the
//     top petal falls (its effect stops), the picture turns by "Degrees Per
//     Petal" so the next petal is at the top, and THAT petal's effect starts.
// The boss's panel shows the current petal's name in its color.
//
// With 6 petals and 72 HP: petal 1 from the start, then petals 2-6 from 60,
// 48, 36, 24 and 12 HP. The last petal stays on until the boss is beaten.
// A big hit can drop several petals at once. Healing does not bring petals back.
//
// The petals are listed in order, starting with the one at the top of the
// picture. Each one picks an effect from PetalEffect below.
[CreateAssetMenu(fileName = "NewPetals", menuName = "Battle/Ability/Petals")]
public class PetalAbility : CharacterAbility
{
	// What a petal does while it is at the top. "Amount" (on the petal) means:
	public enum PetalEffect
	{
		BossDamageUp,     // the boss's attacks deal 강화 damage (Battle System's Damage Up Multiplier). Amount not used
		BossShield,       // the boss gets a shield of Amount at the start of every round
		BossHeal,         // the boss heals Amount HP at the end of every round
		BossBonusDamage,  // the boss's attacks deal +Amount
		PartyDamageDown,  // the party's attacks deal 약화 damage (Damage Down Multiplier). Amount not used
		PartyDamage,      // every living party member takes Amount damage at the end of every round
		BossNoWhiff       // the boss's cards never whiff. Amount not used
		// Add new effects at the END: Unity saves the choice as a number, so
		// putting one in the middle would change the petals already set up.
	}

	// One petal. [System.Serializable] lets Unity show it in the Inspector list.
	[System.Serializable]
	public class Petal
	{
		public string petalName = "꽃잎";
		public Color color = Color.white;  // its color on the panel and floating name
		public PetalEffect effect;
		public int amount = 2;
	}

	public List<Petal> petals = new List<Petal>();

	// How far the picture turns after each petal falls, in degrees.
	// -60 = clockwise (with 6 petals the next one, to the left of the top,
	// comes up). Use 60 to turn the other way.
	public float degreesPerPetal = -60f;

	// How long the turn takes, in seconds (0 = at once).
	public float turnTime = 0.6f;

	// The name of the child object whose picture turns. "" = the first child
	// with a SpriteRenderer (the boss's picture).
	public string pictureName = "";

	// The constructor only sets STARTING values for a brand-new asset.
	public PetalAbility()
	{
		abilityName = "꽃잎";
		description = "맨 위의 꽃잎의 효과가 그 꽃잎이 떨어질 때까지 계속됩니다. 체력을 1/6 잃을 때마다 꽃잎이 하나 떨어집니다.";

		petals.Add(new Petal { petalName = "붉은 꽃잎", color = new Color(1f, 0.35f, 0.35f), effect = PetalEffect.BossDamageUp, amount = 0 });
		petals.Add(new Petal { petalName = "노란 꽃잎", color = new Color(1f, 0.9f, 0.4f), effect = PetalEffect.PartyDamage, amount = 2 });
		petals.Add(new Petal { petalName = "초록 꽃잎", color = new Color(0.45f, 1f, 0.45f), effect = PetalEffect.BossHeal, amount = 4 });
		petals.Add(new Petal { petalName = "청록 꽃잎", color = new Color(0.4f, 1f, 1f), effect = PetalEffect.PartyDamageDown, amount = 0 });
		petals.Add(new Petal { petalName = "푸른 꽃잎", color = new Color(0.45f, 0.6f, 1f), effect = PetalEffect.BossShield, amount = 6 });
		petals.Add(new Petal { petalName = "보라 꽃잎", color = new Color(0.75f, 0.45f, 1f), effect = PetalEffect.BossNoWhiff, amount = 0 });
	}

	// ---------- WHICH PETAL IS CURRENT ----------

	// How many petals have fallen in this battle = the number of the current
	// petal (0 = petal 1). Kept in the battle's ability counter, NOT in a field
	// here (one asset may sit on many units).
	int Fallen(Unit owner, BattleSystem battle)
	{
		return battle.AbilityCounter(owner);
	}

	// The petal STAGE: 1 while petal 1 is on top, 2 after one petal fell, and
	// so on up to the number of petals. Used by PetalStageAttackEffect.
	public int Stage(Unit owner, BattleSystem battle)
	{
		return Mathf.Clamp(Fallen(owner, battle) + 1, 1, Mathf.Max(1, petals.Count));
	}

	// The petal at the top right now, or null (no petals, or the boss is down:
	// a beaten boss's petal does nothing any more).
	Petal Current(Unit owner, BattleSystem battle)
	{
		if (petals.Count == 0 || owner.IsDead())
			return null;
		return petals[Mathf.Min(Fallen(owner, battle), petals.Count - 1)];
	}

	// True if the current petal has this effect.
	bool IsActive(Unit owner, PetalEffect effect, BattleSystem battle)
	{
		Petal petal = Current(owner, battle);
		return petal != null && petal.effect == effect;
	}

	// How many petals SHOULD have fallen at the owner's HP right now.
	int ShouldHaveFallen(Unit owner)
	{
		int count = petals.Count;
		if (count == 0 || owner.maxHP <= 0)
			return 0;

		// Whole-number math: with 72 max HP and 6 petals, every 12 HP lost = 1.
		int lost = owner.maxHP - owner.currentHP;
		int fallen = (lost * count) / owner.maxHP;

		// The last petal never falls while the boss stands.
		return Mathf.Min(fallen, count - 1);
	}

	// ---------- MOMENTS ----------

	// Battle start: petal 1 (at the top) wakes up. (Its round-start shield,
	// if it has one, comes from OnRoundStart just after.)
	public override IEnumerator OnBattleStart(Unit owner, BattleSystem battle)
	{
		if (petals.Count > 0)
			yield return WakePetal(owner, 0, false, battle);
	}

	public override IEnumerator OnDamaged(Unit owner, BattleSystem battle)
	{
		// Drop petals one by one until the count matches the HP.
		while (!owner.IsDead() && Fallen(owner, battle) < ShouldHaveFallen(owner))
		{
			Petal fallen = petals[Fallen(owner, battle)];
			int next = battle.AddAbilityCounter(owner, 1); // the new current petal

			battle.Announce(owner.unitName + "의 " + fallen.petalName + "이(가) 떨어졌습니다!",
				"(" + abilityName + ": " + owner.unitName + "의 " + fallen.petalName + "이(가) 떨어졌습니다. 효과가 사라집니다)");

			// Turn the picture so the next petal is at the top, then it wakes up.
			yield return TurnPicture(owner, battle);
			yield return WakePetal(owner, next, true, battle);
		}
	}

	// Start of every round: the shield petal adds its shield. Shields now stack
	// and stay, so a long blue phase builds up a big shield.
	public override void OnRoundStart(Unit owner, int round, BattleSystem battle)
	{
		Petal petal = Current(owner, battle);
		if (petal == null || petal.effect != PetalEffect.BossShield || petal.amount <= 0)
			return;

		owner.AddShield(petal.amount);
		battle.RefreshHUD(owner);
		battle.ShowShieldNumber(owner, petal.amount);
		battle.AddLog("(" + petal.petalName + ": " + owner.unitName + "이(가) " + petal.amount + "의 방어막을 얻었습니다)");
	}

	// End of every round: the heal petal heals the boss, the damage petal hurts
	// the whole party.
	public override IEnumerator OnRoundEnd(Unit owner, BattleSystem battle)
	{
		Petal petal = Current(owner, battle);
		if (petal == null || petal.amount <= 0)
			yield break;

		if (petal.effect == PetalEffect.BossHeal && owner.currentHP < owner.maxHP)
			yield return battle.ApplyHeal(owner, owner, petal.amount);

		if (petal.effect == PetalEffect.PartyDamage)
		{
			// "new List<Unit>(...)" = a copy, because the list could change while we loop.
			foreach (Unit member in new List<Unit>(battle.LivingEnemiesOf(owner)))
			{
				if (!member.IsDead())
					yield return battle.ApplyDirectDamage(owner, member, petal.amount, petal.petalName);
			}
		}
	}

	// 강화 (boss attacks) and 약화 (party attacks) while those petals are on top.
	public override float AnyDamageMultiplier(Unit owner, Unit attacker, Unit defender, BattleSystem battle)
	{
		if (attacker == owner && IsActive(owner, PetalEffect.BossDamageUp, battle))
			return battle.damageUpMultiplier;

		// "!=" between two true/false values = "they are on different teams".
		bool attackerIsFoe = battle.IsPartyMember(attacker) != battle.IsPartyMember(owner);
		if (attackerIsFoe && IsActive(owner, PetalEffect.PartyDamageDown, battle))
			return battle.damageDownMultiplier;

		return 1f;
	}

	public override int BonusDamage(Unit owner, Unit attacker, Unit defender, BattleSystem battle)
	{
		if (attacker != owner || !IsActive(owner, PetalEffect.BossBonusDamage, battle))
			return 0;
		return Current(owner, battle).amount;
	}

	public override bool IgnoresClash(Unit owner, Unit other, BattleSystem battle)
	{
		return IsActive(owner, PetalEffect.BossNoWhiff, battle);
	}

	// The panel: the boss's name, then the current petal's name in its color.
	public override string ShownName(Unit owner, BattleSystem battle)
	{
		Petal petal = Current(owner, battle);
		if (petal == null)
			return "";

		// ColorUtility.ToHtmlStringRGB turns a Color into hex text like "FF5959".
		return owner.unitName + " <color=#" + ColorUtility.ToHtmlStringRGB(petal.color) + ">" + petal.petalName + "</color>";
	}

	// ---------- A PETAL WAKES UP ----------

	// The petal number "index" (0 = petal 1) is now at the top: say what it
	// does. midRound = it woke up during a round (a petal just fell), so a
	// shield petal gives its shield at once for the rest of this round.
	IEnumerator WakePetal(Unit owner, int index, bool midRound, BattleSystem battle)
	{
		Petal petal = petals[index];
		battle.ShowFloatingNumber(owner, petal.petalName, petal.color);
		battle.RefreshDamageEffectHUD(owner); // the panel shows the new petal

		string what = Describe(owner, petal, battle);
		battle.Announce(petal.petalName + "의 힘! " + what,
			"(" + abilityName + " " + (index + 1) + "/" + petals.Count + ": " + petal.petalName + " - " + what + ")");

		if (midRound && petal.effect == PetalEffect.BossShield && petal.amount > 0)
			yield return battle.ApplyShield(owner, owner, petal.amount);
		else
			yield return new WaitForSeconds(1f); // time to read it
	}

	// What a petal does, in one Korean sentence for the message box and log.
	string Describe(Unit owner, Petal petal, BattleSystem battle)
	{
		string name = owner.unitName;
		switch (petal.effect)
		{
			case PetalEffect.BossDamageUp:
				return name + "의 공격 피해가 " + Mathf.RoundToInt(battle.damageUpMultiplier * 100f) + "%가 됩니다.";
			case PetalEffect.BossShield:
				return "매 라운드 시작에 " + name + "이(가) " + petal.amount + "의 방어막을 얻습니다.";
			case PetalEffect.BossHeal:
				return "매 라운드 끝에 " + name + "의 체력이 " + petal.amount + " 회복됩니다.";
			case PetalEffect.BossBonusDamage:
				return name + "의 공격 피해가 +" + petal.amount + " 됩니다.";
			case PetalEffect.PartyDamageDown:
				return "파티의 공격 피해가 " + Mathf.RoundToInt(battle.damageDownMultiplier * 100f) + "%가 됩니다.";
			case PetalEffect.PartyDamage:
				return "매 라운드 끝에 파티 전원이 " + petal.amount + "의 피해를 입습니다.";
			case PetalEffect.BossNoWhiff:
				return name + "의 카드는 같은 숫자와 부딪혀도 빗나가지 않습니다.";
		}
		return "";
	}

	// ---------- TURNING THE PICTURE ----------

	// Turns the boss's picture by Degrees Per Petal, smoothly over Turn Time.
	IEnumerator TurnPicture(Unit owner, BattleSystem battle)
	{
		Transform picture = FindPicture(owner);
		if (picture == null)
			yield break;

		// Quaternion = Unity's way of storing a rotation. Euler(0, 0, z) = a
		// turn of z degrees around the axis pointing out of the screen.
		Quaternion from = picture.localRotation;
		Quaternion to = from * Quaternion.Euler(0f, 0f, degreesPerPetal);

		if (turnTime <= 0f || !battle.AnimationsOn)
		{
			picture.localRotation = to;
			yield break;
		}

		float time = 0f;
		while (time < turnTime)
		{
			time += Time.deltaTime;
			float t = Mathf.Clamp01(time / turnTime);
			float eased = t * t * (3f - 2f * t); // "smoothstep": slow start and end
			picture.localRotation = Quaternion.Slerp(from, to, eased);
			yield return null; // wait one frame
		}
		picture.localRotation = to;
	}

	Transform FindPicture(Unit owner)
	{
		foreach (SpriteRenderer sprite in owner.GetComponentsInChildren<SpriteRenderer>(true))
		{
			if (sprite.transform == owner.transform)
				continue; // never turn the unit itself (its HUD position and animations use it)

			if (string.IsNullOrEmpty(pictureName) || sprite.gameObject.name == pictureName)
				return sprite.transform;
		}
		return null;
	}
}
