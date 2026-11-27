using System;
using System.Collections.Generic;
using Oculus.Interaction;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class CookingSimulator : MonoBehaviour
{
    // One cooking spot in the oven: holds one dish and keeps that dish's own timer.
    private class CookSlot
    {
        public GameObject food;
        public Collider zone; // the trigger zone this dish was snapped into
        public readonly HashSet<Collider> contacts = new HashSet<Collider>();
        public float time;
        public float required;

        // Everything we switched off to keep the dish from being grabbed
        private readonly List<Behaviour> _locked = new List<Behaviour>();
        private Rigidbody _body;
        private bool _bodyWasKinematic;

        public bool IsFree => !food;

        public void Begin(GameObject obj, Collider first, float requiredTime)
        {
            food = obj;
            contacts.Clear();
            contacts.Add(first);
            time = 0f;
            required = requiredTime;
        }

        // Disables grabbing (forcing any hand to let go) and freezes the physics body.
        public void LockInPlace()
        {
            if (!food) return;

            foreach (Grabbable g in food.GetComponentsInChildren<Grabbable>())
                DisableBehaviour(g);

            // Disabling the interactables is what makes a hand drop the object.
            foreach (IInteractableView view in food.GetComponentsInChildren<IInteractableView>())
                if (view is Behaviour b) DisableBehaviour(b);

            _body = food.GetComponent<Rigidbody>();
            if (_body)
            {
                _bodyWasKinematic = _body.isKinematic;
                _body.isKinematic = true;
            }
        }

        private void DisableBehaviour(Behaviour b)
        {
            if (!b || !b.enabled) return;

            b.enabled = false;
            _locked.Add(b);
        }

        // Puts back exactly what LockInPlace took away.
        private void Unlock()
        {
            foreach (Behaviour b in _locked)
                if (b) b.enabled = true; // null-check: the dish may have been destroyed

            _locked.Clear();

            if (_body) _body.isKinematic = _bodyWasKinematic;
            _body = null;
        }

        public void Clear()
        {
            Unlock();
            food = null;
            zone = null;
            contacts.Clear();
            time = 0f;
        }
    }

    [Serializable]
    public class Progression
    {
        public string objName;
        public string missionName;
    }

    [Min(0f), Tooltip("Default cook time. Used when the food has no Cookable (or its cook time is 0).")]
    public float timeNeeded;
    [Min(1f), Header("Time multiplier"), Tooltip("Checks how fast 'time' goes in the game. 1 is IRL time (absolutely not recommended, btw), 10+ is recommended.")]
    public float timeMultiplier = 10f;

    [Header("Visual indicators if UI exists for them. One per cooking slot, in order.")]
    [Tooltip("Indicator for the first dish.")]
    public Image uiIndicator;
    [Tooltip("Indicators for the second dish, the third, and so on.")]
    public Image[] extraIndicators;

    [Range(0f, 1f)]
    public float minCookPower;

    public bool speedScalesWithPower;
    public bool showTimeRemaining;

    [Header("Trigger zones: food is detected by any of these")]
    [Tooltip("Put as many trigger colliders here as you like (two, for example). If empty, the collider on this GameObject is used, like before.")]
    public Collider[] triggerZones;

    [Header("How many dishes can cook at the same time")]
    [Min(1)] public int maxFoods = 2;

    [Header("Cooked result")]
    [FormerlySerializedAs("cookedFood")]
    [Tooltip("Default result. A Cookable on the food overrides it. Empty = the food itself counts as cooked.")]
    public GameObject cookedFoodPrefab;
    [Tooltip("When a result prefab is spawned, remove the raw food from the scene.")]
    public bool destroyRawFood;

    [Tooltip("Invoked once for each dish that finishes cooking.")]
    public UnityEvent<GameObject> uponFinishCooking;
    public OvenKnob knob;

    public List<Progression> youllNeedThese;
    public string missionName;
    
    private ProgressionControl _p;
    
    [Range(0, 1)]
    private int _dex;
    
    private bool _d;

    // The last thing that came out of the oven
    public GameObject lastCooked { get; private set; }

    // Every dish that's cooking (or waiting for the heat) right now
    public IEnumerable<GameObject> Foods
    {
        get
        {
            foreach (CookSlot slot in _slots)
                if (!slot.IsFree) yield return slot.food;
        }
    }

    private readonly List<CookSlot> _slots = new List<CookSlot>();
    private float _power;

    void Awake()
    {
        int count = Mathf.Max(1, maxFoods);
        for (int i = 0; i < count; i++) _slots.Add(new CookSlot());
    }

    void OnEnable()
    {
        Debug.Log($"[Oven] OnEnable | knob = {(knob ? knob.name : "NULL")}", this);
        if (knob) knob.onValueChange.AddListener(SetOvenPower);
    }

    void OnDisable()
    {
        if (knob) knob.onValueChange.RemoveListener(SetOvenPower);
    }

    void Start()
    {
        if (!knob)
            Debug.LogWarning($"[Oven] No knob assigned on '{name}'. Power will stay at 0.", this);

        _p = FindFirstObjectByType<ProgressionControl>();

        for (int i = 0; i < _slots.Count; i++)
            ConfigureIndicator(IndicatorFor(i));

        SetupZones();
    }

    void Update()
    {
        // at the top of Update()
        if (Time.frameCount % 60 == 0) Debug.Log($"[Oven] power={_power} min={minCookPower}");
        
        if (knob) SetOvenPower(knob.Value);   // read the knob directly, no events needed
        
        float spd = timeMultiplier * (speedScalesWithPower ? _power : 1f);

        for (int i = 0; i < _slots.Count; i++)
        {
            CookSlot slot = _slots[i];
            bool hasFood = !slot.IsFree;

            if (hasFood && _power > minCookPower)
            {
                slot.time += Time.deltaTime * spd;

                if (slot.time >= slot.required) FinishCooking(slot);
            }
            else if (!hasFood) slot.Clear();

            UpdateUI(i, slot);
        }
    }

    // ---- Public setters: call these from code or from a UnityEvent ----

    public void SetOvenPower(float value)
    {
        Debug.Log($"[Oven] SetOvenPower received: {value}");
        _power = Mathf.Clamp01(value);
        
        if (_power > minCookPower) HeatUp(missionName);
    }

    // Sets the default cooked result. Pass null so the food itself counts as cooked.
    public void SetCookedFood(GameObject prefab)
    {
        cookedFoodPrefab = prefab;
    }

    // ---- Trigger handling ----

    // A trigger collider on a child object can't tell us about its events on its own,
    // so each zone gets a small relay that forwards them here.
    private void SetupZones()
    {
        if (triggerZones == null) return;

        foreach (Collider zone in triggerZones)
        {
            if (!zone) continue;

            zone.isTrigger = true;

            // A collider on this very GameObject reaches OnTriggerEnter/Exit below by itself
            if (zone.gameObject == gameObject) continue;

            CookingTriggerRelay relay = zone.GetComponent<CookingTriggerRelay>();
            if (!relay) relay = zone.gameObject.AddComponent<CookingTriggerRelay>();
            relay.target = this;
        }
    }

    void OnTriggerEnter(Collider other) => HandleEnter(other);
    void OnTriggerExit(Collider other) => HandleExit(other);

    public void HandleEnter(Collider other)
    {
        if (!other.name.Contains(youllNeedThese[_dex].objName) && _dex < youllNeedThese.Count || other.name.Contains("(Cooked)")) return;
        
        GameObject root = GetRoot(other);
        Debug.Log($"[Oven] Enter: {other.name} | root: {root.name} | tags: {other.tag}/{root.tag}", other);

        CookSlot slot = FindSlot(root);
        if (slot != null) { slot.contacts.Add(other); return; }

        if (!other.CompareTag("Food+Pan") && !root.CompareTag("Food+Pan"))
        { Debug.Log("[Oven] Rejected: wrong tag"); return; }

        Cookable cookable = root.GetComponentInChildren<Cookable>();
        if (cookable && cookable.isCooked)
        { Debug.Log("[Oven] Rejected: already cooked"); return; }

        slot = FindFreeSlot();
        if (slot == null)
        { Debug.Log("[Oven] Rejected: oven full"); return; }

        slot.Begin(root, other, ResolveTime(root, cookable));
        Debug.Log($"[Oven] Cooking {root.name}, needs {slot.required}s");

        slot.zone = PickZone(root.transform.position);
        SnapToZone(root, slot.zone);
        slot.LockInPlace();
    }

    public void HandleExit(Collider other)
    {
        CookSlot slot = FindSlot(GetRoot(other));
        if (slot == null) return;

        slot.contacts.Remove(other);
        Debug.Log($"[Oven] Exit: {other.name}, contacts left: {slot.contacts.Count}");
        if (slot.contacts.Count == 0) slot.Clear();
    }

    private CookSlot FindSlot(GameObject root)
    {
        foreach (CookSlot slot in _slots)
            if (!slot.IsFree && slot.food == root) return slot;

        return null;
    }

    private CookSlot FindFreeSlot()
    {
        foreach (CookSlot slot in _slots)
            if (slot.IsFree) return slot;

        return null;
    }

    static GameObject GetRoot(Collider col)
    {
        return col.attachedRigidbody != null ? col.attachedRigidbody.gameObject : col.gameObject;
    }

    // ---- Cooking ----

    private float ResolveTime(GameObject obj, Cookable cookable)
    {
        if (cookable && cookable.cookTime > 0f) return cookable.cookTime;

        // Old name-based times. Drop these once your prefabs carry a Cookable.
        if (obj.name.Contains("CRice")) return 15f;
        if (obj.name.Contains("CSteak")) return 30f;

        return timeNeeded;
    }

    void FinishCooking(CookSlot slot)
    {
        GameObject raw = slot.food;
        Cookable rawCookable = raw.GetComponentInChildren<Cookable>();
        GameObject prefab = rawCookable && rawCookable.cookedVersion ? rawCookable.cookedVersion : cookedFoodPrefab;

        GameObject result = raw;
        if (prefab)
        {
            result = Instantiate(prefab, raw.transform.position, raw.transform.rotation);
            if (destroyRawFood) Destroy(raw);
        }

        // Mark it so it can't be cooked a second time if it goes back in
        Cookable resultCookable = result.GetComponentInChildren<Cookable>();
        if (!resultCookable) resultCookable = result.AddComponent<Cookable>();
        resultCookable.isCooked = true;

        lastCooked = result;
        slot.Clear();

        uponFinishCooking?.Invoke(result);
        if (_dex < youllNeedThese.Count) _dex++;
        
        foreach (Progression p in youllNeedThese)
        {
            if (result.name.Contains(p.objName))
            {
                _p.IncreaseTaskCompletion(p.missionName);
                break;
            }
        }
    }

    // ---- UI ----

    private Image IndicatorFor(int slotIndex)
    {
        if (slotIndex == 0) return uiIndicator;

        int extra = slotIndex - 1;
        if (extraIndicators != null && extra < extraIndicators.Length) return extraIndicators[extra];

        return null;
    }

    private static void ConfigureIndicator(Image img)
    {
        // Because I don't trust my co-workers or my own faulty memory.
        if (!img || img.type == Image.Type.Filled) return;

        img.type = Image.Type.Filled;
        img.fillMethod = Image.FillMethod.Radial360;
        img.fillClockwise = true;
    }

    void UpdateUI(int slotIndex, CookSlot slot)
    {
        Image img = IndicatorFor(slotIndex);
        if (!img) return;

        if (slot.IsFree) { img.fillAmount = 0f; return; }

        float prog = slot.required > 0f ? Mathf.Clamp01(slot.time / slot.required) : 0f;
        img.fillAmount = showTimeRemaining ? 1f - prog : prog;
    }

    // True while at least one dish is actually cooking
    public bool Inquiry()
    {
        if (_power <= minCookPower) return false;

        foreach (CookSlot slot in _slots)
            if (!slot.IsFree) return true;

        return false;
    }

    // ---- Snapping ----

    // Picks the zone closest to the dish, preferring zones no other dish is sitting in.
    private Collider PickZone(Vector3 from)
    {
        Collider best = null;
        float bestScore = float.MaxValue;

        if (triggerZones != null)
        {
            foreach (Collider zone in triggerZones)
            {
                if (!zone) continue;

                // A taken zone only wins if every zone is taken
                float score = (zone.bounds.center - from).sqrMagnitude + (IsZoneTaken(zone) ? 1000000f : 0f);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = zone;
                }
            }
        }

        // No zones listed: fall back to the collider on this GameObject, like the rest of the script
        return best ? best : GetComponent<Collider>();
    }

    private bool IsZoneTaken(Collider zone)
    {
        foreach (CookSlot slot in _slots)
            if (!slot.IsFree && slot.zone == zone) return true;

        return false;
    }

    // Moves the whole dish so the middle of its base sits on the middle of the zone's floor.
    // Uses the visible bounds, so it works no matter where the prefab's pivot is.
    private static void SnapToZone(GameObject food, Collider zone)
    {
        if (!food || !zone) return;

        Bounds zoneBounds = zone.bounds;
        // Want the true center height instead? Swap zoneBounds.min.y for zoneBounds.center.y
        // (and use b.center.y below).
        Vector3 target = new Vector3(zoneBounds.center.x, zoneBounds.min.y, zoneBounds.center.z);

        Vector3 current = food.transform.position;
        if (TryGetBounds(food, out Bounds b))
            current = new Vector3(b.center.x, b.min.y, b.center.z);

        // Move the root (the thing the Rigidbody lives on), not some child
        food.transform.position += target - current;
    }

    private static bool TryGetBounds(GameObject obj, out Bounds bounds)
    {
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
        bounds = default;
        if (renderers.Length == 0) return false;

        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        return true;
    }

    private void HeatUp(string m)
    {
        if (_d) return;
        _d = true;
        
        int i = _p.RelayCurrentStep();
        bool yes = false;
        
        foreach (ProgressionControl.Task n in _p.steps[i].groceryList)
        {
            if (n.name.Contains(m) || n.name.Equals(m)) yes = true;
        }
        
        if (yes) _p.IncreaseTaskCompletion(m);
    }
}