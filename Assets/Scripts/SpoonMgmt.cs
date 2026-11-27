using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class SpoonMgmt : MonoBehaviour
{
    public Transform tip, bowlCenter;
    public Collider mixZone;

    public int mixesNeeded;
    public float minRadius, minSpeed;
    public bool shouldResetIfAbandoned;

    // (only use this one if you wish to have a lerp thingy or smthn) public UnityEvent<float> whileMixing;
    public UnityEvent uponFinish;

    [Header("Auto-detection: what counts as a spoon touching this bowl")]
    [Tooltip("Tag that marks a spoon. Put it on the spoon's collider object or on the object holding its Rigidbody.")]
    public string detect;
    [Tooltip("Name of the child Transform on the spoon that is its tip. If none is found, the Transform of the collider that touched the bowl is used.")]
    public string tipName = "Tip";
    [Tooltip("Name of a child of THIS bowl that marks the stirring center. Empty or not found = the mix zone's Transform.")]
    public string centerName;

    public string missionName;

    private float _totalAngle, _lastAngle;
    private bool _hasLastAngle, _completed;

    // Every collider of the spoon that is inside the zone right now
    private readonly HashSet<Collider> _contacts = new HashSet<Collider>();

    public float Progress => Mathf.Clamp01(_totalAngle / Mathf.Max(1, mixesNeeded) * 360f);
    public bool HasCompleted => _completed;

    private ProgressionControl _p;

    void Awake()
    {
        // The bowl never changes, so its center is worked out once, not on every contact
        if (!bowlCenter)
        {
            Transform center = string.IsNullOrEmpty(centerName) ? null : transform.Find(centerName);
            bowlCenter = center ? center : (mixZone ? mixZone.transform : transform);
        }

        if (mixZone && !mixZone.isTrigger)
            Debug.LogWarning("SpoonMgmt: mixZone should be a trigger collider, or the spoon will never be detected.", this);
        
        _p = FindFirstObjectByType<ProgressionControl>();
    }

    // Update is called once per frame
    void Update()
    {
        if (_completed) return;

        // No spoon in the bowl, nothing to measure
        if (!tip)
        {
            _hasLastAngle = false;
            return;
        }

        bool inside = mixZone.ClosestPoint(tip.position) == tip.position;

        if (!inside)
        {
            _hasLastAngle = false;
            if (shouldResetIfAbandoned) return;
            return;
        }

        Vector3 offset = tip.position - bowlCenter.position;
        offset.y = 0;

        if (offset.magnitude < minRadius)
        {
            _hasLastAngle = false;
            return;
        }

        float ang = Mathf.Atan2(offset.z, offset.x) * Mathf.Rad2Deg;

        if (_hasLastAngle)
        {
            float d = Mathf.DeltaAngle(_lastAngle, ang);
            float spd = Mathf.Abs(d) / Time.deltaTime;

            if (spd > minSpeed)
            {
                _totalAngle += Mathf.Abs(d);

                if (_totalAngle >= mixesNeeded * 360f)
                {
                    _completed = true;
                    //uponFinish?.Invoke();
                    _p.IncreaseTaskCompletion(missionName);
                    if (!GetComponent<Cookable>().enabled) GetComponent<Cookable>().enabled = true;
                }
            }
        }

        _lastAngle = ang;
        _hasLastAngle = true;
    }

    // ---- Tip detection ----

    private void OnTriggerEnter(Collider other)
    {
        if (!IsSpoon(other)) return;

        _contacts.RemoveWhere(c => !c); // forget colliders that were destroyed while inside
        _contacts.Add(other);

        // Any part of the spoon can touch first (the handle, say), so we don't care which one it was:
        // the tip is a point on the spoon, found by name.
        if (!tip) tip = ResolveTip(other);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!_contacts.Remove(other)) return;

        _contacts.RemoveWhere(c => !c);

        // The spoon only counts as gone once every one of its colliders is out
        if (_contacts.Count > 0) return;

        tip = null;
        _hasLastAngle = false;

        if (shouldResetIfAbandoned && !_completed) Reset();
    }

    private bool IsSpoon(Collider col)
    {
        if (string.IsNullOrEmpty(detect) || col == mixZone) return false;

        // The tag might sit on the collider's own object or on the Rigidbody object above it
        if (col.CompareTag(detect)) return true;

        return col.attachedRigidbody && col.attachedRigidbody.CompareTag(detect);
    }

    private Transform ResolveTip(Collider touched)
    {
        Transform root = touched.attachedRigidbody ? touched.attachedRigidbody.transform : touched.transform;

        if (!string.IsNullOrEmpty(tipName))
        {
            // Transform.Find only looks at direct children, so search the whole spoon
            foreach (Transform t in root.GetComponentsInChildren<Transform>())
                if (t.name == tipName) return t;
        }

        return touched.transform;
    }

    public void Reset()
    {
        _completed = false;
        _totalAngle = 0;
        _hasLastAngle = false;
    }
}