using System.Collections.Generic;
using UnityEngine;

// WHAT THIS FILE IS
// An ability kind: the owner starts every battle in the FIRST form of the
// Forms list. The numbers of the cards the owner plays are added up (attacks
// and effects; a card cancelled by a clash doesn't count), and the moment the
// total reaches "Card Total To Change" the owner switches to the SECOND form
// for the rest of the battle (once per battle). Each form changes how much
// damage the owner deals and takes. The HUD shows the progress, like "(17/30)".
//
// Example (애니마): form "애니마" takes half damage but deals half damage
// (a tank); after 30 she becomes "애니무스", who does the opposite (a dealer).
//
// The total and "already changed" are kept by BattleSystem (AbilityCounter,
// HasUsedAbility), never in this asset (one asset can sit on many units).
[CreateAssetMenu(fileName = "NewFormChange", menuName = "Battle/Ability/Form Change")]
public class FormChangeAbility : CharacterAbility
{
	// [System.Serializable] lets Unity show a small class like this one as a
	// fold-out group in the Inspector (each form is one entry of the list).
	[System.Serializable]
	public class Form
	{
		public string formName = "형태";

		// Damage the owner's attacks deal: 1.5 = 150%, 0.5 = half.
		public float damageDealt = 1f;

		// Damage the owner takes from attacks: 0.5 = half, 1.5 = 150%.
		public float damageTaken = 1f;

		// The color of the form's name, shown instead of the owner's name on the HUD.
		public Color color = Color.white;
	}

	// forms[0] = the starting form, forms[1] = the form after the change.
	public List<Form> forms = new List<Form>();

	// The total of played card numbers that makes the owner change form.
	public int cardTotalToChange = 30;

	// The color of the "(17/30)" progress after the name.
	public string progressColor = "#AAAAAA";

	// The constructor only sets STARTING values for a brand-new asset.
	public FormChangeAbility()
	{
		abilityName = "형태 변화";
		description = "낸 카드 숫자의 합이 30 이상이 되면 다음 형태로 변합니다. (전투마다 한 번)";
	}

	bool HasChanged(Unit owner, BattleSystem battle)
	{
		return battle.HasUsedAbility(owner);
	}

	// The owner's current form: the first one until the change, then the
	// second. null if the list is empty.
	public Form CurrentForm(Unit owner, BattleSystem battle)
	{
		if (forms.Count == 0)
			return null;

		int index = HasChanged(owner, battle) ? 1 : 0;
		return forms[Mathf.Min(index, forms.Count - 1)];
	}

	// Round 1: make sure the starting form's picture is the one showing.
	public override void OnRoundStart(Unit owner, int round, BattleSystem battle)
	{
		if (round != 1)
			return;

		Form form = CurrentForm(owner, battle);
		if (form == null)
			return;

		battle.AddLog("(" + owner.unitName + "의 형태: " + form.formName + ")");
		ShowPictureFor(owner, form);
	}

	// Adds the played card's number to the total, and changes form right away
	// when it reaches the goal.
	public override void OnCardPlayed(Unit owner, Card card, BattleSystem battle)
	{
		if (HasChanged(owner, battle) || forms.Count < 2)
			return;

		int total = battle.AddAbilityCounter(owner, card.number);
		if (total < cardTotalToChange)
		{
			battle.RefreshDamageEffectHUD(owner); // the "(17/30)" goes up
			return;
		}

		// The change: remembered for the rest of this battle.
		battle.MarkAbilityUsed(owner);
		Form form = CurrentForm(owner, battle);
		ShowPictureFor(owner, form);
		battle.RefreshDamageEffectHUD(owner);

		battle.Announce(owner.unitName + "이(가) " + form.formName + "(으)로 변했습니다!",
			"(" + abilityName + ": 낸 카드의 합 " + total + " → " + owner.unitName + "이(가) "
			+ form.formName + "(으)로 변했습니다)");
	}

	// Each form can have its own picture: a CHILD object of the character
	// prefab with exactly the form's name (for example children called
	// "애니마" and "애니무스"). The current form's child is switched on and the
	// other forms' children are switched off. Other children are left alone,
	// and a form with no matching child just changes nothing.
	void ShowPictureFor(Unit owner, Form current)
	{
		// "foreach (Transform child in ...)" goes through the direct children.
		foreach (Transform child in owner.transform)
		{
			// Exists = "is there a form with this child's name?"
			bool isFormPicture = forms.Exists(f => f.formName == child.name);
			if (isFormPicture)
				child.gameObject.SetActive(child.name == current.formName);
		}
	}

	public override float DamageDealtMultiplier(Unit owner, BattleSystem battle)
	{
		Form form = CurrentForm(owner, battle);
		return form != null ? form.damageDealt : 1f;
	}

	public override float DamageTakenMultiplier(Unit owner, BattleSystem battle)
	{
		Form form = CurrentForm(owner, battle);
		return form != null ? form.damageTaken : 1f;
	}

	// On the HUD the owner's name is replaced by the form's name, in its color.
	public override string ShownName(Unit owner, BattleSystem battle)
	{
		Form form = CurrentForm(owner, battle);
		if (form == null)
			return "";

		// ColorUtility turns a Color into a hex code like "FF9933".
		return "<color=#" + ColorUtility.ToHtmlStringRGB(form.color) + ">" + form.formName + "</color>";
	}

	// Before the change: how far along the total is, like "(17/30)".
	public override string HudNote(Unit owner, BattleSystem battle)
	{
		if (HasChanged(owner, battle) || forms.Count < 2)
			return "";

		return "<color=" + progressColor + ">(" + battle.AbilityCounter(owner) + "/" + cardTotalToChange + ")</color>";
	}
}
