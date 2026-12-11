using System;
using System.Collections.Generic;
using Oculus.Interaction;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using UnityEngine.UI;

// Put this on the oven, next to ONE BoxCollider. The script makes that collider a trigger by itself.
[RequireComponent(typeof(BoxCollider))]
public class CookingSimulator : MonoBehaviour
{
    // One cooking spot in the oven: holds one dish and keeps that dish's own timer.
    private class CookSlot
    {
        public GameObject root; // what physically sits in the oven (the pan / dish that owns the Rigidbody)
        public GameObject food; // what actually cooks (the Cookable, found among the root's children)
        public readonly HashSet<Collider> contacts = new HashSet<Collider>();
        public float time;
        public float required;

        // Everything we switched off to keep the dish from being grabbed
        private readonly List<Behaviour> _locked = new List<Behaviour>();
        private Rigidbody _body;
        private bool _bodyWasKinematic;

        public bool IsFree => !root;

        public void Begin(GameObject dish, GameObject cookingFood, Collider first, float requiredTime)
        {
            root = dish;
            food = cookingFood;
            contacts.Clear();
            contacts.Add(first);
            time = 0f;
            required = requiredTime;
        }

        // Disables grabbing (forcing any hand to let go) and freezes the physics body.
        public void LockInPlace()
        {
            if (!root) return;

            foreach (Grabbable g in root.GetComponentsInChildren<Grabbable>())
                DisableBehaviour(g);

            // Disabling the interactables is what makes a hand drop the object.
            foreach (IInteractableView view in root.GetComponentsInChildren<IInteractableView>())
                if (view is Behaviour b) DisableBehaviour(b);

            _body = root.GetComponent<Rigidbody>();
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
            root = null;
            food = null;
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

    [Header("How many dishes can cook at the same time")]
    [Tooltip("With a single trigger box, extra dishes line up along its longest side. Keep this at 1 unless the box is big enough.")]
    [Min(1)] public int maxFoods = 1;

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
    public string missionName, sound, soundPlace;

    public ParticleSystem fire;

    private ProgressionControl _p;
    private FoodManager _f;

    [Range(0, 1)]
    private int _dex;

    private bool _d, _s;

    // The last thing that came out of the oven
    public GameObject lastCooked { get; private set; }

    // Every food that's cooking (or waiting for the heat) right now
    public IEnumerable<GameObject> Foods
    {
        get
        {
            foreach (CookSlot slot in _slots)
                if (!slot.IsFree) yield return slot.food;
        }
    }

    private readonly List<CookSlot> _slots = new List<CookSlot>();
    private BoxCollider _zone;
    private float _power;

    void Awake()
    {
        _zone = GetComponent<BoxCollider>();
        _zone.isTrigger = true;

        int count = Mathf.Max(1, maxFoods);
        for (int i = 0; i < count; i++) _slots.Add(new CookSlot());
    }

    void OnEnable()
    {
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
    }

    void Update()
    {
        if (knob) SetOvenPower(knob.Value);   // read the knob directly, no events needed

        float spd = timeMultiplier * (speedScalesWithPower ? _power : 1f);

        if (_power > minCookPower)
        {
            if (!fire.isPlaying) fire.Play();
            
            if (!_s)
            {
                _s = true;
                AudioManager.instance.GetComponent<AudioPool>().GetAudioClip(sound);
            }
        }
        else
        {
            if (_s) _s = false;
            
            if (fire.isPlaying) fire.Stop();
        }

        for (int i = 0; i < _slots.Count; i++)
        {
            CookSlot slot = _slots[i];
            bool hasFood = !slot.IsFree;

            if (hasFood && _power > minCookPower)
            {
                float t = Time.deltaTime * spd;
                
                slot.time += Time.deltaTime * spd;
                if (_f) _f.ModifyWater(-t);
                
                if (slot.time >= slot.required) FinishCooking(slot);
            }
            else if (!hasFood) slot.Clear();

            UpdateUI(i, slot);
        }
    }

    // ---- Public setters: call these from code or from a UnityEvent ----

    public void SetOvenPower(float value)
    {
        _power = Mathf.Clamp01(value);

        if (_power > minCookPower) HeatUp(missionName);
    }

    // Sets the default cooked result. Pass null so the food itself counts as cooked.
    public void SetCookedFood(GameObject prefab)
    {
        cookedFoodPrefab = prefab;
    }

    // ---- Trigger handling (the one BoxCollider on this GameObject) ----

    void OnTriggerEnter(Collider other)
    {
        GameObject root = GetRoot(other);

        // Already cooking? This is just one more of its colliders touching the box.
        CookSlot slot = FindSlot(root);
        if (slot != null) { slot.contacts.Add(other); return; }

        // The food lives among the children of whatever walked in. The root itself counts too,
        // so a loose piece of food with its own Cookable still works.
        Cookable cookable = root.GetComponentInChildren<Cookable>();
        GameObject food = cookable ? cookable.gameObject : root;

        if (food.name.Contains("(Cooked)")) return;

        if (_dex < youllNeedThese.Count && !food.name.Contains(youllNeedThese[_dex].objName)) return;

        if (!other.CompareTag("Ingredient") && !root.CompareTag("FryingPan"))
        { Debug.Log("[Oven] Rejected: wrong tag"); return; }

        if (cookable && cookable.isCooked)
        { Debug.Log("[Oven] Rejected: already cooked"); return; }

        int index = FindFreeSlotIndex();
        if (index < 0)
        { Debug.Log("[Oven] Rejected: oven full"); return; }

        slot = _slots[index];
        slot.Begin(root, food, other, ResolveTime(food, cookable));
        Debug.Log($"[Oven] Cooking {food.name} (in {root.name}), needs {slot.required}s");

        SnapToSlot(root, index);
        slot.LockInPlace();
        AudioManager.instance.GetComponent<AudioPool>().GetAudioClip(soundPlace);
    }

    void OnTriggerExit(Collider other)
    {
        CookSlot slot = FindSlot(GetRoot(other));
        if (slot == null) return;

        slot.contacts.Remove(other);
        if (slot.contacts.Count == 0) slot.Clear();
    }

    private CookSlot FindSlot(GameObject root)
    {
        foreach (CookSlot slot in _slots)
            if (!slot.IsFree && slot.root == root) return slot;

        return null;
    }

    private int FindFreeSlotIndex()
    {
        for (int i = 0; i < _slots.Count; i++)
            if (_slots[i].IsFree) return i;

        return -1;
    }

    // The root is the OUTERMOST object that owns a Rigidbody or a Grabbable (the pan, not the food
    // sitting inside it). Walking all the way up means a food that kept its own Rigidbody can't pass
    // itself off as the root, and every collider under the pan maps to the same root.
    static GameObject GetRoot(Collider col)
    {
        Transform top = col.transform;

        for (Transform t = col.transform; t != null; t = t.parent)
        {
            if (t.GetComponent<Rigidbody>() || t.GetComponent<Grabbable>())
                top = t;
        }

        return top.gameObject;
    }

    // ---- Cooking ----

    private float ResolveTime(GameObject food, Cookable cookable)
    {
        if (cookable && cookable.cookTime > 0f) return cookable.cookTime;

        // Old name-based times. Drop these once your prefabs carry a Cookable.
        if (food.name.Contains("CRice")) return 15f;
        if (food.name.Contains("CSteak")) return 30f;

        return timeNeeded;
    }

    void FinishCooking(CookSlot slot)
    {
        if (fire.isPlaying) fire.Stop();
        
        GameObject raw = slot.food;
        Cookable rawCookable = raw.GetComponentInChildren<Cookable>();
        GameObject prefab = rawCookable && rawCookable.cookedVersion ? rawCookable.cookedVersion : cookedFoodPrefab;

        GameObject result = raw;
        if (prefab)
        {
            // Spawned under the same parent, so a cooked steak stays in its pan
            result = Instantiate(prefab, raw.transform.position, raw.transform.rotation, raw.transform.parent);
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

    // Moves the whole dish so the middle of its base sits on the floor of the box.
    // One slot = dead center. More slots = evenly spaced along the box's longest side.
    // Uses the visible bounds, so it works no matter where the prefab's pivot is.
    private void SnapToSlot(GameObject dish, int slotIndex)
    {
        Bounds zb = _zone.bounds;
        float t = (slotIndex + 0.5f) / _slots.Count;
        bool alongX = zb.size.x >= zb.size.z;

        // Want the true center height instead? Swap zb.min.y for zb.center.y
        // (and use b.center.y below).
        Vector3 target = new Vector3(
            alongX ? Mathf.Lerp(zb.min.x, zb.max.x, t) : zb.center.x,
            zb.min.y,
            alongX ? zb.center.z : Mathf.Lerp(zb.min.z, zb.max.z, t));

        Vector3 current = dish.transform.position;
        if (TryGetBounds(dish, out Bounds b))
            current = new Vector3(b.center.x, b.min.y, b.center.z);

        // Move the root (the pan), never the Cookable inside it. The food rides along as a child.
        dish.transform.position += target - current;
        dish.transform.rotation = Quaternion.identity;
        
        if (dish.GetComponentInParent<SnapInteractor>()) dish.GetComponentInParent<SnapInteractor>().enabled = false;
        _f = dish.GetComponent<FoodManager>();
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