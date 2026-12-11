using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class WaterContainter : MonoBehaviour
{
    [Header("Water")]
    public float fullCapacity = 100f;
    public float pourAmnt = 5f;          // water moved on every tick
    public float timeNeeded = 0.25f;     // seconds between ticks
    public bool startFull = true;

    [Header("Tilt")]
    [Range(0f, 180f)]
    public float pourAngle = 60f;        // degrees away from upright before the glass starts to pour/splash

    [Header("Tags (both must exist in Tag Manager)")]
    public string pourTargget;           // tag of the thing you pour onto (the one with FoodManager)
    public string rechargeTargget;       // tag of the thing that refills the glass

    [Header("Effects")]
    public ParticleSystem exteffect;     // plays while refilling
    public ParticleSystem ineffect;      // plays while SPLASHING (no target in range)
    public ParticleSystem pourEffect;    // plays while POURING (target in range)

    [Header("UI / Visuals")]
    public Image image;
    public GameObject visualStuff;       // shown while a target or recharge zone is in range
    public SkinnedMeshRenderer liquid;
    public int emptyId = 0;
    public float fillSmoothen;

    private float _cAmt, _cFill, _tick;
    private FoodManager _target;
    private bool _inRecharge;

    void Start()
    {
        _cAmt = startFull ? fullCapacity : 0f;
        RefreshVisual();
        UIManage();
    }

    void Update()
    {
        bool tilted    = Vector3.Angle(transform.up, Vector3.up) > pourAngle;
        bool hasWater  = _cAmt > 0f;

        bool pouring   = tilted && hasWater && _target;   // target in range -> pour
        bool splashing = tilted && hasWater && !_target;   // nobody there   -> splash
        bool refilling = !tilted && _inRecharge && _cAmt < fullCapacity;

        SetEffect(pourEffect, pouring);
        SetEffect(ineffect, splashing);
        SetEffect(exteffect, refilling);

        if (pouring || splashing || refilling)
        {
            _tick += Time.deltaTime;

            if (_tick >= timeNeeded)
            {
                _tick -= timeNeeded;

                if (pouring)
                {
                    _target.ModifyWater(pourAmnt);
                    _cAmt -= pourAmnt;
                }
                else if (splashing)
                {
                    // water is lost to the floor
                    _cAmt = Mathf.Max(0f, _cAmt - pourAmnt);
                }
                else
                {
                    _cAmt = Mathf.Min(fullCapacity, _cAmt + pourAmnt);
                }
            }
        }
        else
        {
            _tick = 0f;
        }

        UIManage();
    }

    void OnTriggerEnter(Collider other)
    {
        if (!string.IsNullOrEmpty(pourTargget) && other.CompareTag(pourTargget))
        {
            _target = other.GetComponentInParent<FoodManager>();
        }
        else if (!string.IsNullOrEmpty(rechargeTargget) && other.CompareTag(rechargeTargget))
        {
            _inRecharge = true;
        }

        RefreshVisual();
    }

    void OnTriggerExit(Collider other)
    {
        if (!string.IsNullOrEmpty(pourTargget) && other.CompareTag(pourTargget))
        {
            if (other.GetComponentInParent<FoodManager>() == _target)
                _target = null;
        }
        else if (!string.IsNullOrEmpty(rechargeTargget) && other.CompareTag(rechargeTargget))
        {
            _inRecharge = false;
        }

        RefreshVisual();
        LiquidVisual();
    }

    void OnDisable()
    {
        SetEffect(pourEffect, false);
        SetEffect(ineffect, false);
        SetEffect(exteffect, false);
    }

    private void RefreshVisual()
    {
        if (visualStuff) visualStuff.SetActive(_target != null || _inRecharge);
    }

    private static void SetEffect(ParticleSystem ps, bool on)
    {
        if (!ps) return;

        if (on && !ps.isPlaying) ps.Play();
        else if (!on && ps.isPlaying) ps.Stop();
    }

    private void UIManage()
    {
        if (image && fullCapacity > 0f)
            image.fillAmount = _cAmt / fullCapacity;
    }

    private void LiquidVisual()
    {
        if (!liquid && _cFill <= 0f) return;
        
        float f = _cAmt / fullCapacity;
        
        _cFill = _cFill < 0f ? f : Mathf.MoveTowards(_cFill, f, fillSmoothen * Time.deltaTime);
        liquid.SetBlendShapeWeight(emptyId, (1f - f) * 100f);
        liquid.enabled = f > 0.001f;
    }
}