using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// VR guide arrows for MANY targets at once. Every registered target gets its own arrow,
/// which floats in front of the player's eyes on an oval and points toward the target
/// whenever it's outside the player's view. Arrows stay registered until you remove them
/// (RemoveTarget / ClearTargets) or disable this component.
///
/// The arrow prefab can be EITHER:
///   A) a UI Image (sprite pointing UP) -> Arrow Parent must be under a World Space canvas, or
///   B) a GameObject with a SpriteRenderer (sprite pointing UP) -> no canvas needed at all
///      (Arrow Parent can be left empty).
///
/// Setup:
/// 1. Make the arrow prefab (A or B). A template object in the scene also works; it gets hidden.
/// 2. Put THIS script on any other object (e.g. an empty "GuideArrowsManager").
/// 3. Assign Arrow Prefab and Cam (drag your VR center eye camera in by hand).
/// 4. Add targets in the inspector (Starting Targets), or at runtime with AddTarget().
/// 5. Press Play and read the Console: this script reports what it's doing and what's wrong.
/// </summary>
public class OffscreenArrowsVR : MonoBehaviour
{
    [Serializable]
    public class StartingTarget
    {
        public Transform target;
        public Color color = Color.white;
    }

    private class Guide
    {
        public Transform target;
        public Transform arrow;
        public CanvasGroup group;          // fades UI Images
        public SpriteRenderer[] sprites;   // fades Sprite Renderers
        public Color[] spriteColors;       // their original colors
        public float alpha;
        public bool visible;
        public bool removing;    // fading out, will be destroyed when invisible
        public bool snap = true; // first frame: jump into place instead of flying in from the origin
    }

    [Header("References")]
    [SerializeField] private GameObject arrowPrefab;
    [Tooltip("Optional parent for UI Image arrows (must be under a World Space Canvas). SpriteRenderer arrows are created at the scene root so a moving/scaled parent cannot pin them in place.")]
    [SerializeField] private Transform arrowParent;
    [Tooltip("Drag your VR center eye camera here. If empty, Camera.main is used.")]
    [SerializeField] private Camera cam;

    [Header("Targets")]
    [Tooltip("Targets registered when the scene starts. More can be added at runtime.")]
    [SerializeField] private List<StartingTarget> startingTargets = new List<StartingTarget>();
    [Tooltip("If a target's GameObject is switched off, its arrow hides until it's switched back on.")]
    [SerializeField] private bool hideWhenTargetInactive = true;

    [Header("Look")]
    [Tooltip("Real-world size of each arrow in meters. The script resizes the arrow to this, " +
             "so canvas scale and prefab scale don't matter. 0 = keep the prefab's own size.")]
    [SerializeField] private float arrowSize = 0.12f;

    [Header("Placement (meters, relative to the eyes)")]
    [SerializeField] private float distance = 1.2f;
    [SerializeField] private float radiusX = 0.45f;
    [SerializeField] private float radiusY = 0.25f;

    [Header("Visibility (degrees away from where you're looking)")]
    [Tooltip("An arrow appears when its target is further than this from your view direction.")]
    [SerializeField] private float showAngle = 40f;
    [Tooltip("An arrow disappears when its target is closer than this. Keep it below Show Angle.")]
    [SerializeField] private float hideAngle = 25f;
    [SerializeField] private float fadeSpeed = 6f;

    [Header("Smoothing")]
    [SerializeField] private float followSpeed = 12f;
    [Tooltip("-90 = sprite points UP, 0 = sprite points RIGHT.")]
    [SerializeField] private float spriteAngleOffset = -90f;

    [Header("Debug")]
    [Tooltip("Prints what the script is doing in the Console (arrows created, shown, hidden).")]
    [SerializeField] private bool debugLogs = true;

    private readonly List<Guide> guides = new List<Guide>();
    private bool warnedNoCamera;

    /// <summary>How many targets currently have an arrow.</summary>
    public int TargetCount => guides.Count;

    private void Awake()
    {
        if (cam == null) cam = Camera.main;

        if (arrowPrefab == null)
        {
            Debug.LogError($"{name}: OffscreenArrowsVR needs an Arrow Prefab.", this);
            enabled = false;
            return;
        }

        // A template that lives in the scene and stays active would sit there visible and
        // motionless (only the copies get moved), so switch it off.
        if (arrowPrefab.scene.IsValid() && arrowPrefab.activeSelf)
        {
            arrowPrefab.SetActive(false);
            if (debugLogs)
                Debug.Log($"{name}: Arrow Prefab '{arrowPrefab.name}' is a scene object; it was deactivated " +
                          "and will only be used as a template.", this);
        }

        if (arrowParent != null)
        {
            // Positions are in WORLD space, so a canvas holding the arrows must be World Space.
            Canvas canvas = arrowParent.GetComponentInParent<Canvas>();
            if (canvas != null && canvas.rootCanvas.renderMode != RenderMode.WorldSpace)
            {
                Debug.LogWarning($"{name}: Arrow Parent is under a canvas that isn't World Space " +
                                 $"(it's {canvas.rootCanvas.renderMode}). The arrows will not follow the targets. " +
                                 "Set the Canvas to World Space.", canvas);
            }
        }

        if (debugLogs && cam != null)
        {
            Debug.Log($"{name}: guiding relative to camera '{cam.name}' (parent: " +
                      $"{(cam.transform.parent != null ? cam.transform.parent.name : "none")}). " +
                      "For Meta XR, Cam should be the tracked Center Eye / HMD camera.", this);
        }
        else if (cam == null)
        {
            Debug.LogWarning($"{name}: no camera was found in Awake. Assign the tracked Center Eye camera to Cam.", this);
        }
    }

    private void Start()
    {
        foreach (var s in startingTargets)
            if (s.target != null) Add(s.target, true, s.color);

        if (debugLogs && guides.Count == 0)
        {
            Debug.Log($"{name}: no targets yet. Arrows only exist after Starting Targets or AddTarget().", this);
        }
    }

    private void OnEnable()
    {
        // Comes back after a manual disable: show the arrows again, placed correctly.
        foreach (var g in guides)
        {
            if (g.arrow == null) continue;
            g.arrow.gameObject.SetActive(true);
            g.snap = true;
        }
    }

    private void OnDisable()
    {
        // Disabling this component hides every arrow, otherwise they'd freeze in mid-air.
        foreach (var g in guides)
            if (g.arrow != null) g.arrow.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        foreach (var g in guides)
            if (g.arrow != null) Destroy(g.arrow.gameObject);
        guides.Clear();
    }

    // ---- Public API (UnityEvent friendly) -------------------------------------------

    /// <summary>Start guiding the player toward this target (keeps the prefab's own color).</summary>
    public void AddTarget(Transform target)
    {
        Add(target, false, Color.white);
    }

    /// <summary>Same, but tints this target's arrow so the player can tell them apart.</summary>
    public void AddTarget(Transform target, Color color)
    {
        Add(target, true, color);
    }

    /// <summary>Stop guiding toward this target. Its arrow fades out, then goes away.</summary>
    public void RemoveTarget(Transform target)
    {
        foreach (var g in guides)
            if (g.target == target) g.removing = true;
    }

    /// <summary>Remove every arrow.</summary>
    public void ClearTargets()
    {
        foreach (var g in guides) g.removing = true;
    }

    // ---- Creating arrows ------------------------------------------------------------

    private void Add(Transform target, bool useColor, Color color)
    {
        if (target == null || arrowPrefab == null) return;

        // Already guiding to it? If it was on its way out, just keep it.
        foreach (var g in guides)
        {
            if (g.target != target) continue;
            g.removing = false;
            return;
        }

        // UI arrows need a World Space Canvas parent. SpriteRenderer arrows do not.
        // Keeping SpriteRenderer arrows unparented avoids another moving/scaled XR rig
        // transform (or a Canvas transform) overriding their world-space placement.
        Graphic[] prefabGraphics = arrowPrefab.GetComponentsInChildren<Graphic>(true);
        SpriteRenderer[] prefabSprites = arrowPrefab.GetComponentsInChildren<SpriteRenderer>(true);
        bool isUiOnlyPrefab = prefabGraphics.Length > 0 && prefabSprites.Length == 0;
        Transform instanceParent = isUiOnlyPrefab ? arrowParent : null;

        GameObject go = instanceParent != null
            ? Instantiate(arrowPrefab, instanceParent, false)
            : Instantiate(arrowPrefab);
        go.SetActive(true);
        go.name = "Arrow_" + target.name;

        Graphic[] graphics = go.GetComponentsInChildren<Graphic>(true);
        SpriteRenderer[] sprites = go.GetComponentsInChildren<SpriteRenderer>(true);

        if (graphics.Length == 0 && sprites.Length == 0)
        {
            Debug.LogWarning($"{name}: the arrow prefab has no UI Image and no SpriteRenderer, so there's nothing to show.", this);
        }

        if (graphics.Length > 0 && go.GetComponentInParent<Canvas>() == null)
        {
            Debug.LogWarning($"{name}: the arrow contains a UI Graphic but isn't under a Canvas, so it won't render. " +
                             "Assign Arrow Parent under a World Space Canvas, or use a SpriteRenderer prefab instead.", this);
        }

        if (sprites.Length > 0 && go.GetComponentInChildren<Rigidbody>(true) != null)
        {
            Debug.LogWarning($"{name}: '{go.name}' contains a Rigidbody. A non-kinematic Rigidbody may override transform movement; " +
                             "remove it or make it kinematic if the arrow is meant to be positioned by this script.", go);
        }

        if (go.GetComponentInChildren<Animator>(true) != null)
        {
            Debug.LogWarning($"{name}: '{go.name}' contains an Animator. Check that an animation is not driving the arrow's Transform.", go);
        }

        // UI Images fade through a CanvasGroup.
        CanvasGroup group = null;
        if (graphics.Length > 0)
        {
            group = go.GetComponent<CanvasGroup>();
            if (group == null) group = go.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false; // never steal clicks/pokes from the real UI
        }

        // Tint, if asked.
        if (useColor)
        {
            foreach (var graphic in graphics) graphic.color = color;
            foreach (var sr in sprites) sr.color = color;
        }

        // Sprite Renderers ignore CanvasGroup, so remember their colors and fade them by hand.
        Color[] spriteColors = new Color[sprites.Length];
        for (int i = 0; i < sprites.Length; i++) spriteColors[i] = sprites[i].color;

        if (arrowSize > 0f) ApplyArrowSize(go.transform);

        var guide = new Guide
        {
            target = target,
            arrow = go.transform,
            group = group,
            sprites = sprites,
            spriteColors = spriteColors,
            alpha = 0f
        };
        ApplyAlpha(guide);
        guides.Add(guide);

        if (debugLogs)
        {
            string kind = graphics.Length > 0 ? "UI Image" : (sprites.Length > 0 ? "SpriteRenderer" : "unknown");
            Debug.Log($"{name}: arrow created for '{target.name}' ({kind}, about {arrowSize:0.00} m).", go);
        }
    }

    /// <summary>Scales the arrow so it ends up about arrowSize meters across, whatever the canvas scale.</summary>
    private void ApplyArrowSize(Transform arrow)
    {
        float natural = MeasureWorldSize(arrow);
        if (natural > 0.00001f) arrow.localScale *= arrowSize / natural;
    }

    private static float MeasureWorldSize(Transform arrow)
    {
        // UI Image: its rect size (canvas units) times the world scale it ends up with.
        Graphic graphic = arrow.GetComponentInChildren<Graphic>(true);
        if (graphic != null)
        {
            RectTransform r = graphic.rectTransform;
            Vector3 s = r.lossyScale;
            return Mathf.Max(r.rect.width * Mathf.Abs(s.x), r.rect.height * Mathf.Abs(s.y));
        }

        // Sprite Renderer: the sprite's size in units times the world scale.
        SpriteRenderer sr = arrow.GetComponentInChildren<SpriteRenderer>(true);
        if (sr != null && sr.sprite != null)
        {
            Vector3 s = sr.transform.lossyScale;
            Vector3 b = sr.sprite.bounds.size;
            return Mathf.Max(b.x * Mathf.Abs(s.x), b.y * Mathf.Abs(s.y));
        }

        return 0f;
    }

    private static void ApplyAlpha(Guide g)
    {
        if (g.group != null) g.group.alpha = g.alpha;

        for (int i = 0; i < g.sprites.Length; i++)
        {
            if (g.sprites[i] == null) continue;
            Color c = g.spriteColors[i];
            c.a *= g.alpha;
            g.sprites[i].color = c;
        }
    }

    // ---- Per-frame update -----------------------------------------------------------

    private void LateUpdate()
    {
        // No camera, or it got switched off? Go looking for the active main one.
        if (cam == null || !cam.isActiveAndEnabled)
        {
            cam = Camera.main;
            if (cam == null)
            {
                if (!warnedNoCamera)
                {
                    warnedNoCamera = true;
                    Debug.LogWarning($"{name}: no active camera found. Assign Cam, or tag your eye camera MainCamera.", this);
                }
                return;
            }
        }

        Transform c = cam.transform;

        // Unscaled time: these arrows are UI, so they must keep working even if the game is
        // paused with Time.timeScale = 0 (with scaled time they'd freeze solid).
        float dt = Time.unscaledDeltaTime;
        // A Follow Speed of 0 means no smoothing (snap to the desired position),
        // not "never move". Negative inspector values are treated the same way.
        float t = followSpeed <= 0f ? 1f : 1f - Mathf.Exp(-followSpeed * dt);

        // Backwards, so we can remove finished guides while looping.
        for (int i = guides.Count - 1; i >= 0; i--)
        {
            Guide g = guides[i];

            // The arrow object was destroyed by something else: forget this guide.
            if (g.arrow == null)
            {
                guides.RemoveAt(i);
                continue;
            }

            // Target got destroyed: retire its arrow.
            if (g.target == null) g.removing = true;

            if (g.removing)
            {
                g.visible = false;
            }
            else
            {
                UpdateGuide(g, c, t);
            }

            float goal = g.visible ? 1f : 0f;
            g.alpha = fadeSpeed <= 0f
                ? goal
                : Mathf.MoveTowards(g.alpha, goal, fadeSpeed * dt);
            ApplyAlpha(g);

            if (g.removing && g.alpha <= 0.001f)
            {
                Destroy(g.arrow.gameObject);
                guides.RemoveAt(i);
            }
        }
    }

    private void UpdateGuide(Guide g, Transform c, float smoothT)
    {
        Vector3 toTarget = g.target.position - c.position;

        // How far is the target from the center of the player's view?
        float angle = Vector3.Angle(c.forward, toTarget);

        bool targetActive = !hideWhenTargetInactive || g.target.gameObject.activeInHierarchy;
        bool wasVisible = g.visible;

        // Two thresholds (hysteresis) so it doesn't flicker on the border.
        if (!targetActive) g.visible = false;
        else if (angle > showAngle) g.visible = true;
        else if (angle < hideAngle) g.visible = false;

        if (debugLogs && wasVisible != g.visible)
        {
            Debug.Log($"{name}: arrow for '{g.target.name}' " +
                      $"{(g.visible ? "SHOWN" : "hidden")} (target is {angle:0} degrees from your view).", g.arrow);
        }

        // Direction to the target in the head's own space, flattened onto the view plane.
        Vector3 local = c.InverseTransformDirection(toTarget);
        Vector2 dir = new Vector2(local.x, local.y);
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.right; // dead ahead/behind: pick "turn right"
        dir.Normalize();

        Vector3 desiredPos = c.position
                           + c.forward * distance
                           + c.right * (dir.x * radiusX)
                           + c.up * (dir.y * radiusY);

        float roll = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + spriteAngleOffset;
        Quaternion desiredRot = c.rotation * Quaternion.Euler(0f, 0f, roll);

        if (g.snap || smoothT >= 0.9999f)
        {
            g.arrow.SetPositionAndRotation(desiredPos, desiredRot);
            g.snap = false;
        }
        else
        {
            // Always move in world space. This is intentionally done every LateUpdate
            // so the arrow follows the latest tracked head pose and target direction.
            g.arrow.SetPositionAndRotation(
                Vector3.Lerp(g.arrow.position, desiredPos, smoothT),
                Quaternion.Slerp(g.arrow.rotation, desiredRot, smoothT));
        }
    }
}