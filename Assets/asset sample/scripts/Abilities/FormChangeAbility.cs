using System.Collections.Generic;
using UnityEngine;

// WHAT THIS FILE IS
// An ability kind: the owner switches FORM every round, going through the
// Forms list in order and starting again at the top (with two forms: A, B,
// A, B...). Each form changes how much damage the owner deals and takes.
// The first round of every battle uses the first form.
//
// Example (애니마): form "애니마" takes half damage but deals half damage
// (a tank), form "애니무스" does the opposite (a damage dealer).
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

	public List<Form> forms = new List<Form>();

	// The constructor only sets STARTING values for a brand-new asset.
	public FormChangeAbility()
	{
		abilityName = "형태 변화";
		description = "매 라운드 형태가 바뀝니다.";
	}

	// The form for a round: round 1 = forms[0], round 2 = forms[1], and so on,
	// wrapping round to the start. null if the list is empty.
	public Form FormFor(int round)
	{
		if (forms.Count == 0)
			return null;

		// % = the remainder after dividing, so it counts 0, 1, 0, 1... for 2 forms.
		return forms[(Mathf.Max(1, round) - 1) % forms.Count];
	}

	public override void OnRoundStart(Unit owner, int round, BattleSystem battle)
	{
		Form form = FormFor(round);
		if (form == null)
			return;

		battle.AddLog("(" + owner.unitName + "의 형태: " + form.formName + ")");
		ShowPictureFor(owner, form);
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

	public override float DamageDealtMultiplier(Unit owner, int round)
	{
		Form form = FormFor(round);
		return form != null ? form.damageDealt : 1f;
	}

	public override float DamageTakenMultiplier(Unit owner, int round)
	{
		Form form = FormFor(round);
		return form != null ? form.damageTaken : 1f;
	}

	// On the HUD the owner's name is replaced by the form's name, in its color.
	public override string ShownName(Unit owner, int round)
	{
		Form form = FormFor(round);
		if (form == null)
			return "";

		// ColorUtility turns a Color into a hex code like "FF9933".
		return "<color=#" + ColorUtility.ToHtmlStringRGB(form.color) + ">" + form.formName + "</color>";
	}
}
