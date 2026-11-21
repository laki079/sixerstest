using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// WHAT THIS FILE IS
// One small artifact icon. It shows the artifact's Icon picture, or (if it has
// none) a gold square with the first letter of its name. While the mouse is
// over it, a box with the name, the holder and the description appears (see
// ArtifactTooltip). Used by the map and the battle screen.
//
// You don't add this by hand: call ArtifactIcon.Create from code.
//
// IPointerEnterHandler / IPointerExitHandler are "interfaces": promises that
// this class has OnPointerEnter and OnPointerExit. The EventSystem (the same
// thing that makes Buttons clickable) calls them when the mouse moves on or off
// this object, so no mouse-reading code is needed here.
public class ArtifactIcon : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
	// The color of the square when the artifact has no Icon picture.
	public static readonly Color FallbackColor = new Color(0.95f, 0.82f, 0.45f);

	private Artifact artifact;
	private string holderName;
	private Font font;
	private int fontSize;

	// Makes an icon inside "parent".
	//   size     = width and height in reference pixels
	//   position = where its top-left corner goes, measured from the parent's
	//              top-left corner (x to the right, y DOWN is negative)
	public static ArtifactIcon Create(RectTransform parent, Artifact artifact, string holderName,
		Font font, float size, Vector2 position)
	{
		GameObject go = new GameObject("Artifact " + artifact.artifactName, typeof(RectTransform), typeof(Image));
		go.transform.SetParent(parent, false);

		RectTransform rt = (RectTransform)go.transform;
		rt.anchorMin = new Vector2(0f, 1f);
		rt.anchorMax = new Vector2(0f, 1f);
		rt.pivot = new Vector2(0f, 1f);
		rt.sizeDelta = new Vector2(size, size);
		rt.anchoredPosition = position;

		Image image = go.GetComponent<Image>();
		image.raycastTarget = true; // needed so the mouse "hits" it

		if (artifact.icon != null)
		{
			image.sprite = artifact.icon;
			image.preserveAspect = true;
		}
		else
		{
			image.color = FallbackColor;

			// The first letter of the name, in the middle of the square.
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
			letter.text = string.IsNullOrEmpty(artifact.artifactName) ? "?" : artifact.artifactName.Substring(0, 1);
			letter.raycastTarget = false;
		}

		ArtifactIcon icon = go.AddComponent<ArtifactIcon>();
		icon.artifact = artifact;
		icon.holderName = holderName;
		icon.font = font;
		icon.fontSize = 24;
		return icon;
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		// <b>...</b> = bold (rich text). "\n" = a new line.
		string content = "<b>" + artifact.artifactName + "</b>  (" + holderName + ")\n" + artifact.description;
		ArtifactTooltip.Show((RectTransform)transform, content, font, fontSize);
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
