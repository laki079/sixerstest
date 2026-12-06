using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// WHAT THIS FILE IS
// One small icon for an ARTIFACT or an EFFECT. It shows the Icon picture,
// or (if there is none) a coloured square with a letter: the first letter of
// an artifact's name, or ★ for an effect. While the mouse is over it, a
// box with the name, the holder and the description appears (see
// ArtifactTooltip). Used by the map and the battle screen.
//
// You don't add this by hand: call ArtifactIcon.Create (artifacts) or
// ArtifactIcon.CreateForEffect from code.
//
// IPointerEnterHandler / IPointerExitHandler are "interfaces": promises that
// this class has OnPointerEnter and OnPointerExit. The EventSystem (the same
// thing that makes Buttons clickable) calls them when the mouse moves on or off
// this object, so no mouse-reading code is needed here.
public class ArtifactIcon : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
	// The color of the square when an artifact has no Icon picture.
	public static readonly Color FallbackColor = new Color(0.95f, 0.82f, 0.45f);

	// The same for an effect (a stronger gold).
	public static readonly Color EffectFallbackColor = new Color(1f, 0.85f, 0.3f);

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

	// Makes an effect icon inside "parent" (same inputs as Create).
	public static ArtifactIcon CreateForEffect(RectTransform parent, CardEffect effect, string holderName,
		Font font, float size, Vector2 position)
	{
		string tooltip = "<b>" + effect.DisplayName + "</b>  (" + holderName + ", 효과)\n" + effect.description;

		return Build(parent, "Effect " + effect.DisplayName, effect.icon, EffectFallbackColor, "★",
			tooltip, font, size, position);
	}

	// Makes any other hoverable icon (used for the status icons over units, see
	// StatusIconRow). "tooltip" is the whole hover text, rich text allowed.
	public static ArtifactIcon CreateCustom(RectTransform parent, string objectName, Sprite sprite,
		Color fallbackColor, string fallbackLetter, string tooltip, Font font, float size, Vector2 position)
	{
		return Build(parent, objectName, sprite, fallbackColor, fallbackLetter, tooltip, font, size, position);
	}

	// The shared part: builds the icon object (pieces from UIBuilder).
	static ArtifactIcon Build(RectTransform parent, string objectName, Sprite sprite, Color fallbackColor,
		string fallbackLetter, string tooltip, Font font, float size, Vector2 position)
	{
		// With a picture the square is white (= the picture's own colors).
		Image image = UIBuilder.CreateImage(parent, objectName, sprite != null ? Color.white : fallbackColor);
		image.raycastTarget = true; // needed so the mouse "hits" it
		GameObject go = image.gameObject;

		RectTransform rt = image.rectTransform;
		rt.anchorMin = new Vector2(0f, 1f);
		rt.anchorMax = new Vector2(0f, 1f);
		rt.pivot = new Vector2(0f, 1f);
		rt.sizeDelta = new Vector2(size, size);
		rt.anchoredPosition = position;

		if (sprite != null)
		{
			image.sprite = sprite;
			image.preserveAspect = true;
		}
		else
		{
			// The letter in the middle of the square.
			Text letter = UIBuilder.CreateText(go.transform, "Letter", fallbackLetter, font,
				Mathf.RoundToInt(size * 0.55f));
			UIBuilder.Fill(letter.rectTransform);
			letter.color = new Color(0.15f, 0.1f, 0.05f);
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
