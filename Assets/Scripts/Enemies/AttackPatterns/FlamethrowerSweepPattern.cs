using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform), typeof(AudioSource))]
public sealed class FlamethrowerSweepPattern : EnemyAttackPattern
{
    public Sprite[] characterFrames;
    public Sprite[] fireFrames;
    public Sprite[] warningIcons;
    public Sprite warningChevron;
    public AudioClip warningSound;
    public AudioClip flamethrowerLoop;
    [Range(0f, 1f)] public float soundVolume = 0.55f;
    [Min(0.5f)] public float warningTime = 1.2f;
    [Min(1f)] public float sweepTime = 3f;
    [Min(0.1f)] public float recoveryTime = 0.5f;
    [Min(1)] public int sweepCount = 2;
    [Range(3f, 15f)] public float coneHalfAngle = 6f;

    public override bool ControlsEnemyAnimation => true;

    private enum Phase { Warning, Sweep, Recovery, Done }
    private Phase phase = Phase.Done;
    private float timer;
    private int sweepIndex;
    private DodgePhaseController owner;
    private RectTransform arena;
    private RectTransform layer;
    private FlameConeGraphic cone;
    private Image warningIcon;
    private Image[] chevrons;
    private Image[] flames;
    private AudioSource streamAudio;
    private Sprite restingSprite;
    private Vector2 origin;
    private float streamLength;
    private float edgeAngle;
    private bool streamPlaying;
    private float CrossingTime => Mathf.Min(1f, sweepTime / 3f);
    private float HalfSweep => (sweepTime - CrossingTime) * 0.5f;
    private float CrossingEnd => HalfSweep + CrossingTime;
    private const float StartHalfWidth = 13f;
    private float Spread => Mathf.Tan(coneHalfAngle * Mathf.Deg2Rad);

    public override void Initialize(DodgePhaseController controller, RectTransform arenaArea)
    {
        ClearProjectiles();
        owner = controller;
        arena = arenaArea;
        if (characterFrames == null || characterFrames.Length != 8 || fireFrames == null || fireFrames.Length == 0)
        {
            Debug.LogError("Flamethrower: assign eight character frames and animated flame sprites.", this);
            return;
        }
        warningTime = Mathf.Max(0.5f, warningTime);
        sweepTime = Mathf.Max(1f, sweepTime);
        recoveryTime = Mathf.Max(0.1f, recoveryTime);
        coneHalfAngle = Mathf.Clamp(coneHalfAngle, 3f, 15f);
        restingSprite = owner.EnemyImage != null ? owner.EnemyImage.sprite : null;
        origin = new Vector2(arena.rect.center.x, arena.rect.yMax + Mathf.Max(50f, arena.rect.height * 0.2f));
        Vector2 farCorner = new Vector2(arena.rect.xMax, arena.rect.yMin) - origin;
        streamLength = farCorner.magnitude + 32f;
        edgeAngle = Mathf.Atan2(farCorner.x, origin.y - arena.rect.yMax) * Mathf.Rad2Deg;
        var layerObject = new GameObject("FlamethrowerStream", typeof(RectTransform));
        layer = (RectTransform)layerObject.transform;
        layer.SetParent(transform, false);
        layer.sizeDelta = arena.rect.size;
        cone = new GameObject("ContinuousFlameCone", typeof(RectTransform), typeof(CanvasRenderer), typeof(FlameConeGraphic))
            .GetComponent<FlameConeGraphic>();
        cone.transform.SetParent(layer, false);
        cone.rectTransform.sizeDelta = arena.rect.size;
        cone.raycastTarget = false;
        flames = new Image[24];
        for (int i = 0; i < flames.Length; i++) flames[i] = MakeImage("FlowingFlame");
        warningIcon = MakeImage("IgnitionWarning");
        warningIcon.rectTransform.sizeDelta = new Vector2(64, 64);
        chevrons = new Image[3];
        for (int i = 0; i < chevrons.Length; i++)
        {
            chevrons[i] = MakeImage("SweepDirection");
            chevrons[i].sprite = warningChevron;
            chevrons[i].rectTransform.sizeDelta = new Vector2(38, 38);
        }
        streamAudio = GetComponent<AudioSource>();
        streamAudio.playOnAwake = false;
        streamAudio.spatialBlend = 0f;
        streamAudio.loop = true;
        streamAudio.clip = flamethrowerLoop;
        phase = Phase.Warning;
        timer = 0f;
        sweepIndex = 0;
        PlaySfx(warningSound, soundVolume);
        UpdateVisuals();
    }

    public override void Tick(float deltaTime, Vector2 essenceBefore, Vector2 essenceAfter, float essenceRadius)
    {
        if (layer == null || deltaTime <= 0f) return;
        float remaining = deltaTime;
        while (remaining > 0f && phase != Phase.Done)
        {
            float duration = phase == Phase.Warning ? warningTime : phase == Phase.Sweep ? sweepTime : recoveryTime;
            float boundary = duration;
            if (phase == Phase.Sweep && timer < CrossingEnd)
                boundary = timer < HalfSweep ? HalfSweep : CrossingEnd;
            float step = Mathf.Min(remaining, boundary - timer);
            if (phase == Phase.Sweep && IsFiring(timer))
            {
                float startFraction = (deltaTime - remaining) / deltaTime;
                float endFraction = (deltaTime - remaining + step) / deltaTime;
                CheckHits(timer, timer + step, Vector2.Lerp(essenceBefore, essenceAfter, startFraction),
                    Vector2.Lerp(essenceBefore, essenceAfter, endFraction), essenceRadius);
            }
            timer = step >= boundary - timer ? boundary : timer + step;
            remaining -= step;
            if (timer >= duration)
            {
                timer = 0f;
                NextPhase();
            }
        }
        UpdateVisuals();
    }

    private void NextPhase()
    {
        if (phase == Phase.Warning)
        {
            phase = Phase.Sweep;
        }
        else if (phase == Phase.Sweep)
        {
            phase = Phase.Recovery;
        }
        else
        {
            sweepIndex++;
            phase = sweepIndex >= Mathf.Max(1, sweepCount) ? Phase.Done : Phase.Warning;
            if (phase == Phase.Warning)
                PlaySfx(warningSound, soundVolume);
        }
    }

    private bool IsFiring(float time) => time < HalfSweep || time >= CrossingEnd;

    private float Angle(float time)
    {
        float activeTime = time < HalfSweep ? time : Mathf.Max(HalfSweep, time - CrossingTime);
        float progress = Mathf.Clamp01(activeTime / (2f * HalfSweep));
        float angle = Mathf.Lerp(-edgeAngle, edgeAngle, progress);
        return sweepIndex % 2 == 0 ? angle : -angle;
    }

    private static Vector2 Forward(float angle)
    {
        float radians = angle * Mathf.Deg2Rad;
        return new Vector2(Mathf.Sin(radians), -Mathf.Cos(radians));
    }

    private void CheckHits(float startTime, float endTime, Vector2 before, Vector2 after, float radius)
    {
        float startAngle = Angle(startTime);
        float endAngle = Angle(endTime);
        int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(endAngle - startAngle) / 1.5f,
            Vector2.Distance(before, after) / Mathf.Max(2f, radius * 0.5f))));
        for (int i = 0; i <= steps; i++)
        {
            float fraction = (float)i / steps;
            Vector2 direction = Forward(Mathf.Lerp(startAngle, endAngle, fraction));
            Vector2 relative = Vector2.Lerp(before, after, fraction) - origin;
            float along = Vector2.Dot(relative, direction);
            float sideways = Mathf.Abs(relative.x * direction.y - relative.y * direction.x);
            float width = StartHalfWidth + Mathf.Clamp(along, 0f, streamLength) * Spread;
            if (along >= -radius && along <= streamLength + radius && sideways <= width + radius)
            {
                owner.TryTakeHit();
                return;
            }
        }
    }

    private void UpdateVisuals()
    {
        bool crossing = phase == Phase.Sweep && !IsFiring(timer);
        bool firing = phase == Phase.Sweep && !crossing;
        bool warning = phase == Phase.Warning;
        float angle = Angle(phase == Phase.Sweep ? timer : 0f);
        Vector2 direction = Forward(angle);
        float pulse = 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(timer * 12f));
        cone.enabled = firing || warning;
        cone.SetCone(origin, direction, streamLength, StartHalfWidth,
            StartHalfWidth + streamLength * Spread, warning,
            new Color(1f, 0.43f, 0.09f, 0.3f * pulse));
        warningIcon.enabled = warning && warningIcons != null && warningIcons.Length > 0;
        bool sweepsRight = sweepIndex % 2 == 0;
        float startSide = sweepsRight ? -1f : 1f;
        float warningInset = Mathf.Min(40f, arena.rect.width * 0.1f);
        float warningX = arena.rect.center.x + startSide * (arena.rect.width * 0.5f - warningInset);
        if (warningIcon.enabled)
        {
            warningIcon.sprite = warningIcons[Mathf.FloorToInt(timer * 8f) % warningIcons.Length];
            warningIcon.rectTransform.anchoredPosition = new Vector2(warningX, arena.rect.yMax - 45f);
        }
        for (int i = 0; i < chevrons.Length; i++)
        {
            Image arrow = chevrons[i];
            arrow.enabled = (warning || crossing) && warningChevron != null;
            arrow.color = new Color(1f, 0.72f, 0.23f, pulse);
            float spacing = Mathf.Min(48f, arena.rect.width / 9f);
            arrow.rectTransform.anchoredPosition = new Vector2((i - 1) * spacing, arena.rect.yMax - 45f);
            bool pointsRight = crossing ? !sweepsRight : sweepsRight;
            // The source chevron points down, so positive Z rotation points it right.
            arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, pointsRight ? 90f : -90f);
        }
        for (int i = 0; i < flames.Length; i++)
        {
            Image flame = flames[i];
            flame.enabled = firing;
            if (!firing) continue;
            float distance = Mathf.Repeat(i * streamLength / flames.Length + timer * 540f, streamLength);
            float width = StartHalfWidth + distance * Spread;
            flame.sprite = fireFrames[(Mathf.FloorToInt(timer * 12f) + i) % fireFrames.Length];
            flame.rectTransform.anchoredPosition = origin + direction * distance;
            flame.rectTransform.sizeDelta = new Vector2(width * 2.2f, Mathf.Max(90f, width * 2.4f));
            flame.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
        }
        if (firing != streamPlaying)
        {
            streamPlaying = firing;
            if (firing && flamethrowerLoop != null) streamAudio.Play();
            else streamAudio.Stop();
        }
        if (firing)
        {
            float sinceIgnition = timer < HalfSweep ? timer : timer - CrossingEnd;
            float untilCutoff = (timer < HalfSweep ? HalfSweep : sweepTime) - timer;
            streamAudio.volume = soundVolume * Mathf.Clamp01(Mathf.Min(sinceIgnition / 0.08f, untilCutoff / 0.12f));
        }
        if (owner.EnemyImage == null) return;
        int frame = 7;
        if (warning) frame = Mathf.Min(2, Mathf.FloorToInt(timer / warningTime * 3f));
        if (firing)
        {
            float progress = timer / sweepTime;
            frame = 3 + Mathf.Min(2, Mathf.FloorToInt(progress * 3f));
        }
        if (phase == Phase.Recovery && timer < recoveryTime * 0.5f) frame = 6;
        owner.EnemyImage.sprite = characterFrames[frame];
        owner.EnemyImage.enabled = true;
    }

    private Image MakeImage(string objectName)
    {
        var obj = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        obj.transform.SetParent(layer, false);
        var image = obj.GetComponent<Image>();
        image.raycastTarget = false;
        image.preserveAspect = true;
        return image;
    }

    public override void ClearProjectiles()
    {
        phase = Phase.Done;
        streamPlaying = false;
        StopSfx();
        if (streamAudio != null) streamAudio.Stop();
        if (layer != null)
        {
            layer.gameObject.SetActive(false);
            Destroy(layer.gameObject);
            layer = null;
        }
        if (owner != null && owner.EnemyImage != null) owner.EnemyImage.sprite = restingSprite;
    }

    private void OnDisable() => ClearProjectiles();
}
