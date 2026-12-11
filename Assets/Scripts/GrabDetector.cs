using System.Collections.Generic;
using Oculus.Interaction;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Listens to an Oculus Interaction "Grabbable" and fires UnityEvents when the object
/// is grabbed and when it is fully released.
///
/// Works with hands AND controllers, since it listens to the Grabbable itself and not
/// to any particular interactor.
///
/// Setup:
/// 1. Put this on the same object as the Grabbable (or assign it in the inspector).
/// 2. Hook up whatever you want in "On Grabbed" and "On Released".
/// </summary>
public class GrabDetector : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Leave empty to search this object, then its parents.")]
    [SerializeField] private Grabbable grabbable;

    [Header("Events")]
    [Tooltip("Fires once when the object goes from not held to held.")]
    public UnityEvent onGrabbed;

    [Tooltip("Fires once when the last grip lets go.")]
    public UnityEvent onReleased;

    /// <summary>True while at least one hand/controller is holding the object.</summary>
    public bool IsGrabbed => grabPoints.Count > 0;

    /// <summary>How many hands/controllers are holding it right now.</summary>
    public int GrabCount => grabPoints.Count;

    // Every grip has its own identifier. Tracking them lets us handle two-handed grabs
    // properly: "grabbed" fires on the first grip, "released" fires when the last one lets go.
    private readonly HashSet<int> grabPoints = new HashSet<int>();

    private void Awake()
    {
        if (grabbable == null) grabbable = GetComponent<Grabbable>();
        if (grabbable == null) grabbable = GetComponentInParent<Grabbable>();

        if (grabbable == null)
            Debug.LogWarning($"{name}: GrabDetector couldn't find a Grabbable.", this);
    }

    private void OnEnable()
    {
        if (grabbable != null)
            grabbable.WhenPointerEventRaised += HandlePointerEvent;
    }

    private void OnDisable()
    {
        if (grabbable != null)
            grabbable.WhenPointerEventRaised -= HandlePointerEvent;

        grabPoints.Clear();
    }

    private void HandlePointerEvent(PointerEvent evt)
    {
        switch (evt.Type)
        {
            case PointerEventType.Select:
                bool wasFree = grabPoints.Count == 0;
                grabPoints.Add(evt.Identifier);
                if (wasFree) onGrabbed?.Invoke();
                break;

            case PointerEventType.Unselect:
            case PointerEventType.Cancel:
                // Remove returns false if we never saw that grip, so we can't fire a stray release.
                if (grabPoints.Remove(evt.Identifier) && grabPoints.Count == 0)
                    onReleased?.Invoke();
                break;
        }
    }
}
