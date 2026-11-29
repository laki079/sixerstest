using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// WHAT THIS FILE IS
// One small icon for an ARTIFACT or a SPECIAL CARD. It shows the Icon picture,
// or (if there is none) a coloured square with a letter: the first letter of
// an artifact's name, or ★ for a special card. While the mouse is over it, a
// box with the name, the holder and the description appears (see
// ArtifactTooltip). Used by the map and the battle screen.
//
// You don't add this by hand: call ArtifactIcon.Create (artifacts) or
// ArtifactIcon.CreateForSpecialCard from code.
//
// IPointerEnterHandler / IPointerExitHandler are "interfaces": promises that
// this class has OnPointerEnter and OnPointerExit. The EventSystem (the same
// thing that makes Buttons clickable) calls them when the mouse moves on or off
// this object, so no mouse-reading code is needed here.
public class ArtifactIcon : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
	// The color of the square when an artifact has no Icon picture.
	public static readonly Color FallbackColor = new Color(0.95f, 0.82f, 0.45f);

	// The same for a special card (a stronger gold, like special cards in the hand).
	public static readonly Color SpecialCardFallbackColor = new Color(1f, 0.85f, 0.3f);

	// What the hover box shows, already put together.
	private string tooltipText;
	private Font font;
	private int fontSize;

	// Makes an artifact icon inside "parent".
	//   size     = width and height in reference pixels
	//   position = where its top-left corner goes, measured from the parent's
	//              top-left corner (x to the right, y DOWN is negative)
	public static ArtifactIcon Create(RectTransform parent, Artifact artifact, string holderName,
		Font font, float size, Vector2 position)
	{
		string letter = string.IsNullOrEmpty(artifact.artifactName) ? "?" : artifact.artifactName.Substring(0, 1);

		// <b>...</b> = bold (rich text). "\n" = a new line.
		string tooltip = "<b>" + artifact.artifactName + "</b>  (" + holderName + ")\n" + artifact.description;

		return Build(parent, "Artifact " + artifact.artifactName, artifact.icon, FallbackColor, letter,
			tooltip, font, size, position);
	}

	// Makes a special card icon inside "parent" (same inputs as Create).
	public static ArtifactIcon CreateForSpecialCard(RectTransform parent, SpecialCard card, string holderName,
		Font font, float size, Vector2 position)
	{
		string tooltip = "<b>★ " + card.DisplayName + "</b>  (" + holderName + ", 특수 카드)\n" + card.description;

		return Build(parent, "Special " + card.DisplayName, card.icon, SpecialCardFallbackColor, "★",
			tooltip, font, size, position);
	}

	// The shared part: builds the icon object.
	static ArtifactIcon Build(RectTransform parent, string objectName, Sprite sprite, Color fallbackColor,
		string fallbackLetter, string tooltip, Font font, float size, Vector2 position)
	{
		GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
		go.transform.SetParent(parent, false);

		RectTransform rt = (RectTransform)go.transform;
		rt.anchorMin = new Vector2(0f, 1f);
		rt.anchorMax = new Vector2(0f, 1f);
		rt.pivot = new Vector2(0f, 1f);
		rt.sizeDelta = new Vector2(size, size);
		rt.anchoredPosition = position;

		Image image = go.GetComponent<Image>();
		image.raycastTarget = true; // needed so the mouse "hits" it

		if (sprite != null)
		{
			image.sprite = sprite;
			image.preserveAspect = true;
		}
		else
		{
			image.color = fallbackColor;

			// The letter in the middle of the square.
			GameObject letterObject = new GameObject("Letter", typeof(RectTransform), typeof(Text));
			letterObject.transform.SetParent(go.transform, false);

			RectTransform letterRect = (RectTransform)letterObject.transform;
			letterRect.anchorMin = Vector2.zero;
			letterRect.anchorMax = Vector2.one;
			letterRect.offsetMin = Vector2.zero;
			letterRect.offsetMax = Vector2.zero;

			Text letter = letterObject.GetComponent<Text>();
			letter.font = font;
			letter.fontSize = Mathf.RoundToInt(size * 0.55f);
			letter.alignment = TextAnchor.MiddleCenter;
			letter.color = new Color(0.15f, 0.1f, 0.05f);
			letter.text = fallbackLetter;
			letter.raycastTarget = false;
		}

		ArtifactIcon icon = go.AddComponent<ArtifactIcon>();
		icon.tooltipText = tooltip;
		icon.font = font;
		icon.fontSize = 24;
		return icon;
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		ArtifactTooltip.Show((RectTransform)transform, tooltipText, font, fontSize);
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		ArtifactTooltip.Hide();
	}

	// If the icon disappears while the mouse is on it (for example the screen is
	// rebuilt), hide the box too, so it doesn't stay stuck on screen.
	void OnDisable()
	{
		ArtifactTooltip.Hide();
	}
}
