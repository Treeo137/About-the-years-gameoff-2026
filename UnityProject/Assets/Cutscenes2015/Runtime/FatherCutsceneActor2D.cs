using System.Collections;
using UnityEngine;

namespace GameOff.Cutscenes2015
{
    // The actor's root is its position reference. Waypoints use the same pivot.
    public sealed class FatherCutsceneActor2D : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Transform sortingPoint;
        [SerializeField, Min(0.01f)] private float walkSpeed = 1.5f;
        public bool IsVisible => spriteRenderer != null && spriteRenderer.enabled;

        public void SetVisible(bool visible)
        {
            if (spriteRenderer != null) spriteRenderer.enabled = visible;
        }

        public void Face(Vector2 direction, bool walking = false)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            Vector2 facing = Mathf.Abs(direction.y) >= Mathf.Abs(direction.x)
                ? (direction.y >= 0 ? Vector2.up : Vector2.down)
                : (direction.x >= 0 ? Vector2.right : Vector2.left);
            animator.SetFloat("MoveX", facing.x);
            animator.SetFloat("MoveY", facing.y);
            animator.SetFloat("Speed", walking ? 1f : 0f);
        }

        public IEnumerator WalkTo(Transform point)
        {
            Vector3 destination = point.position;
            destination.z = transform.position.z;
            Vector2 direction = destination - transform.position;
            if (direction.sqrMagnitude > 0.000001f) Face(direction, true);
            while ((transform.position - destination).sqrMagnitude > 0.000001f)
            {
                transform.position = Vector3.MoveTowards(transform.position,
                    destination, Mathf.Max(0.01f, walkSpeed) * Time.deltaTime);
                yield return null;
            }
            transform.position = destination;
            if (direction.sqrMagnitude > 0.000001f) Face(direction);
        }

        private void LateUpdate()
        {
            if (spriteRenderer != null)
                spriteRenderer.sortingOrder = -Mathf.RoundToInt(
                    (sortingPoint != null ? sortingPoint.position.y : transform.position.y) * 100f);
        }
    }
}
