using UnityEngine;

public enum ControlledCharacter
{
    Protagonist,
    Father
}

public class PlayerCharacterAppearance : MonoBehaviour
{
    [Header("同一个玩家控制对象上的组件")]
    [SerializeField] private Animator _animator;
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [SerializeField] private BoxCollider2D _bodyCollider;

    [Header("主角")]
    [SerializeField] private RuntimeAnimatorController _protagonistController;
    [SerializeField] private Sprite _protagonistIdleSprite;
    [SerializeField] private Vector2 _protagonistColliderSize;
    [SerializeField] private Vector2 _protagonistColliderOffset;

    [Header("父亲")]
    [SerializeField] private RuntimeAnimatorController _fatherController;
    [SerializeField] private Sprite _fatherIdleSprite;
    [SerializeField] private Vector2 _fatherColliderSize;
    [SerializeField] private Vector2 _fatherColliderOffset;

    public ControlledCharacter CurrentCharacter
    {
        get;
        private set;
    }

    private void Start()
    {
        ApplyCurrentStage();
    }

    public void ApplyCurrentStage()
    {
        GameFlowController flow = GameFlowController.Instance;

        bool useFather =
            flow != null &&
            flow.CurrentStage == StoryStage.HomePast2014;

        RuntimeAnimatorController controller = useFather
            ? _fatherController
            : _protagonistController;

        if (_animator == null ||
            _spriteRenderer == null ||
            _bodyCollider == null ||
            controller == null)
        {
            Debug.LogError("角色外观切换组件没有绑定完整。", this);
            return;
        }

        CurrentCharacter = useFather
            ? ControlledCharacter.Father
            : ControlledCharacter.Protagonist;

        Sprite idleSprite = useFather
            ? _fatherIdleSprite
            : _protagonistIdleSprite;

        Vector2 colliderSize = useFather
    ? _fatherColliderSize
    : _protagonistColliderSize;

        Vector2 colliderOffset = useFather
            ? _fatherColliderOffset
            : _protagonistColliderOffset;

        if (colliderSize.x > 0f && colliderSize.y > 0f)
        {
            _bodyCollider.size = colliderSize;
            _bodyCollider.offset = colliderOffset;
        }
        else
        {
            Debug.LogError(
                "角色碰撞尺寸不能为0，已保留当前碰撞框。请检查角色外观组件。",
                this
            );
        }


        // 普通房间切换时，不必反复重置同一份控制器。
        if (_animator.runtimeAnimatorController != controller)
        {
            _animator.runtimeAnimatorController = controller;
            _animator.Rebind();

            if (idleSprite != null)
            {
                _spriteRenderer.sprite = idleSprite;
            }

            _animator.SetFloat("MoveX", 0f);
            _animator.SetFloat("MoveY", -1f);
            _animator.SetFloat("Speed", 0f);

            _animator.Update(0f);
        }
    }
}
