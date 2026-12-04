
using UnityEngine;

public class InventoryUIController : MonoBehaviour
{
    public GameObject collectionPanel;
    public GameObject outsideClickArea;

    public void OpenInventory()
    {
        collectionPanel.SetActive(true);
        outsideClickArea.SetActive(true);
    }

    public void CloseInventory()
    {
        collectionPanel.SetActive(false);
        outsideClickArea.SetActive(false);
    }
}
