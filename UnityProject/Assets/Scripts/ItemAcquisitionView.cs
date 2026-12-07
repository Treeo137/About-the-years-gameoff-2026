using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ItemAcquisitionView : MonoBehaviour
{
    [SerializeField] private InventoryModel inventory;
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private Image itemImage;
    [SerializeField, Min(0.1f)] private float displaySeconds = 3f;

    private float hideAt;

    private void OnEnable()
    {
        if (panel != null) panel.SetActive(false);
        if (inventory != null) inventory.OnItemAcquired += Show;
    }

    private void OnDisable()
    {
        if (inventory != null) inventory.OnItemAcquired -= Show;
        if (panel != null) panel.SetActive(false);
    }

    private void Update()
    {
        if (panel != null && panel.activeSelf && Time.unscaledTime >= hideAt)
            panel.SetActive(false);
    }

    private void Show(ItemData item)
    {
        if (panel == null || nameText == null || descriptionText == null || itemImage == null)
            return;

        nameText.text = item.displayName;
        descriptionText.text = item.description;
        itemImage.sprite = item.DetailSprite;
        itemImage.enabled = itemImage.sprite != null;
        hideAt = Time.unscaledTime + Mathf.Max(0.1f, displaySeconds);
        panel.SetActive(true);
    }
}
