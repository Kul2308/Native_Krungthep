using UnityEngine;

public class CardCollectionUI : MonoBehaviour
{
    public Transform content;   // drag the Content object here

    private void OnEnable()
    {
        RefreshCollection();

        if (CardCollectionManager.Instance != null)
            CardCollectionManager.Instance.OnCollectionChanged += RefreshCollection;
    }

    private void OnDisable()
    {
        if (CardCollectionManager.Instance != null)
            CardCollectionManager.Instance.OnCollectionChanged -= RefreshCollection;
    }

    public void RefreshCollection()
    {
        foreach (Transform child in content)
            Destroy(child.gameObject);

        if (CardCollectionManager.Instance == null) return;

        foreach (CardData card in CardCollectionManager.Instance.unlockedCards)
        {
            if (card == null || card.cardPrefab == null) continue;
            Instantiate(card.cardPrefab, content);
        }
    }
}