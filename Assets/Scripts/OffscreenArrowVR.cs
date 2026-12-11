using UnityEngine;

/// <summary>
/// VR guide arrow. When the target is outside the player's field of view, a single arrow
/// fades in a short distance in front of the eyes, sitting on an oval ring and pointing
/// toward the target. When the player looks close enough to the target, it fades out.
///
/// Setup:
/// 1. Create a Canvas set to "World Space" (scale ~0.001) with a UI Image arrow inside it
///    (sprite pointing UP). The arrow's Rect size of ~100x100 ends up about 10 cm wide.
/// 2. Put THIS script on any other object (e.g. an empty "GuideArrowManager").
/// 3. Assign Target, Arrow (the Image's transform) and Cam (the center eye camera).
///    If Cam is empty it uses Camera.main (the CenterEyeAnchor in OVRCameraRig is tagged MainCamera).
/// </summary>
public class OffscreenArrowVR : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform target;
    [SerializeField] private Transform arrow;
    [SerializeField] private Camera cam;

    [Header("Placement (meters, relative to the eyes)")]
    [Tooltip("How far in front of the eyes the arrow floats.")]
    [SerializeField] private float distance = 1.2f;
    [Tooltip("Half-width of the oval the arrow travels on.")]
    [SerializeField] private float radiusX = 0.45f;
    [Tooltip("Half-height of the oval the arrow travels on.")]
    [SerializeField] private float radiusY = 0.25f;

    [Header("Visibility (degrees away from where you're looking)")]
    [Tooltip("Arrow appears when the target is further than this from your view direction.")]
    [SerializeField] private float showAngle = 40f;
    [Tooltip("Arrow disappears when the target is closer than this. Keep it lower than Show Angle.")]
    [SerializeField] private float hideAngle = 25f;
    [SerializeField] private float fadeSpeed = 6f;

    [Header("Smoothing")]
    [Tooltip("Higher = snappier. Lower = softer, lazier follow (easier on the stomach).")]
    [SerializeField] private float followSpeed = 12f;
    [Tooltip("-90 = sprite points UP, 0 = sprite points RIGHT.")]
    [SerializeField] private float spriteAngleOffset = -90f;

    private CanvasGroup group;
    private bool visible;

    private void Awake()
    {
        if (cam == null) cam = Camera.main;

        if (arrow != null)
        {
            group = arrow.GetComponent<CanvasGroup>();
            if (group == null) group = arrow.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false; // never steal clicks/pokes from the real UI
        }
    }

    /// <summary>Change what the arrow points at (call from other scripts / UnityEvents).</summary>
    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

    private void LateUpdate()
    {
        if (!cam || !arrow || !group) return;

        if (!target)
        {
            visible = false;
            Fade();
            return;
        }

        Transform c = cam.transform;
        Vector3 toTarget = target.position - c.position;

        // How far is the target from the center of the player's view?
        float angle = Vector3.Angle(c.forward, toTarget);

        // Two thresholds (hysteresis) so it doesn't flicker on the border.
        if (angle > showAngle) visible = true;
        else if (angle < hideAngle) visible = false;

        // Direction to the target in the head's own space, flattened onto the view plane.
        Vector3 local = c.InverseTransformDirection(toTarget);
        Vector2 dir = new Vector2(local.x, local.y);
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.right; // dead ahead/behind: pick "turn right"
        dir.Normalize();

        // Spot on the oval, in front of the eyes.
        Vector3 desiredPos = c.position
                           + c.forward * distance
                           + c.right * (dir.x * radiusX)
                           + c.up * (dir.y * radiusY);

        // Face the player, then roll around the view axis so the arrow points along dir.
        float roll = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + spriteAngleOffset;
        Quaternion desiredRot = c.rotation * Quaternion.Euler(0f, 0f, roll);

        // Frame-rate independent smoothing.
        float t = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);
        arrow.SetPositionAndRotation(
            Vector3.Lerp(arrow.position, desiredPos, t),
            Quaternion.Slerp(arrow.rotation, desiredRot, t));

        Fade();
    }

    private void Fade()
    {
        float goal = visible ? 1f : 0f;
        group.alpha = Mathf.MoveTowards(group.alpha, goal, fadeSpeed * Time.deltaTime);
    }
}
