using UnityEngine;

// WHAT THIS FILE IS
// An artifact kind (a "rule bender"): the holder's card is NOT cancelled when
// an ENEMY plays the same number. The enemy's card is still cancelled. A clash
// with a TEAMMATE still cancels the holder's card as usual.
[CreateAssetMenu(fileName = "NewNoEnemyWhiff", menuName = "Battle/Artifact/No Enemy Whiff")]
public class NoEnemyWhiffArtifact : Artifact
{
	public override bool IgnoresClash(Unit holder, Unit other, bool otherIsEnemy)
	{
		return otherIsEnemy;
	}
}
