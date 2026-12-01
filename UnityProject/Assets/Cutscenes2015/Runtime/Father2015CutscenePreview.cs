using UnityEngine;

namespace GameOff.Cutscenes2015
{
    // Test scene only: the two sequences remain independent, with walking in between.
    public sealed class Father2015CutscenePreview : MonoBehaviour
    {
        [SerializeField] private Father2015Cutscene visit;
        [SerializeField] private Father2015Cutscene departure;
        [SerializeField] private DialogueUI dialogue;
        [SerializeField] private GameObject stationaryFather;
        private string status = "Ready";

        private void Start()
        {
            visit.Completed += id => status = "Visit finished. Walk freely; then start the father dialogue.";
            departure.Completed += id => status = "Departure, sound wait and narration finished. Controls restored.";
        }

        private void Update()
        {
            if (visit.IsPlaying || departure.IsPlaying || dialogue.IsOpen) return;
            if (Input.GetKeyDown(KeyCode.Alpha1)) StartVisit();
            if (Input.GetKeyDown(KeyCode.Alpha2)) StartDepartureDialogue();
        }

        private void StartVisit()
        {
            if (visit.TryPlay()) status = "Visit running; WASD / F / Esc are blocked.";
        }

        private void StartDepartureDialogue()
        {
            stationaryFather.SetActive(true);
            status = "Press Enter to close the father dialogue and start departure.";
            dialogue.Open("父亲", new[] { "那我就扔了" }, () => departure.TryPlay());
        }

        private void OnGUI()
        {
            GUI.Box(new Rect(10, 10, 620, 125), "2015 independent cutscene preview");
            GUI.Label(new Rect(20, 35, 600, 25), "1: no-dialogue visit | 2: father dialogue -> departure | WASD: walk | Enter: next line");
            GUI.Label(new Rect(20, 60, 600, 25), status);
            GUI.Label(new Rect(20, 85, 600, 25), "Audio is unassigned: bag sound uses a 1.5s placeholder wait.");
            GUI.enabled = !visit.IsPlaying && !departure.IsPlaying && !dialogue.IsOpen;
            if (GUI.Button(new Rect(20, 110, 200, 20), "Start visit")) StartVisit();
            if (GUI.Button(new Rect(230, 110, 200, 20), "Start father dialogue")) StartDepartureDialogue();
            GUI.enabled = true;
        }
    }
}
