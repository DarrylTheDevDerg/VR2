using UnityEngine;
using UnityEngine.Events;

public class PinchDetector : MonoBehaviour
{
    public enum Side { Left, Right }
    public enum InputMode { Auto, HandsOnly, ControllersOnly }

    [Header("General")]
    [Tooltip("Which hand / controller this detector listens to.")]
    public Side side = Side.Right;

    [Tooltip("Auto: uses the hand when it is tracked, otherwise falls back to the controller.")]
    public InputMode inputMode = InputMode.Auto;

    [Tooltip("Max distance (in meters) between the hand/controller and this object.")]
    public float maxDistance = 0.1f;

    public UnityEvent onPinch;

    [Header("Hand Tracking")]
    public OVRHand hand;

    [Header("Controllers")]
    [Tooltip("Left/Right controller anchor from the OVRCameraRig. Found automatically if empty.")]
    public Transform controllerAnchor;

    [Tooltip("How far the index trigger must be pressed to count as a 'pinch'.")]
    [Range(0f, 1f)] public float triggerThreshold = 0.5f;

    private bool _wasActive;

    private OVRInput.Controller Controller =>
        side == Side.Left ? OVRInput.Controller.LTouch : OVRInput.Controller.RTouch;

    void Start()
    {
        if (!hand) hand = FindFirstObjectByType<OVRHand>();

        if (!controllerAnchor)
        {
            var rig = FindFirstObjectByType<OVRCameraRig>();
            if (rig)
                controllerAnchor = side == Side.Left ? rig.leftControllerAnchor : rig.rightControllerAnchor;
        }
    }

    void Update()
    {
        bool active = false;

        bool useHand = inputMode != InputMode.ControllersOnly && hand && hand.IsTracked;

        if (useHand)
            active = IsHandPinchingNearby();
        else if (inputMode != InputMode.HandsOnly)
            active = IsControllerTriggerNearby();

        if (active && !_wasActive) onPinch.Invoke();

        _wasActive = active;
    }

    private bool IsHandPinchingNearby()
    {
        if (!hand.PointerPose) return false;

        bool pinching = hand.GetFingerIsPinching(OVRHand.HandFinger.Index);
        bool near = Vector3.Distance(hand.PointerPose.position, transform.position) < maxDistance;

        return pinching && near;
    }

    private bool IsControllerTriggerNearby()
    {
        if (!controllerAnchor || !OVRInput.IsControllerConnected(Controller)) return false;

        bool pressing = OVRInput.Get(OVRInput.Axis1D.PrimaryIndexTrigger, Controller) > triggerThreshold;
        bool near = Vector3.Distance(controllerAnchor.position, transform.position) < maxDistance;

        return pressing && near;
    }
}