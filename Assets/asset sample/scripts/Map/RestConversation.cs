using System.Collections.Generic;
using UnityEngine;

// =====================================================================
// WHAT THIS FILE IS
// One conversation the party can have in a rest room (see RestRoom), saved
// as its own asset. The rest room picks one whose speakers are ALL in the
// party, and does not repeat one already seen this run (unless nothing else
// fits).
//
// HOW TO MAKE ONE
// Right-click in the Project window > Create > Battle > Rest Conversation.
//   Speakers   who talks. Drag character PREFABS in. An EMPTY entry means
//              "any other party member" (picked at random), so a conversation
//              with two empty entries works for every party.
//   Lines      in order. Speaker = which entry of Speakers says it, counting
//              from 1 (Speaker 1 = the first entry). 0 = a narrator line with
//              no name.
// In a line, {1}, {2}, {3} are replaced by the names of speakers 1, 2, 3.
// Handy for empty ("any member") speakers: "{2}, 괜찮아?"
// Then drag the asset into the Rest Room's Conversations list.
// =====================================================================
[CreateAssetMenu(fileName = "NewConversation", menuName = "Battle/Rest Conversation")]
public class RestConversation : ScriptableObject
{
	// One line of the conversation.
	[System.Serializable]
	public class Line
	{
		// 1 = the first speaker, 2 = the second... 0 = narrator.
		public int speaker = 1;

		[TextArea]
		public string text = "";
	}

	public List<GameObject> speakers = new List<GameObject>();
	public List<Line> lines = new List<Line>();

	// Works out who plays each speaker with this party. Returns the cast (one
	// prefab per entry of Speakers, in the same order), or null if this
	// conversation can't be played: a named speaker isn't in the party, or
	// there aren't enough members for the empty entries.
	public List<GameObject> Cast(List<GameObject> party)
	{
		List<GameObject> cast = new List<GameObject>();
		List<GameObject> free = new List<GameObject>(party); // not given a part yet

		// First the named speakers: each must be in the party.
		foreach (GameObject speaker in speakers)
		{
			if (speaker != null)
			{
				if (!free.Contains(speaker))
					return null;

				free.Remove(speaker);
			}
			cast.Add(speaker); // null for now if the entry is empty
		}

		// Then the empty entries get random members who are left over.
		for (int i = 0; i < cast.Count; i++)
		{
			if (cast[i] != null)
				continue;

			if (free.Count == 0)
				return null;

			int pick = Random.Range(0, free.Count);
			cast[i] = free[pick];
			free.RemoveAt(pick);
		}

		return cast;
	}
}
