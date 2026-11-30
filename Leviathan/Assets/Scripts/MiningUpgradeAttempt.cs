using UnityEngine;
using UnityEngine.EventSystems;

public class MiningUpgradeAttempt : MonoBehaviour, IPointerDownHandler
{
    [SerializeField] private ResourceManager resourceManager;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        if (resourceManager != null)
        {
            resourceManager.RecordBlockedMiningUpgrade();
        }
    }
}