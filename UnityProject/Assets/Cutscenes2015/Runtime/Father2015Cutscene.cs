using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace GameOff.Cutscenes2015
{
    public enum Father2015Sequence
    {
        [InspectorName("动画一：主角房间来回")] PlayerRoomVisit,
        [InspectorName("动画二：父母房间离开")] ParentsRoomDeparture
    }

    [Serializable] public sealed class CutsceneEvent : UnityEvent<string> { }

    public sealed class Father2015Cutscene : MonoBehaviour
    {
        public const string VisitEventId = "father_visit_playerroom_2015";
        public const string ClothesEventId = "father_leave_clothes_2015";

        [Header("演出类型与角色绑定")]
        [SerializeField] private Father2015Sequence sequence;
        [SerializeField] private FatherCutsceneActor2D father;
        [SerializeField] private PlayerMovement2D player;
        [SerializeField] private DialogueUI dialogueUI;
        [Tooltip("仅供独立测试场景使用。正式地图请保持关闭，演出只允许在2015阶段播放。")]
        [SerializeField] private bool allowWithout2015Stage;
        [Tooltip("可选：需要额外锁住的输入脚本，例如新版的L键调试输入。不要放对话界面、演出控制器或父亲运动组件。")]
        [SerializeField] private Behaviour[] additionalBlockedInputs;

        [Header("动画一：主角房间，全程无父亲对话")]
        [SerializeField] private Transform playerDeskPoint;
        [SerializeField] private Vector2 playerFacing = Vector2.up;
        [SerializeField] private Transform fatherEntrancePoint;
        [SerializeField] private Transform fatherInsidePoint;
        [Tooltip("主角已在书桌前锁定，等待多少秒后父亲出现。")]
        [SerializeField, Min(0)] private float beforeAppearance = 3f;
        [Tooltip("父亲出现后等待多少秒才开始向房间内走。")]
        [SerializeField, Min(0)] private float afterAppearance;
        [Tooltip("父亲到达房间内停留点后停留多少秒，再原路返回。")]
        [SerializeField, Min(0)] private float insideHold = 2f;
        [Tooltip("父亲返回门口后等待多少秒才消失。")]
        [SerializeField, Min(0)] private float beforeDisappearance;
        [Tooltip("父亲消失后等待多少秒，再通知剧情显示关音乐的对话。等待期间仍锁定操作。")]
        [SerializeField, Min(0)] private float afterDisappearance = 1f;

        [Header("动画二：父母房间，最后一句对话关闭后离开")]
        [Tooltip("绑定正式地图里固定站位的可交互父亲。演出时将他隐藏，由演出父亲代替；仅独立测试允许留空。")]
        [SerializeField] private GameObject stationaryFather;
        [Tooltip("按数组顺序走：先向下、再向左、再向下到出口。最后一个点是消失位置，可增减点避开家具。")]
        [SerializeField] private Transform[] exitWaypoints;
        [Tooltip("‘那我就扔了’正常关闭后，等待多少秒才开始离开。")]
        [SerializeField, Min(0)] private float beforeDeparture;
        [Tooltip("父亲消失后，等待多少秒才播放塑料袋音效。")]
        [SerializeField, Min(0)] private float beforeBagSound;
        [SerializeField] private AudioSource bagSource;
        [SerializeField] private AudioClip plasticBagSound;
        [SerializeField, Min(0)] private float plasticBagDuration = 2.5f;
        [Tooltip("仅音效未绑定时使用，模拟等待音效播完。绑定音效后会等待实际播放结束。")]
        [SerializeField, Min(0)] private float missingSoundDuration = 1.5f;
        [Tooltip("音效播放结束后，等待多少秒才显示旁白。")]
        [SerializeField, Min(0)] private float beforeNarration;
        [Tooltip("可选：剧情侧录入的多页旁白。留空则使用下方默认旁白；此处不设置选项。")]
        [SerializeField] private DialogueLine[] afterExitLines;
        [SerializeField, TextArea] private string narration = "外面响起了收拾塑料袋的声音";
        [Tooltip("正式接入：音效结束后继续原剧情对话中的旁白，翻完才结束演出。独立预览保持关闭。")]
        [SerializeField] private bool useStoryNarration;

        [Header("可选背景音乐：曲目暂时留空")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioClip listeningMusic;

        [Header("完成与中止通知：剧情Flag由剧情系统写入")]
        [SerializeField] private CutsceneEvent onCompleted = new CutsceneEvent();
        [SerializeField] private CutsceneEvent onAborted = new CutsceneEvent();
        public event Action<string> Completed;
        public event Action<string> Aborted;
        public bool IsPlaying { get; private set; }
        public string EventId => sequence == Father2015Sequence.PlayerRoomVisit ? VisitEventId : ClothesEventId;

        private static Father2015Cutscene active;
        private Coroutine routine;
        private CutsceneInputLease inputLease;
        private Action completion;
        private Vector3 originalActorPosition;
        private bool originalActorVisible;
        private bool originalNpcActive;
        private bool ownsNarration;
        private bool narrationCompleted;
        private bool narrationCancelled;
        private bool startedMusic;

        private void Awake() { if (father != null) father.SetVisible(false); }

        // May be connected from a normal dialogue-completion callback or a bridge handler.
        public void Play() { TryPlay(); }
        public bool TryPlay(Action onFinished = null)
        {
            if (!isActiveAndEnabled || active != null || IsPlaying) return false;
            if (!allowWithout2015Stage && (GameFlowController.Instance == null ||
                GameFlowController.Instance.CurrentStage != StoryStage.HomePast2015)) return false;
            if (SceneTransitionController.Instance != null && SceneTransitionController.Instance.IsTransitioning) return false;
            if (player == null) player = FindObjectOfType<PlayerMovement2D>();
            if (dialogueUI == null) dialogueUI = FindObjectOfType<DialogueUI>();
            if (!ValidateConfiguration(out string error))
            {
                Debug.LogError("2015 cutscene cannot start: " + error, this);
                return false;
            }
            if (dialogueUI != null && dialogueUI.IsOpen && !dialogueUI.IsWaitingForPresentation) return false;
            foreach (InventoryUI inventory in FindObjectsOfType<InventoryUI>())
                if (inventory.IsOpen) return false;

            active = this;
            IsPlaying = true;
            completion = onFinished;
            originalActorPosition = father.transform.position;
            originalActorVisible = father.IsVisible;
            originalNpcActive = stationaryFather != null && stationaryFather.activeSelf;
            inputLease = new CutsceneInputLease(player, additionalBlockedInputs);
            routine = StartCoroutine(RunSafely(Run()));
            return true;
        }

        public bool ValidateConfiguration(out string error)
        {
            error = null;
            if (father == null || player == null) error = "Father actor or player is missing.";
            else if (sequence == Father2015Sequence.PlayerRoomVisit &&
                (playerDeskPoint == null || fatherEntrancePoint == null || fatherInsidePoint == null))
                error = "Desk, entrance and inside waypoints are required.";
            else if (sequence == Father2015Sequence.ParentsRoomDeparture &&
                (dialogueUI == null || exitWaypoints == null || exitWaypoints.Length == 0))
                error = "DialogueUI and an exit route are required.";
            else if (sequence == Father2015Sequence.ParentsRoomDeparture &&
                !allowWithout2015Stage && stationaryFather == null)
                error = "Bind the production interactive father to Stationary Father.";
            else if (sequence == Father2015Sequence.ParentsRoomDeparture)
                foreach (Transform point in exitWaypoints)
                    if (point == null) { error = "Exit route contains a missing waypoint."; break; }
            if (plasticBagSound != null && bagSource == null) error = "Bag sound requires an AudioSource.";
            if (listeningMusic != null && musicSource == null) error = "Listening music requires an AudioSource.";
            if (additionalBlockedInputs != null)
                foreach (Behaviour input in additionalBlockedInputs)
                    if (input == this || input == dialogueUI || input is FatherCutsceneActor2D)
                        error = "Do not block the sequence, actor or dialogue component.";
            return error == null;
        }

        private IEnumerator RunSafely(IEnumerator root)
        {
            Stack<IEnumerator> stack = new Stack<IEnumerator>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                object next = null;
                bool moved = false;
                Exception failure = null;
                try
                {
                    moved = stack.Peek().MoveNext();
                    if (moved) next = stack.Peek().Current;
                }
                catch (Exception exception) { failure = exception; }
                if (failure != null)
                {
                    Debug.LogException(failure, this);
                    Abort();
                    yield break;
                }
                if (!moved) stack.Pop();
                else if (next is IEnumerator nested) stack.Push(nested);
                else yield return next;
            }
        }

        private IEnumerator Run()
        {
            if (sequence == Father2015Sequence.PlayerRoomVisit)
            {
                Vector3 desk = playerDeskPoint.position;
                desk.z = player.transform.position.z;
                player.transform.position = desk;
                player.SetFacingDirection(playerFacing);
                if (listeningMusic != null)
                {
                    musicSource.clip = listeningMusic;
                    musicSource.loop = true;
                    musicSource.Play();
                    startedMusic = true;
                }
                yield return Delay(beforeAppearance);
                father.transform.position = fatherEntrancePoint.position;
                father.SetVisible(true);
                father.Face(Vector2.down);
                yield return Delay(afterAppearance);
                yield return father.WalkTo(fatherInsidePoint);
                yield return Delay(insideHold);
                yield return father.WalkTo(fatherEntrancePoint);
                yield return Delay(beforeDisappearance);
                father.SetVisible(false);
                yield return Delay(afterDisappearance);
            }
            else
            {
                if (stationaryFather != null)
                {
                    father.transform.position = stationaryFather.transform.position;
                    stationaryFather.SetActive(false);
                }
                father.SetVisible(true);
                yield return Delay(beforeDeparture);
                foreach (Transform point in exitWaypoints) yield return father.WalkTo(point);
                father.SetVisible(false);
                yield return Delay(beforeBagSound);
                if (plasticBagSound != null)
                {
                    var audioSettings = Resources.Load<GameAudioSettings>("GameAudioSettings");
                    float soundDuration = plasticBagDuration;
                    if (audioSettings != null && plasticBagSound == audioSettings.plasticBag)
                    {
                        soundDuration = audioSettings.plasticBagSeconds;
                        bagSource.volume = audioSettings.sfxVolume;
                    }
                    bagSource.clip = plasticBagSound;
                    bagSource.loop = false;
                    bagSource.Play();
                    yield return Delay(soundDuration > 0
                        ? Mathf.Min(soundDuration, plasticBagSound.length) : plasticBagSound.length);
                    bagSource.Stop();
                }
                else yield return Delay(missingSoundDuration);
                yield return Delay(beforeNarration);
                ownsNarration = true;
                narrationCompleted = false;
                narrationCancelled = false;
                Action finished = () => narrationCompleted = true;
                if (useStoryNarration)
                {
                    if (!dialogueUI.ResumePresentationDialogue(EventId, finished, () => narrationCancelled = true))
                    { Abort(); yield break; }
                }
                else if (afterExitLines != null && afterExitLines.Length > 0)
                    dialogueUI.Open(afterExitLines, null, finished);
                else dialogueUI.Open("", new[] { narration }, finished);
                if (!dialogueUI.IsOpen) { Abort(); yield break; }
                while (!narrationCompleted)
                {
                    if (narrationCancelled || !dialogueUI.IsOpen) { Abort(); yield break; }
                    yield return null;
                }
                ownsNarration = false;
            }
            Finish();
        }

        private static IEnumerator Delay(float seconds)
        {
            if (seconds > 0f) yield return new WaitForSeconds(seconds);
        }

        private void Update()
        {
            if (!IsPlaying) return;
            if (!allowWithout2015Stage && (GameFlowController.Instance == null ||
                GameFlowController.Instance.CurrentStage != StoryStage.HomePast2015))
            { Abort(); return; }
            // Movement is disabled by our lease, so this is the only dialogue
            // keyboard reader during the sequence. Esc cannot cancel forced narration.
            if (ownsNarration && dialogueUI != null && dialogueUI.IsOpen &&
                (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
                dialogueUI.NextLine();
        }

        private void Finish()
        {
            Action callback = completion;
            Release(false);
            callback?.Invoke();
            Completed?.Invoke(EventId);
            onCompleted.Invoke(EventId);
        }

        public void Abort()
        {
            if (!IsPlaying) return;
            if (routine != null) StopCoroutine(routine);
            Release(true);
            Aborted?.Invoke(EventId);
            onAborted.Invoke(EventId);
        }

        private void Release(bool aborted)
        {
            // Closing suspended story dialogue can synchronously cancel the
            // bridge. Mark released first so that cancellation cannot re-enter.
            IsPlaying = false;
            if (active == this) active = null;
            bool closeNarration = ownsNarration;
            ownsNarration = false;
            if (closeNarration && dialogueUI != null) dialogueUI.Close();
            if (bagSource != null) bagSource.Stop();
            if (startedMusic && musicSource != null) musicSource.Stop();
            startedMusic = false;
            if (aborted)
            {
                if (father != null)
                {
                    father.transform.position = originalActorPosition;
                    father.SetVisible(originalActorVisible);
                    father.Face(Vector2.down);
                }
                if (stationaryFather != null) stationaryFather.SetActive(originalNpcActive);
            }
            // Release our states before the story bridge releases its own lock.
            inputLease?.Dispose();
            inputLease = null;
            completion = null;
            routine = null;
            IsPlaying = false;
            if (active == this) active = null;
        }

        private void OnDisable() { Abort(); }
    }
}
