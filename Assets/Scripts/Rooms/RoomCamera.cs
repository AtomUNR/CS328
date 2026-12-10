using UnityEngine;

/// <summary>
/// Camera for the room-based levels. Frames the current Room: locked to its centre, or following the
/// player along one axis. If a room is smaller than the screen it is centred, which leaves the black void
/// around it. Put this on the Main Camera instead of CameraFollow.
/// </summary>
[RequireComponent(typeof(Camera))]
public sealed class RoomCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [Tooltip("Half the screen height in tiles. 9 shows 18 tiles top to bottom (and 32 across at 16:9).")]
    [SerializeField, Min(2f)] private float viewHalfHeight = 9f;

    private Camera cam;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = viewHalfHeight;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;   // the void
        Room.Entered += OnRoomEntered;
    }

    private void OnDestroy()
    {
        Room.Entered -= OnRoomEntered;
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

    private void OnRoomEntered(Room room)
    {
        Snap();
    }

    private void Start()
    {
        Snap();
    }

    private void LateUpdate()
    {
        Snap();
    }

    private void Snap()
    {
        if (cam == null) cam = GetComponent<Camera>();
        Vector3 p = transform.position;
        Room room = Room.Current;

        if (room == null)
        {
            if (target != null) { p.x = target.position.x; p.y = target.position.y; }
            transform.position = p;
            return;
        }

        cam.backgroundColor = room.voidColor;
        Rect b = room.Bounds;
        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;
        Vector2 follow = target != null ? (Vector2)target.position : b.center;

        float x = b.center.x, y = b.center.y;
        if (room.cameraMode == RoomCameraMode.ScrollHorizontal && b.width > halfW * 2f)
            x = Mathf.Clamp(follow.x, b.xMin + halfW, b.xMax - halfW);
        if (room.cameraMode == RoomCameraMode.ScrollVertical && b.height > halfH * 2f)
            y = Mathf.Clamp(follow.y, b.yMin + halfH, b.yMax - halfH);

        transform.position = new Vector3(x, y, p.z);
    }
}
