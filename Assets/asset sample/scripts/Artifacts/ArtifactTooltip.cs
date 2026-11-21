using UnityEngine;
using UnityEngine.UI;

// WHAT THIS FILE IS
// The small dark box that appears while the mouse is over an artifact icon,
// showing the artifact's name, who holds it, and its description. There is
// only ever one box: Show moves it and changes its text, Hide hides it.
// ArtifactIcon calls these; nothing else needs to.
public static class ArtifactTooltip
{
	// The box and its text. They belong to the current scene, so they are
	// destroyed when another scene loads. "box == null" is then true again
	// (Unity treats a destroyed object as null) and a new box is built.
	private static GameObject box;
	private static Text text;

	private const float Width = 440f;    // the box's width in reference pixels
	private const float Padding = 16f;   // space between the box edge and the text

	// Shows the box next to "target" (the icon), with the given text.
	public static void Show(RectTransform target, string content, Font font, int fontSize)
	{
		Canvas canvas = target.GetComponentInParent<Canvas>();
		if (canvas == null)
			return;

		RectTransform canvasRect = (RectTransform)canvas.rootCanvas.transform;

		if (box == null)
			Build(canvasRect);

		text.font = font;
		text.fontSize = fontSize;
		text.text = content;

		// Make it the last child so it is drawn on top of everything.
		box.transform.SetAsLastSibling();
		box.SetActive(true);

		// Size the box to fit the text. preferredHeight = how tall the text
		// wants to be at this width.
		RectTransform boxRect = (RectTransform)box.transform;
		float height = text.preferredHeight + Padding * 2f;
		boxRect.sizeDelta = new Vector2(Width, height);

		// Hang the box just below the icon. If the icon is on the right half of
		// the screen, the box grows to the LEFT so it stays on screen.
		bool onRightHalf = target.position.x > canvasRect.position.x;
		boxRect.pivot = new Vector2(onRightHalf ? 1f : 0f, 1f);

		// "position" is a world position, shared by both objects, so the box
		// can be put exactly on the icon's pivot (its top-left corner), then
		// moved down by the icon's height plus a small gap.
		boxRect.position = target.position;
		boxRect.anchoredPosition += new Vector2(0f, -target.rect.height - 8f);
	}

	// Hides the box (if it exists).
	public static void Hide()
	{
		if (box != null)
			box.SetActive(false);
	}

	// Builds the box once per scene.
	static void Build(RectTransform canvasRect)
	{
		box = new GameObject("ArtifactTooltip", typeof(RectTransform), typeof(Image));
		box.transform.SetParent(canvasRect, false);

		RectTransform boxRect = (RectTransform)box.transform;
		boxRect.anchorMin = new Vector2(0.5f, 0.5f);
		boxRect.anchorMax = new Vector2(0.5f, 0.5f);

		Image background = box.GetComponent<Image>();
		background.color = new Color(0.05f, 0.05f, 0.08f, 0.95f);
		background.raycastTarget = false; // never block the mouse, or it would flicker

		GameObject textObject = new GameObject("Text", typeof(RectTransform), typeof(Text));
		textObject.transform.SetParent(box.transform, false);

		RectTransform textRect = (RectTransform)textObject.transform;
		textRect.anchorMin = Vector2.zero;
		textRect.anchorMax = Vector2.one;
		textRect.offsetMin = new Vector2(Padding, Padding);
		textRect.offsetMax = new Vector2(-Padding, -Padding);

		text = textObject.GetComponent<Text>();
		text.color = Color.white;
		text.alignment = TextAnchor.UpperLeft;
		text.horizontalOverflow = HorizontalWrapMode.Wrap;
		text.verticalOverflow = VerticalWrapMode.Overflow;
		text.supportRichText = true; // for the <b>bold</b> name
		text.raycastTarget = false;
	}
}
