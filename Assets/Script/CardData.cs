using UnityEngine;

[CreateAssetMenu(fileName = "NewEnemyCard", menuName = "Card Game/Enemy Card")]
public class CardData : ScriptableObject
{
    public string cardID;
    public GameObject cardPrefab;   // each card's own finished prefab
}