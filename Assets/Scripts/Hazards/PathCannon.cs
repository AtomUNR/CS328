using UnityEngine;

public sealed class PathCannon : MonoBehaviour
{
    [SerializeField, Min(0.5f)] private float halfWidth = 3f;
    [SerializeField, Min(0f)] private float delay;
    private const float Cycle = 2.6f;
    private const float Warning = 0.65f;
    private const float Flight = 0.62f;
    private const float HitRadius = 0.42f;
    private static readonly Color Iron = new Color32(52, 50, 59, 255);
    private static readonly Color Brass = new Color32(184, 135, 74, 255);
    private static readonly Color Flash = new Color32(255, 181, 70, 255);
    private Player player;
    private BattleManager battle;
    private SpriteRenderer left, right, shot;
    private float elapsed;
    private bool fromLeft = true;
    private bool hit;

    public void Configure(float offset) => delay = offset;

    private void Start()
    {
        player = FindAnyObjectByType<Player>();
        battle = FindAnyObjectByType<BattleManager>();
        left = MakeCannon(-1);
        right = MakeCannon(1);
        shot = Piece("Cannonball", Vector2.zero, Vector2.one * 0.37f, Flash, 8);
        shot.enabled = false;
        elapsed = -delay;
    }

    private SpriteRenderer MakeCannon(int side)
    {
        float x = side * halfWidth;
        Piece("Cannon carriage", new Vector2(x, -0.09f), new Vector2(0.76f, 0.56f), Brass, 4);
        Piece("Cannon barrel", new Vector2(x - side * 0.19f, 0.04f), new Vector2(0.76f, 0.29f), Iron, 5);
        return Piece("Cannon muzzle", new Vector2(x - side * 0.56f, 0f), new Vector2(0.18f, 0.41f), Brass, 6);
    }

    private SpriteRenderer Piece(string label, Vector2 position, Vector2 size, Color color, int order)
    {
        SpriteRenderer sprite = HazardFx.Make(transform, label, HazardFx.Square, color, order);
        sprite.transform.localPosition = position;
        sprite.transform.localScale = size;
        return sprite;
    }

    private void Update()
    {
        if (HazardFx.PlayerBusy(player, battle))
        {
            shot.enabled = false;
            left.color = right.color = Brass;
            return;
        }

        float previous = elapsed;
        elapsed += Time.deltaTime;
        left.color = right.color = Brass;
        shot.enabled = false;

        if (elapsed >= 0f && elapsed < Warning)
            (fromLeft ? left : right).color = Color.Lerp(Brass, Flash, Mathf.PingPong(elapsed * 8f, 1f));

        if (elapsed >= Warning && previous < Warning + Flight)
        {
            Vector2 start = BallPosition(previous);
            Vector2 end = BallPosition(elapsed);
            shot.transform.localPosition = end;
            shot.enabled = elapsed < Warning + Flight;
            Vector2 feet = transform.InverseTransformPoint(player.transform.position);
            float closestX = Mathf.Clamp(feet.x, Mathf.Min(start.x, end.x), Mathf.Max(start.x, end.x));
            if (!hit && (feet - new Vector2(closestX, 0f)).sqrMagnitude <= HitRadius * HitRadius)
            {
                hit = true;
                HazardFx.Hurt(player, 2, Flash);
            }
        }

        if (elapsed >= Cycle)
        {
            elapsed -= Cycle;
            fromLeft = !fromLeft;
            hit = false;
        }
    }

    private Vector2 BallPosition(float time)
    {
        float progress = Mathf.Clamp01((time - Warning) / Flight);
        float x = Mathf.Lerp(-halfWidth + 0.56f, halfWidth - 0.56f, progress);
        return new Vector2(fromLeft ? x : -x, 0f);
    }
}
