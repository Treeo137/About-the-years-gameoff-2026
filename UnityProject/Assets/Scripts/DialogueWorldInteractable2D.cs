using UnityEngine;

[RequireComponent(typeof(Interactable2D))]
public class DialogueWorldInteractable2D : WorldInteractable2D
{
    [SerializeField] private DialogueUI _dialogueUI;
    [SerializeField] private NpcFacing _npcFacing;

    private Interactable2D _dialogueInteraction;

    private void Awake()
    {
        _dialogueInteraction = GetComponent<Interactable2D>();
    }

    public override void Interact()
    {
        if (_dialogueUI == null || _dialogueInteraction == null)
        {
            Debug.LogWarning("NPC 对话组件没有配置完整。", this);
            return;
        }

        SceneTransitionController transition =
            SceneTransitionController.Instance;

        Transform player = transition != null
            ? transition.PlayerTransform
            : null;

        // 有转向组件时，先面向玩家。
        if (_npcFacing != null && player != null)
        {
            _npcFacing.FaceTowards(player);
        }

        // 调用原有对话逻辑。
        _dialogueInteraction.Interact(_dialogueUI);
    }
}
