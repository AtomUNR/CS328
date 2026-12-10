using UnityEngine;

/// <summary>
/// A small cloud that floats sideways across the level and loops back round the other side.
/// Used for the sky on the Tower Roof; it sits behind the roof, in front of the sky picture.
/// </summary>
public class DriftingCloud : MonoBehaviour
{
    [SerializeField] private float speed = 0.3f;          // world units per second (negative drifts left)
    [SerializeField] private float halfWidth = 19f;        // the cloud wraps when it goes this far from x = 0

    private void Update()
    {
        Vector3 p = transform.position;
        p.x += speed * Time.deltaTime;
        if (p.x > halfWidth) p.x -= halfWidth * 2f;
        else if (p.x < -halfWidth) p.x += halfWidth * 2f;
        transform.position = p;
    }
}
