using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Makes an object "glow" with an outline by adding an extra material (using the
/// Custom/OutlineGlow shader) to its renderers, and removing it again when the glow stops.
///
/// Setup:
/// 1. Create a Material that uses the shader "Custom/OutlineGlow".
/// 2. Put this script on the object (or its root, if the model has child meshes).
/// 3. Assign that Material to "Outline Material".
/// 4. Call Glow() / Unglow() / ToggleGlow() from UnityEvents or other scripts.
/// </summary>
public class GlowOutline : MonoBehaviour
{
    [Header("References")]
    [Tooltip("A Material using the Custom/OutlineGlow shader. This object makes its own private copy.")]
    [SerializeField] private Material outlineMaterial;

    [Tooltip("Leave empty to use every MeshRenderer and SkinnedMeshRenderer on this object and its children.")]
    [SerializeField] private Renderer[] targetRenderers;

    [Header("Look")]
    [ColorUsage(true, true)]
    [SerializeField] private Color color = Color.white;

    [Tooltip("Outline thickness in meters (0.005 = 5 mm).")]
    [SerializeField] private float width = 0.005f;

    [Header("Pulse")]
    [SerializeField] private bool pulse = false;
    [SerializeField] private float pulseSpeed = 3f;
    [Tooltip("How much the outline shrinks at the low point of the pulse (0 = none, 1 = disappears).")]
    [Range(0f, 1f)]
    [SerializeField] private float pulseDepth = 0.4f;

    [Header("Start")]
    [SerializeField] private bool glowOnStart = false;

    /// <summary>True while the outline is active.</summary>
    public bool IsGlowing { get; private set; }

    private static readonly int ColorId = Shader.PropertyToID("_OutlineColor");
    private static readonly int WidthId = Shader.PropertyToID("_OutlineWidth");

    private Material instance;

    private void Awake()
    {
        if (outlineMaterial == null)
        {
            Debug.LogError($"{name}: GlowOutline needs an Outline Material.", this);
            enabled = false;
            return;
        }

        instance = new Material(outlineMaterial); // private copy, so each object can differ
        ApplyLook();

        if (targetRenderers == null || targetRenderers.Length == 0)
        {
            var found = new List<Renderer>();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r is MeshRenderer || r is SkinnedMeshRenderer)
                    found.Add(r);
            }
            targetRenderers = found.ToArray();
        }
    }

    private void Start()
    {
        if (glowOnStart) Glow();
    }

    private void Update()
    {
        if (!IsGlowing || !pulse || instance == null) return;

        // Sine wave from 0 to 1, turned into a width multiplier between (1 - depth) and 1.
        float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed);
        instance.SetFloat(WidthId, width * (1f - pulseDepth * wave));
    }

    private void OnDisable()
    {
        SetGlow(false);
    }

    private void OnDestroy()
    {
        if (instance != null) Destroy(instance);
    }

    private void OnValidate()
    {
        // Lets you tweak color and width live in the inspector while playing.
        if (Application.isPlaying && instance != null) ApplyLook();
    }

    // ---- Public API (UnityEvent friendly) -------------------------------------------

    public void Glow() => SetGlow(true);
    public void Unglow() => SetGlow(false);
    public void ToggleGlow() => SetGlow(!IsGlowing);

    public void SetGlow(bool on)
    {
        if (instance == null || on == IsGlowing) return;

        foreach (var r in targetRenderers)
        {
            if (r == null) continue;
            if (on) AddOutline(r);
            else RemoveOutline(r);
        }

        IsGlowing = on;
        if (!on) instance.SetFloat(WidthId, width); // reset after a pulse
    }

    public void SetColor(Color newColor)
    {
        color = newColor;
        if (instance != null) ApplyLook();
    }

    // ---- Internals ------------------------------------------------------------------

    private void ApplyLook()
    {
        instance.SetColor(ColorId, color);
        instance.SetFloat(WidthId, width);
    }

    private void AddOutline(Renderer r)
    {
        Material[] current = r.sharedMaterials;
        foreach (var m in current)
            if (m == instance) return; // already there

        var list = new List<Material>(current) { instance };
        r.sharedMaterials = list.ToArray();
    }

    private void RemoveOutline(Renderer r)
    {
        // Removing by reference (instead of restoring a saved copy of the original array)
        // keeps any material swaps other scripts did in the meantime.
        var list = new List<Material>(r.sharedMaterials);
        if (list.Remove(instance))
            r.sharedMaterials = list.ToArray();
    }
}
