using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// =====================================================================
// WHAT THIS FILE IS
// The whole logic of the Map SCENE. It draws the Map asset as buttons
// (nodes) joined by lines, from the bottom row to the top, and lets the player
// pick where to go next:
//   - At the start, any node in the bottom row can be picked.
//   - After that, only the nodes listed in the current node's "Next Nodes".
// A Battle node loads the Battle scene with that node's Enemy Setup. Winning
// brings the player back here. An Empty node does nothing yet.
// Where the player is (and has been) is kept in RunMemory.
//
// SETUP IN THE EDITOR (in the Map scene)
//   - Add a Canvas (GameObject > UI > Canvas). Unity adds an EventSystem too.
//   - Add THIS component to the Canvas object.
//   - Fill in Map, your Korean Font, and the Battle Scene Name.
// The whole screen is built by code when the scene starts.
// =====================================================================
public class MapScreen : MonoBehaviour
{
	[Header("What to show")]
	public MapData map;

	// Optional: the party (the same asset the Battle and Loadout scenes use).
	// If set, each member's HP is shown in the top-left corner of the map.
	public PartyData partyData;

	// The font for the text. Drag your Hangul-capable font here.
	public Font font;

	// The Battle scene. It must be in File > Build Profiles > Scene List.
	public string battleSceneName = "SampleScene";

	// The Loadout scene, opened by Loadout nodes. Also in the Scene List.
	public string loadoutSceneName = "LoadoutScene";

	[Header("Text")]
	public string chooseText = "갈 곳을 선택하세요";
	public string emptyRoomText = "아무것도 없는 방이다.";
	public string mapEndText = "지도의 끝에 도착했습니다!";
	public string battleLabel = "전투";
	public string bossLabel = "보스";
	public string emptyLabel = "빈 방";
	public string loadoutLabel = "정비";

	[Header("Look")]
	// Optional: a picture for the nodes, for example a white circle. Empty =
	// plain squares. (The node colors below tint it, so white works best.)
	public Sprite nodeSprite;
	public float nodeSize = 90f;
	public float lineThickness = 6f;
	public int fontSize = 30;
	public Color backgroundColor = new Color(0.1f, 0.12f, 0.16f, 1f);

	// Node colors. "Available" nodes can be clicked; "locked" ones can't yet.
	public Color battleColor = new Color(0.95f, 0.55f, 0.5f);
	public Color emptyColor = new Color(0.7f, 0.75f, 0.85f);
	public Color loadoutColor = new Color(0.55f, 0.9f, 0.6f);
	public Color currentColor = new Color(1f, 0.85f, 0.4f);
	public Color visitedColor = new Color(0.45f, 0.5f, 0.45f);
	public Color lockedTint = new Color(0.45f, 0.45f, 0.5f);
	public Color lineColor = new Color(1f, 1f, 1f, 0.25f);
	public Color openLineColor = new Color(1f, 0.9f, 0.5f, 0.9f);

	// The party HP text turns this color when a member is at a third of their
	// max HP or less. Written as a hex code (#RRGGBB) for a rich-text tag.
	public string lowHPColor = "#FF6655";

	// The party list in the top-left: how tall each member's line is, and how
	// big their artifact icons are.
	public float partyLineHeight = 50f;
	public float artifactIconSize = 38f;

	// The space around the map, in reference pixels (the Canvas is 1920x1080):
	// left/right, and bottom/top (the top leaves room for the title).
	public float sideMargin = 200f;
	public float bottomMargin = 150f;
	public float topMargin = 180f;

	// ---------- PRIVATE ----------
	private Font activeFont;
	private RectTransform canvasRect;
	private GameObject screenRoot;   // everything we built, so Refresh can rebuild it
	private string message;          // the line of text under the map

	void Start()
	{
		if (map == null || map.nodes.Count == 0)
		{
			Debug.LogError("MapScreen: assign a Map that has at least one node.");
			return;
		}

		activeFont = (font != null) ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

		Canvas canvas = GetComponentInParent<Canvas>();
		if (canvas == null)
			canvas = FindAnyObjectByType<Canvas>();

		if (canvas == null)
		{
			Debug.LogError("MapScreen: no Canvas found. Add one (GameObject > UI > Canvas).");
			return;
		}

		canvasRect = (RectTransform)canvas.rootCanvas.transform;

		if (font == null)
			Debug.LogWarning("MapScreen: no Font assigned. Unity's built-in font has no Korean letters, so the text will be blank.");

		CheckMap();

		message = IsAtEnd() ? mapEndText : chooseText;
		Refresh();
	}

	// ---------- WHERE CAN THE PLAYER GO? ----------

	// The nodes the player may click right now (their positions in the list).
	List<int> AvailableNodes()
	{
		List<int> result = new List<int>();

		if (RunMemory.CurrentNode < 0)
		{
			// Not on the map yet: every node in the bottom row.
			for (int i = 0; i < map.nodes.Count; i++)
			{
				if (map.nodes[i].row == 0)
					result.Add(i);
			}
		}
		else if (map.IsValidIndex(RunMemory.CurrentNode))
		{
			// Only the nodes the current one leads to.
			foreach (int next in map.nodes[RunMemory.CurrentNode].nextNodes)
			{
				if (map.IsValidIndex(next))
					result.Add(next);
				else
					Debug.LogWarning("MapScreen: node " + RunMemory.CurrentNode + " points at node " + next + ", which doesn't exist.");
			}
		}

		return result;
	}

	// Looks for mistakes in the Map asset and explains them in the Console.
	// It only warns: the map is still drawn.
	void CheckMap()
	{
		bool anyStart = false;

		for (int i = 0; i < map.nodes.Count; i++)
		{
			MapNode node = map.nodes[i];

			if (node.row == 0)
				anyStart = true;

			if (node.type == MapNodeType.Battle && node.enemySetup == null)
				Debug.LogWarning("Map: node " + i + " is a Battle node with no Enemy Setup.");

			foreach (int next in node.nextNodes)
			{
				if (!map.IsValidIndex(next))
					Debug.LogWarning("Map: node " + i + " lists Next Node " + next + ", but there is no node " + next + ".");
				else if (next == i)
					Debug.LogWarning("Map: node " + i + " lists ITSELF as a Next Node. Use the element numbers of the nodes it should lead to.");
				else if (map.nodes[next].row <= node.row)
					Debug.LogWarning("Map: node " + i + " (row " + node.row + ") leads to node " + next +
						" (row " + map.nodes[next].row + "). Next Nodes should be in a HIGHER row.");
			}
		}

		if (!anyStart)
			Debug.LogWarning("Map: no node is in row 0, so there is nowhere to start.");
	}

	// True if the player stands on a node that leads nowhere.
	bool IsAtEnd()
	{
		return map.IsValidIndex(RunMemory.CurrentNode) && map.nodes[RunMemory.CurrentNode].IsLast;
	}

	// ---------- CLICKING A NODE ----------

	void OnNodeClicked(int index)
	{
		MapNode node = map.nodes[index];

		if (node.type == MapNodeType.Battle)
		{
			if (node.enemySetup == null)
			{
				Debug.LogWarning("MapScreen: battle node " + index + " has no Enemy Setup.");
				return;
			}

			RunMemory.MoveTo(index);
			RunMemory.StartBattle(node.enemySetup, node.IsLast);
			SceneManager.LoadScene(battleSceneName);
			return;
		}

		// A Loadout node: step onto it and open the Loadout scene. Its button
		// brings the player back here afterwards.
		if (node.type == MapNodeType.Loadout)
		{
			RunMemory.MoveTo(index);
			RunMemory.OpenLoadout();
			SceneManager.LoadScene(loadoutSceneName);
			return;
		}

		// An Empty node: step onto it and draw the map again.
		RunMemory.MoveTo(index);
		message = node.IsLast ? mapEndText : emptyRoomText;
		Refresh();
	}

	// ---------- BUILDING THE SCREEN ----------

	// Throws away the old screen and builds it again from the current state.
	void Refresh()
	{
		if (screenRoot != null)
			Destroy(screenRoot);

		screenRoot = new GameObject("MapScreen", typeof(RectTransform), typeof(Image));
		screenRoot.transform.SetParent(canvasRect, false);
		Stretch((RectTransform)screenRoot.transform, 0f, 0f, 0f, 0f);
		screenRoot.GetComponent<Image>().color = backgroundColor;

		CreateText(screenRoot.transform, "Title", map.mapName, fontSize + 14,
			new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -120f), new Vector2(0f, -30f));
		CreateText(screenRoot.transform, "Message", message, fontSize,
			new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 40f), new Vector2(0f, 100f));

		CreatePartyHP(screenRoot.transform);

		// The area the nodes are spread over. Its pivot is the bottom-left
		// corner, so a node at (0, 0) sits in that corner.
		GameObject area = new GameObject("MapArea", typeof(RectTransform));
		area.transform.SetParent(screenRoot.transform, false);
		RectTransform areaRect = (RectTransform)area.transform;
		Stretch(areaRect, sideMargin, bottomMargin, sideMargin, topMargin);
		areaRect.pivot = Vector2.zero;

		// Make Unity work out the sizes right now, so areaRect.rect is correct
		// (normally it only does this just before drawing the frame).
		Canvas.ForceUpdateCanvases();
		Vector2 areaSize = areaRect.rect.size;

		// Where every node goes, in pixels inside the area.
		List<Vector2> positions = new List<Vector2>();
		int rows = map.RowCount;
		int columns = Mathf.Max(1, map.columns);

		foreach (MapNode node in map.nodes)
		{
			float x = (node.column + 0.5f) / columns * areaSize.x;
			// With one row, put it in the middle. Otherwise spread bottom to top.
			float y = (rows == 1) ? areaSize.y * 0.5f : (float)node.row / (rows - 1) * areaSize.y;
			positions.Add(new Vector2(x, y));
		}

		List<int> available = AvailableNodes();

		// Lines first, so the nodes are drawn on top of them.
		for (int i = 0; i < map.nodes.Count; i++)
		{
			foreach (int next in map.nodes[i].nextNodes)
			{
				if (!map.IsValidIndex(next))
					continue;

				// The roads leading out of where you stand are highlighted.
				bool open = (i == RunMemory.CurrentNode) && available.Contains(next);
				CreateLine(areaRect, positions[i], positions[next], open ? openLineColor : lineColor);
			}
		}

		for (int i = 0; i < map.nodes.Count; i++)
			CreateNode(areaRect, i, positions[i], available.Contains(i));
	}

	// The party in the top-left corner, one line per member, like
	// "대충돌  8/12" followed by that member's artifact icons (hover one to read
	// it). Members at a third of their HP or less are shown in red.
	void CreatePartyHP(Transform parent)
	{
		if (partyData == null)
			return;

		RectTransform parentRect = (RectTransform)parent;

		// Position in the party (0, 1, 2), counted the same way RunMemory and
		// BattleSystem count it: empty entries and prefabs without a Unit are skipped.
		int memberIndex = 0;

		foreach (GameObject prefab in partyData.memberPrefabs)
		{
			if (prefab == null)
				continue;

			// We only READ the prefab here, nothing is spawned.
			Unit unit = prefab.GetComponent<Unit>();
			if (unit == null)
				continue;

			// Max HP includes any bonus from the member's artifacts.
			int maxHP = unit.maxHP + RunMemory.MaxHPBonus(memberIndex);

			// The HP saved after the last won battle, or full HP if there is none yet.
			int hp;
			if (!RunMemory.TryGetPartyHP(memberIndex, out hp))
				hp = maxHP;

			hp = Mathf.Min(hp, maxHP);
			string hpText = hp + "/" + maxHP;

			// hp * 3 <= maxHP means "hp is at most a third of max".
			if (hp * 3 <= maxHP)
				hpText = "<color=" + lowHPColor + ">" + hpText + "</color>";

			// This member's line, measured down from the top-left corner.
			float top = -40f - memberIndex * partyLineHeight;

			Text text = CreateText(parent, "PartyHP " + memberIndex, unit.unitName + "  " + hpText, fontSize - 4,
				new Vector2(0f, 1f), new Vector2(0f, 1f),
				new Vector2(40f, top - partyLineHeight), new Vector2(600f, top));
			text.alignment = TextAnchor.MiddleLeft;

			// The icons start just after the text. preferredWidth = how wide
			// the text really is (its box is wider than the words).
			float x = 40f + text.preferredWidth + 16f;
			float iconY = top - (partyLineHeight - artifactIconSize) / 2f; // centred on the line

			foreach (Artifact artifact in RunMemory.ArtifactsOf(memberIndex))
			{
				ArtifactIcon.Create(parentRect, artifact, unit.unitName, activeFont,
					artifactIconSize, new Vector2(x, iconY));
				x += artifactIconSize + 6f;
			}

			// Then the special cards won this run (.Values = just the cards,
			// without their frame positions).
			foreach (SpecialCard special in RunMemory.SpecialCardsOf(memberIndex).Values)
			{
				ArtifactIcon.CreateForSpecialCard(parentRect, special, unit.unitName, activeFont,
					artifactIconSize, new Vector2(x, iconY));
				x += artifactIconSize + 6f;
			}

			memberIndex++;
		}
	}

	// One node button (round if a Node Sprite is set, square otherwise).
	void CreateNode(RectTransform parent, int index, Vector2 position, bool isAvailable)
	{
		MapNode node = map.nodes[index];

		GameObject go = new GameObject("Node " + index, typeof(RectTransform), typeof(Image), typeof(Button));
		go.transform.SetParent(parent, false);

		RectTransform rt = (RectTransform)go.transform;
		rt.anchorMin = Vector2.zero;
		rt.anchorMax = Vector2.zero;
		rt.pivot = new Vector2(0.5f, 0.5f);
		// The boss node is drawn a bit bigger.
		float size = (node.type == MapNodeType.Battle && node.IsLast) ? nodeSize * 1.4f : nodeSize;
		rt.sizeDelta = new Vector2(size, size);
		rt.anchoredPosition = position;

		// Pick the color from the node's state.
		Image image = go.GetComponent<Image>();
		if (nodeSprite != null)
			image.sprite = nodeSprite;

		Color typeColor = NodeColor(node);

		if (index == RunMemory.CurrentNode)
			image.color = currentColor;
		else if (RunMemory.HasVisited(index))
			image.color = visitedColor;
		else if (isAvailable)
			image.color = typeColor;
		else
			image.color = typeColor * lockedTint; // multiplying two colors darkens it

		// Only available nodes can be clicked.
		Button button = go.GetComponent<Button>();
		button.targetGraphic = image;
		button.interactable = isAvailable;

		// A copy of the loop number, so each button remembers its OWN node.
		int nodeIndex = index;
		button.onClick.AddListener(() => OnNodeClicked(nodeIndex));

		Text label = CreateText(go.transform, "Label", NodeLabel(node), fontSize - 6,
			Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
		label.color = new Color(0.12f, 0.1f, 0.1f);
	}

	// The word written on a node.
	string NodeLabel(MapNode node)
	{
		// "switch" runs the "case" that matches the node's type.
		switch (node.type)
		{
			case MapNodeType.Empty:
				return emptyLabel;

			case MapNodeType.Loadout:
				return loadoutLabel;

			case MapNodeType.Battle:
			default:
				return node.IsLast ? bossLabel : battleLabel;
		}
	}

	// A node's own color (before it is greyed out or darkened).
	Color NodeColor(MapNode node)
	{
		switch (node.type)
		{
			case MapNodeType.Empty:
				return emptyColor;

			case MapNodeType.Loadout:
				return loadoutColor;

			case MapNodeType.Battle:
			default:
				return battleColor;
		}
	}

	// A straight line from one point to another: a thin Image stretched to the
	// right length and turned to the right angle.
	void CreateLine(RectTransform parent, Vector2 from, Vector2 to, Color color)
	{
		GameObject go = new GameObject("Line", typeof(RectTransform), typeof(Image));
		go.transform.SetParent(parent, false);

		Vector2 difference = to - from;

		RectTransform rt = (RectTransform)go.transform;
		rt.anchorMin = Vector2.zero;
		rt.anchorMax = Vector2.zero;
		// Pivot on the left middle, so the line grows from "from" towards "to".
		rt.pivot = new Vector2(0f, 0.5f);
		rt.anchoredPosition = from;
		rt.sizeDelta = new Vector2(difference.magnitude, lineThickness);

		// Mathf.Atan2 gives the angle of a direction in radians;
		// Mathf.Rad2Deg turns that into degrees, which rotations use.
		float angle = Mathf.Atan2(difference.y, difference.x) * Mathf.Rad2Deg;
		rt.localRotation = Quaternion.Euler(0f, 0f, angle);

		Image image = go.GetComponent<Image>();
		image.color = color;
		image.raycastTarget = false; // lines never catch clicks
	}

	// Makes a RectTransform fill its parent, minus a margin on each side.
	void Stretch(RectTransform rt, float left, float bottom, float right, float top)
	{
		rt.anchorMin = Vector2.zero;
		rt.anchorMax = Vector2.one;
		rt.offsetMin = new Vector2(left, bottom);
		rt.offsetMax = new Vector2(-right, -top);
	}

	// Makes one centred Text. The anchors and offsets say where it goes inside its parent.
	Text CreateText(Transform parent, string objectName, string content, int size,
		Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
	{
		GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(Text));
		go.transform.SetParent(parent, false);

		RectTransform rt = (RectTransform)go.transform;
		rt.anchorMin = anchorMin;
		rt.anchorMax = anchorMax;
		rt.offsetMin = offsetMin;
		rt.offsetMax = offsetMax;

		Text text = go.GetComponent<Text>();
		text.font = activeFont;
		text.fontSize = size;
		text.text = content;
		text.alignment = TextAnchor.MiddleCenter;
		text.color = Color.white;
		text.horizontalOverflow = HorizontalWrapMode.Overflow;
		text.verticalOverflow = VerticalWrapMode.Overflow;

		// Let the button underneath catch the mouse, not the text.
		text.raycastTarget = false;

		return text;
	}
}
