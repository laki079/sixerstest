using UnityEngine;
using UnityEngine.UI;

// WHAT THIS FILE IS
// A small card at the top-middle of the battle screen (right under the log
// button) that shows which card NUMBER is being played right now while a
// round plays out: 1, then 2, then 3... Every time the number changes it
// gives a little "pop", so the player sees the timing move on.
// It is hidden while the party is choosing cards.
//
// You don't add this by hand: BattleSystem makes it (Create) and tells it what
// to show (Show / Hide). Its settings are on BattleSystem ("Timing card").
public class TimingCard : MonoBehaviour
{
	private RectTransform rect;
	private Text numberText;
	private int shownNumber = int.MinValue;

	// How long the "pop" lasts, in seconds (battle speed applies).
	private const float PopTime = 0.25f;
	private float popTimer = PopTime;

	// Makes the (hidden) card on the Canvas "canvasRoot".
	//   below    = the object to sit under (the log button); null = the top of the screen
	//   gap      = the space between "below" (or the screen's top edge) and the card
	public static TimingCard Create(RectTransform canvasRoot, RectTransform below, Font font, Vector2 size,
		float gap, Color color, string caption)
	{
		Image frame = UIBuilder.CreateImage(canvasRoot, "Timing Card", color);
		frame.raycastTarget = false; // never blocks clicks
		RectTransform rt = frame.rectTransform;
		rt.sizeDelta = size;

		// A dark border, like the cards in the hand.
		Outline outline = frame.gameObject.AddComponent<Outline>();
		outline.effectColor = new Color(0.15f, 0.12f, 0.1f, 1f);
		outline.effectDistance = new Vector2(2f, -2f);

		Color dark = new Color(0.15f, 0.12f, 0.1f);

		// The small caption at the top ("순서").
		Text label = UIBuilder.CreateText(frame.transform, "Caption", caption, font, Mathf.RoundToInt(size.y * 0.16f));
		label.color = dark;
		label.raycastTarget = false;
		UIBuilder.SetAnchors(label.rectTransform, new Vector2(0f, 0.72f), Vector2.one, Vector2.zero, Vector2.zero);

		// The big number in the rest of the card.
		Text number = UIBuilder.CreateText(frame.transform, "Number", "", font, Mathf.RoundToInt(size.y * 0.5f));
		number.color = dark;
		number.raycastTarget = false;
		UIBuilder.SetAnchors(number.rectTransform, Vector2.zero, new Vector2(1f, 0.75f), Vector2.zero, Vector2.zero);

		// Where it sits: the top edge of the card just under "below".
		rt.pivot = new Vector2(0.5f, 1f);
		if (below != null)
		{
			// GetWorldCorners gives the 4 corners in the world: 0 = bottom-left,
			// 3 = bottom-right. Their middle is the bottom-centre of "below",
			// which InverseTransformPoint turns into a point on the Canvas.
			Vector3[] corners = new Vector3[4];
			below.GetWorldCorners(corners);
			Vector3 bottomMiddle = (corners[0] + corners[3]) / 2f;
			Vector3 local = canvasRoot.InverseTransformPoint(bottomMiddle);

			rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
			rt.anchoredPosition = new Vector2(local.x, local.y - gap);
		}
		else
		{
			rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
			rt.anchoredPosition = new Vector2(0f, -gap);
		}

		TimingCard card = frame.gameObject.AddComponent<TimingCard>();
		card.rect = rt;
		card.numberText = number;
		frame.gameObject.SetActive(false);
		return card;
	}

	// Shows "number" (and pops if it is a new number).
	public void Show(int number)
	{
		gameObject.SetActive(true);

		if (number == shownNumber)
			return;

		shownNumber = number;
		numberText.text = number.ToString();
		popTimer = 0f;
	}

	// Hides the card (between rounds, and when the battle ends).
	public void Hide()
	{
		shownNumber = int.MinValue;
		gameObject.SetActive(false);
	}

	// The pop: a quick grow to 125% and back.
	void Update()
	{
		if (popTimer >= PopTime)
			return;

		popTimer += Time.deltaTime;
		float t = Mathf.Clamp01(popTimer / PopTime);

		// Mathf.Sin(t * PI) goes 0 -> 1 -> 0, so the card grows, then shrinks back.
		rect.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(t * Mathf.PI));
	}
}
