using UnityEngine;
using UnityEngine.UI;

// WHAT THIS FILE IS
// A number that pops up over a unit when something happens to it ("-5" in red
// for damage, "+3" in green for a heal, "방어막 +4" in blue for a shield, "막음"
// when a shield stopped a whole attack). It grows in, floats upward, fades
// away and then deletes itself.
//
// You don't add this by hand: BattleSystem calls ShowFloatingNumber, which
// calls Create. Like StatusIconRow, the unit is a sprite in the WORLD and the
// number is UI on the Canvas, so the unit's position is turned into a screen
// point and then into a Canvas position (once, when the number appears).
//
// It uses normal (scaled) time, so a faster battle speed makes it faster too.
public class FloatingNumber : MonoBehaviour
{
	private RectTransform rect;
	private Text text;
	private Outline outline;
	private Vector2 start;
	private float rise;
	private float duration;
	private float age;

	// Makes one floating number for "unit" on the Canvas "canvasRoot".
	//   label    = what it says, color = its color
	//   fontSize = how big, rise = how far it floats up (reference pixels)
	//   duration = seconds until it is gone, offset = moved by this from the
	//              middle of the unit's picture
	public static FloatingNumber Create(Unit unit, RectTransform canvasRoot, string label, Color color,
		Font font, int fontSize, float rise, float duration, Vector2 offset)
	{
		Camera worldCamera = Camera.main;
		Canvas canvas = canvasRoot.GetComponent<Canvas>();
		if (unit == null || worldCamera == null || canvas == null)
			return null;

		// The middle of the unit's visible pictures (or its position, if none).
		Bounds bounds;
		Vector3 middle = StatusIconRow.VisibleBounds(unit, out bounds) ? bounds.center : unit.transform.position;
		Vector3 screenPoint = worldCamera.WorldToScreenPoint(middle);

		// "Screen Space - Overlay" canvases need no camera; the others use their own.
		Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
		Vector2 local;
		if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRoot, screenPoint, uiCamera, out local))
			return null;

		Text text = UIBuilder.CreateText(canvasRoot, "Floating " + label, label, font, fontSize);
		text.color = color;
		text.fontStyle = FontStyle.Bold;
		text.raycastTarget = false; // never block clicks
		text.horizontalOverflow = HorizontalWrapMode.Overflow;
		text.verticalOverflow = VerticalWrapMode.Overflow;

		// A dark edge so the number reads on any background.
		Outline outline = text.gameObject.AddComponent<Outline>();
		outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
		outline.effectDistance = new Vector2(3f, -3f);

		// A little random sideways shift, so two numbers on one unit don't
		// sit exactly on top of each other.
		Vector2 jitter = new Vector2(Random.Range(-30f, 30f), 0f);

		RectTransform rect = text.rectTransform;
		rect.anchorMin = new Vector2(0.5f, 0.5f);
		rect.anchorMax = new Vector2(0.5f, 0.5f);
		rect.sizeDelta = new Vector2(400f, fontSize * 1.5f);
		rect.anchoredPosition = local + offset + jitter;

		// Drawn last = on top of the HUD panels and icons.
		rect.SetAsLastSibling();

		FloatingNumber number = text.gameObject.AddComponent<FloatingNumber>();
		number.rect = rect;
		number.text = text;
		number.outline = outline;
		number.start = rect.anchoredPosition;
		number.rise = rise;
		number.duration = Mathf.Max(0.1f, duration);
		number.Update(); // start at the right size right away
		return number;
	}

	void Update()
	{
		age += Time.deltaTime;
		float t = Mathf.Clamp01(age / duration); // 0 at the start, 1 at the end

		// Float up fast at first, then slow down ("ease out").
		float eased = 1f - (1f - t) * (1f - t);
		rect.anchoredPosition = start + new Vector2(0f, rise * eased);

		// Pop: start big, settle to normal size in the first 15%.
		float pop = t < 0.15f ? Mathf.Lerp(1.6f, 1f, t / 0.15f) : 1f;
		rect.localScale = Vector3.one * pop;

		// Fully visible for the first 60%, then fade out.
		float alpha = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
		SetAlpha(text, alpha);
		Color edge = outline.effectColor;
		edge.a = 0.9f * alpha;
		outline.effectColor = edge;

		if (t >= 1f)
			Destroy(gameObject);
	}

	static void SetAlpha(Text text, float alpha)
	{
		Color color = text.color;
		color.a = alpha;
		text.color = color;
	}
}
