using UnityEngine;

public class SpriteYSorting : MonoBehaviour
{
    [Header("需要排序的图片")]
    [SerializeField] private SpriteRenderer _spriteRenderer;

    [Header("排序参考点：玩家脚底或家具底部")]
    [SerializeField] private Transform _sortingPoint;

    [Tooltip("只用于同一Y位置时的小幅排序微调")]
    [SerializeField] private int _orderOffset;

    private void LateUpdate()
    {
        if (_spriteRenderer == null)
        {
            return;
        }

        float sortingY = _sortingPoint != null
            ? _sortingPoint.position.y
            : transform.position.y;

        // Y越小，显示顺序越大，越在前面。
        _spriteRenderer.sortingOrder =
            -Mathf.RoundToInt(sortingY * 100f)
            + _orderOffset;
    }
}
