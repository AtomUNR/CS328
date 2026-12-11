using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class PathSpeedPad : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float multiplier = 1.4f;

    public void Configure(float speedMultiplier) => multiplier = speedMultiplier;

    private void Start()
    {
        BoxCollider2D groundTrigger = GetComponent<BoxCollider2D>();
        Vector2 size = groundTrigger.size * 1.25f;
        groundTrigger.size = size;
        Color color = multiplier > 1f ? new Color32(36, 135, 105, 235) : new Color32(151, 78, 34, 235);
        SpriteRenderer plate = HazardFx.Make(transform, "Plate", HazardFx.Square, color, -10);
        plate.transform.localScale = size;
        float direction = multiplier > 1f ? 1f : -1f;
        for (int index = -1; index <= 1; index++)
        for (int side = -1; side <= 1; side += 2)
        {
            SpriteRenderer stroke = HazardFx.Make(transform, "Chevron stroke", HazardFx.Square, Color.white, -9);
            stroke.transform.localPosition = new Vector2(index * 0.7f + side * 0.13f, 0f);
            stroke.transform.localScale = new Vector3(0.47f, 0.15f, 1f);
            stroke.transform.localRotation = Quaternion.Euler(0f, 0f, -side * direction * 45f);
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (other.attachedRigidbody != null &&
            other.attachedRigidbody.TryGetComponent(out CharacterMovement movement))
            movement.ApplyGroundSpeed(multiplier);
    }
}
