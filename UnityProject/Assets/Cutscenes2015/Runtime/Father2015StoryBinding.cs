using UnityEngine;

namespace GameOff.Cutscenes2015
{
    // One scene instance registers one complete sequence. Story dialogue owns
    // its flags; the binding only reports actual presentation completion.
    [DefaultExecutionOrder(-200)]
    public sealed class Father2015StoryBinding : MonoBehaviour
    {
        [SerializeField] private Father2015Cutscene cutscene;
        [SerializeField] private GameObject stationaryFather;
        [SerializeField] private string requiredVisibilityFlag;
        private StoryEventPlaybackBridge bridge;
        private GameFlowController flow;

        private void OnEnable()
        {
            if (cutscene == null) cutscene = GetComponent<Father2015Cutscene>();
            if (cutscene != null)
            {
                cutscene.Completed += OnCompleted;
                cutscene.Aborted += OnAborted;
            }
            BindSystems();
        }

        private void Start() { BindSystems(); }
        private void Update() { BindSystems(); }

        private void BindSystems()
        {
            if (cutscene == null) return;
            if (bridge != StoryEventPlaybackBridge.Instance)
            {
                UnbindBridge();
                bridge = StoryEventPlaybackBridge.Instance;
                if (bridge != null)
                {
                    bridge.RegisterHandler(cutscene.EventId, Play);
                    bridge.OnEventCancelled += OnCancelled;
                }
            }
            if (flow != GameFlowController.Instance)
            {
                UnbindFlow();
                flow = GameFlowController.Instance;
                if (flow != null)
                {
                    flow.OnWorldContextChanged += RefreshFather;
                    flow.OnFlagChanged += OnFlagChanged;
                }
                RefreshFather();
            }
        }

        private void Play(string eventId)
        {
            if (!cutscene.TryPlay())
            {
                Debug.LogError("2015演出未能开始，未推进剧情：" + eventId, this);
                bridge.CancelEvent(eventId);
            }
        }

        private void OnCompleted(string eventId) { bridge?.ReportEventCompleted(eventId); }
        private void OnAborted(string eventId)
        {
            RefreshFather();
            bridge?.CancelEvent(eventId);
        }
        private void OnCancelled(string eventId)
        {
            if (cutscene != null && eventId == cutscene.EventId) cutscene.Abort();
        }

        private void OnFlagChanged(string flag, bool value)
        {
            if (flag == requiredVisibilityFlag || flag == "father_clothes_2015_completed") RefreshFather();
        }

        private void RefreshFather()
        {
            if (stationaryFather == null || (cutscene != null && cutscene.IsPlaying)) return;
            stationaryFather.SetActive(flow != null && flow.CurrentStage == StoryStage.HomePast2015 &&
                flow.HasFlag(requiredVisibilityFlag) &&
                !flow.HasFlag("father_clothes_2015_completed"));
        }

        private void UnbindBridge()
        {
            if (bridge == null) return;
            bridge.UnregisterHandler(cutscene.EventId, Play);
            bridge.OnEventCancelled -= OnCancelled;
        }

        private void UnbindFlow()
        {
            if (flow == null) return;
            flow.OnWorldContextChanged -= RefreshFather;
            flow.OnFlagChanged -= OnFlagChanged;
        }

        private void OnDisable()
        {
            if (cutscene != null)
            {
                cutscene.Abort();
                cutscene.Completed -= OnCompleted;
                cutscene.Aborted -= OnAborted;
            }
            UnbindBridge();
            UnbindFlow();
            bridge = null;
            flow = null;
        }
    }
}
