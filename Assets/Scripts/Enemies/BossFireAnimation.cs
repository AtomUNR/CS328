using System.Collections;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Plays the dragon boss's "shoots fire into the air" animation on its SpriteRenderer: the three heads rear back,
/// flames build up into tall plumes, then die away. The frames are made by Tools/Tiles/generate_dragon_fire.py.
///
/// Add this to the dragon next to its SpriteRenderer (the frames fill in by themselves), then call Play() from
/// an attack, or tick "Loop For Preview" to watch it on its own. Right-click the component title and choose
/// "Play Fire Animation" to try it in Play mode.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class BossFireAnimation : MonoBehaviour
{
    [Header("Frames")]
    [SerializeField] private Sprite idleSprite;
    [SerializeField] private Sprite[] frames;
    [SerializeField, Min(1f)] private float framesPerSecond = 10f;

    [Header("Preview")]
    [SerializeField] private bool loopForPreview;
    [SerializeField, Min(0f)] private float secondsBetweenLoops = 1.5f;

    private SpriteRenderer spriteRenderer;
    private Coroutine playing;

    public bool IsPlaying => playing != null;

    /// <summary>Seconds one run of the animation takes. Use it to time a fire attack to the flames.</summary>
    public float Duration => frames == null || frames.Length == 0 ? 0f : frames.Length / framesPerSecond;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        if (loopForPreview) StartCoroutine(LoopRoutine());
    }

    /// <summary>Plays the animation once, then goes back to the idle picture.</summary>
    public void Play()
    {
        if (frames == null || frames.Length == 0) return;
        if (playing != null) StopCoroutine(playing);
        playing = StartCoroutine(PlayRoutine());
    }

    /// <summary>Stops the animation and shows the idle picture.</summary>
    public void Stop()
    {
        if (playing != null) StopCoroutine(playing);
        playing = null;
        if (idleSprite != null) spriteRenderer.sprite = idleSprite;
    }

    private IEnumerator PlayRoutine()
    {
        float step = 1f / framesPerSecond;
        foreach (Sprite frame in frames)
        {
            spriteRenderer.sprite = frame;
            yield return new WaitForSeconds(step);
        }
        playing = null;
        if (idleSprite != null) spriteRenderer.sprite = idleSprite;
    }

    private IEnumerator LoopRoutine()
    {
        while (true)
        {
            Play();
            yield return new WaitForSeconds(Duration + secondsBetweenLoops);
        }
    }

    [ContextMenu("Play Fire Animation")]
    private void PlayFromMenu()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        Play();
    }

#if UNITY_EDITOR
    private const string FrameFolder = "Assets/Art/Enemies/Dragon/";

    // Called when the component is added: finds the frame pictures so there is nothing to drag in by hand.
    private void Reset()
    {
        idleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(FrameFolder + "Dragon_Idle.png");
        var list = new System.Collections.Generic.List<Sprite>();
        for (int i = 0; i < 64; i++)
        {
            Sprite frame = AssetDatabase.LoadAssetAtPath<Sprite>(FrameFolder + "Dragon_Fire_" + i.ToString("00") + ".png");
            if (frame == null) break;
            list.Add(frame);
        }
        frames = list.ToArray();
        var renderer = GetComponent<SpriteRenderer>();
        if (renderer != null && renderer.sprite == null) renderer.sprite = idleSprite;
    }
#endif
}
