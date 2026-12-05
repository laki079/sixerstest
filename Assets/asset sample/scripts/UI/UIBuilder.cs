using UnityEngine;
using UnityEngine.UI;

// WHAT THIS FILE IS
// Small building blocks for screens that are BUILT BY CODE (the map, the
// reward panel, the cards in the hand, artifact icons...). Before, each of
// those scripts had its own copy of "make a Text", "make a button" and so on.
// Now they all use these, so a fix or a change happens in one place.
//
// It is a "static class": you never add it to an object. You just call it,
// like UIBuilder.CreateText(...), from any script.
//
// Every method makes ONE new UI object under "parent" and hands it back, so
// the caller can still change anything (color, alignment...) afterwards.
public static class UIBuilder
{
	// The font to use: the one given, or Unity's built-in font if none was
	// given. (The built-in font has NO Korean letters, so always assign one.)
	public static Font FontOrDefault(Font font)
	{
		return font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
	}

	// A Text, centred, white, that never wraps or gets cut off, and never
	// catches the mouse (so a button underneath still gets the click).
	// Place it afterwards with Stretch or PlaceAt.
	public static Text CreateText(Transform parent, string objectName, string content, Font font, int size)
	{
		GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(Text));
		go.transform.SetParent(parent, false);

		Text text = go.GetComponent<Text>();
		text.font = FontOrDefault(font);
		text.fontSize = size;
		text.text = content;
		text.alignment = TextAnchor.MiddleCenter;
		text.color = Color.white;
		text.horizontalOverflow = HorizontalWrapMode.Overflow;
		text.verticalOverflow = VerticalWrapMode.Overflow;
		text.raycastTarget = false;

		return text;
	}

	// A plain colored rectangle (also used for pictures: set its sprite).
	public static Image CreateImage(Transform parent, string objectName, Color color)
	{
		GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
		go.transform.SetParent(parent, false);

		Image image = go.GetComponent<Image>();
		image.color = color;
		return image;
	}

	// A colored button with no label. "onClick" runs when it is clicked.
	// (Add a label with CreateText + Stretch if it needs one.)
	public static Button CreateButton(Transform parent, string objectName, Color color, System.Action onClick)
	{
		GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
		go.transform.SetParent(parent, false);

		Image image = go.GetComponent<Image>();
		image.color = color;

		Button button = go.GetComponent<Button>();
		button.targetGraphic = image;
		button.onClick.AddListener(() => onClick());
		return button;
	}

	// A button with a label, pinned to the TOP-RIGHT corner of its parent with
	// a 30-pixel gap (used for "게임 종료").
	public static Button CreateCornerButton(Transform parent, string objectName, string label, Font font,
		int fontSize, Vector2 size, Color color, Color textColor, System.Action onClick)
	{
		Button button = CreateButton(parent, objectName, color, onClick);

		RectTransform rt = (RectTransform)button.transform;
		rt.anchorMin = new Vector2(1f, 1f);
		rt.anchorMax = new Vector2(1f, 1f);
		rt.pivot = new Vector2(1f, 1f);
		rt.sizeDelta = size;
		rt.anchoredPosition = new Vector2(-30f, -30f);

		Text text = CreateText(button.transform, "Label", label, font, fontSize);
		Fill(text.rectTransform);
		text.color = textColor;

		return button;
	}

	// Makes "rt" fill its parent, minus the given offsets. offsetMin is the
	// gap at the left/bottom, offsetMax at the right/top (usually negative or 0),
	// like the Left/Bottom and Right/Top numbers on a stretched Rect Transform.
	public static void Stretch(RectTransform rt, Vector2 offsetMin, Vector2 offsetMax)
	{
		SetAnchors(rt, Vector2.zero, Vector2.one, offsetMin, offsetMax);
	}

	// Makes "rt" fill its parent completely.
	public static void Fill(RectTransform rt)
	{
		Stretch(rt, Vector2.zero, Vector2.zero);
	}

	// Gives "rt" a fixed size, with its centre "position" pixels away from the
	// middle of its parent.
	public static void PlaceAt(RectTransform rt, Vector2 position, Vector2 size)
	{
		rt.anchorMin = new Vector2(0.5f, 0.5f);
		rt.anchorMax = new Vector2(0.5f, 0.5f);
		rt.sizeDelta = size;
		rt.anchoredPosition = position;
	}

	// The general version: anchors (where in the parent, 0 = left/bottom,
	// 1 = right/top) and offsets (pixels from those anchors).
	public static void SetAnchors(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax,
		Vector2 offsetMin, Vector2 offsetMax)
	{
		rt.anchorMin = anchorMin;
		rt.anchorMax = anchorMax;
		rt.offsetMin = offsetMin;
		rt.offsetMax = offsetMax;
	}

	// The top Canvas above "from", or any Canvas in the scene if "from" isn't
	// inside one. null if the scene has no Canvas at all.
	public static RectTransform FindCanvasRoot(Component from)
	{
		Canvas canvas = from.GetComponentInParent<Canvas>();
		if (canvas == null)
			canvas = Object.FindAnyObjectByType<Canvas>();

		return canvas != null ? (RectTransform)canvas.rootCanvas.transform : null;
	}
}
