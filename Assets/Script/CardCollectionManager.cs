using UnityEngine;
using System;
using System.Collections.Generic;

public class CardCollectionManager : MonoBehaviour
{
    public static CardCollectionManager Instance;

    public List<CardData> unlockedCards = new List<CardData>();

    // Fires when a new card is unlocked so an open panel can refresh itself
    public event Action OnCollectionChanged;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static void AwardBossCard(CardData card)
    {
        if (Instance == null)
            new GameObject(nameof(CardCollectionManager)).AddComponent<CardCollectionManager>();

        Instance.UnlockCard(card);
    }

    public void UnlockCard(CardData card)
    {
        if (card == null)
        {
            Debug.LogWarning("UnlockCard called with a null card!");
            return;
        }

        if (unlockedCards.Exists(unlocked => unlocked != null && unlocked.cardID == card.cardID))
        {
            Debug.Log("Card already unlocked!");
            return;
        }

        unlockedCards.Add(card);
        Debug.Log("Unlocked new card: " + card.cardID);

        OnCollectionChanged?.Invoke();
    }
}