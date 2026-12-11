using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class PathSpeedPad : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float multiplier = 1.4f;

    public void Configure(float speedMultiplier) => multiplier = speedMultiplier;

    private void Start()
    {
        Vector2 size = GetComponent<BoxCollider2D>().size;
        Color color = multiplier > 1f ? new Color32(36, 135, 105, 235) : new Color32(151, 78, 34, 235);
        SpriteRenderer plate = HazardFx.Make(transform, "Plate", HazardFx.Square, color, -10);
        plate.transform.localScale = size;
        for (int index = -1; index <= 1; index++)
        {
            SpriteRenderer dash = HazardFx.Make(transform, "Marker", HazardFx.Square, Color.white, -9);
            dash.transform.localPosition = new Vector2(index * 0.45f, 0f);
            dash.transform.localScale = new Vector3(0.11f, 0.42f, 1f);
            dash.transform.localRotation = Quaternion.Euler(0f, 0f, multiplier > 1f ? -30f : 30f);
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (other.attachedRigidbody != null &&
            other.attachedRigidbody.TryGetComponent(out CharacterMovement movement))
            movement.ApplyGroundSpeed(multiplier);
    }
}
