using UnityEngine;

public class NpcFacing : MonoBehaviour
{
    [SerializeField] private Animator _animator;

    public void FaceTowards(Transform target)
    {
        if (_animator == null ||
            target == null ||
            _animator.runtimeAnimatorController == null ||
            !_animator.isActiveAndEnabled ||
            !_animator.isInitialized)
        {
            return;
        }

        Vector2 difference =
            target.position - transform.position;

        if (difference.sqrMagnitude < 0.0001f)
        {
            return;
        }

        Vector2 direction;

        if (Mathf.Abs(difference.x) > Mathf.Abs(difference.y))
        {
            direction = difference.x > 0f
                ? Vector2.right
                : Vector2.left;
        }
        else
        {
            direction = difference.y > 0f
                ? Vector2.up
                : Vector2.down;
        }

        _animator.SetFloat("MoveX", direction.x);
        _animator.SetFloat("MoveY", direction.y);
        _animator.SetFloat("Speed", 0f);

        _animator.Update(0f);
    }
}
