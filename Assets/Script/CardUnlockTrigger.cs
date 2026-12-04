using UnityEngine;

public class CardUnlockTrigger : MonoBehaviour
{
    public CardData cardToUnlock;   // drag your CardData asset here

    public void Unlock()
    {
        if (CardCollectionManager.Instance != null)
            CardCollectionManager.Instance.UnlockCard(cardToUnlock);
    }
}