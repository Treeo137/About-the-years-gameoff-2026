using UnityEngine;

public class SceneEntryPoint : MonoBehaviour
{
    [SerializeField] private string _entryId;

    [Tooltip("进入这张地图后，摄像机应放置的位置")]
    [SerializeField] private Transform _cameraAnchor;

    public string EntryId => _entryId;
    public Transform CameraAnchor => _cameraAnchor;
}
