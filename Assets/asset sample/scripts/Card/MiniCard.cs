using UnityEngine;
using UnityEngine.UI;

// WHAT THIS FILE IS
// A small, read-only picture of one card, built by code: a colored card
// with its number, its effect's icon (if it has one) and a caption. It can't
// be clicked. Used to show an enemy's revealed card next to its panel (see
// RevealCardAbility and BattleSystem.ShowRevealedCard).
//
// It is a static class (like UIBuilder): call MiniCard.Create(...) and it
// hands back the new object, which you can move or Destroy later.
public static class MiniCard
{
	public static GameObject Create(Transform parent, Card card, Font font, Vector2 size,
		Color attackColor, string attackCaption)
	{
		bool isAttack = card.IsAttack;
		Color tint = isAttack ? attackColor : card.effect.color;

		Image frame = UIBuilder.CreateImage(parent, "Revealed Card", tint);
		frame.raycastTarget = false; // never blocks clicks on the panel under it
		frame.rectTransform.sizeDelta = size;

		// A dark border, like the cards in the hand.
		Outline outline = frame.gameObject.AddComponent<Outline>();
		outline.effectColor = new Color(0.15f, 0.12f, 0.1f, 1f);
		outline.effectDistance = new Vector2(2f, -2f);

		Color dark = new Color(0.15f, 0.12f, 0.1f);
		bool showIcon = !isAttack && card.effect.icon != null;

		// The number: big in the middle, or small in the top-left corner when
		// the icon takes the middle (the same layout as CardView).
		Text number = UIBuilder.CreateText(frame.transform, "Number", card.number.ToString(), font,
			Mathf.RoundToInt(size.y * (showIcon ? 0.2f : 0.4f)));
		number.color = dark;
		if (showIcon)
			UIBuilder.SetAnchors(number.rectTransform, new Vector2(0.03f, 0.74f), new Vector2(0.4f, 0.99f),
				Vector2.zero, Vector2.zero);
		else
			UIBuilder.SetAnchors(number.rectTransform, new Vector2(0f, 0.3f), Vector2.one,
				Vector2.zero, Vector2.zero);

		if (showIcon)
		{
			Image icon = UIBuilder.CreateImage(frame.transform, "Icon", Color.white);
			icon.sprite = card.effect.icon;
			icon.preserveAspect = true;
			icon.raycastTarget = false;
			UIBuilder.SetAnchors(icon.rectTransform, new Vector2(0.15f, 0.3f), new Vector2(0.85f, 0.8f),
				Vector2.zero, Vector2.zero);
		}

		// The caption at the bottom: "공격" or the effect's name.
		Text caption = UIBuilder.CreateText(frame.transform, "Caption", isAttack ? attackCaption : card.EffectName,
			font, Mathf.RoundToInt(size.y * 0.15f));
		caption.color = dark;
		UIBuilder.SetAnchors(caption.rectTransform, Vector2.zero, new Vector2(1f, 0.3f), Vector2.zero, Vector2.zero);

		return frame.gameObject;
	}
}
