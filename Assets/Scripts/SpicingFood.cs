using UnityEngine;

public class SpicingFood : MonoBehaviour
{
    public enum WhatAreYouAddingDude {Oil, Spices, Water};

    public string tagTarget;
    public string? sound;
    public WhatAreYouAddingDude type;
    public float pourAmnt, timeThreshold;
    public ParticleSystem particles;

    private float _cTime;
    private int _contacts;
    private bool _pfinish;
    private FoodManager _m;
    private CanvasGroup _g;

    [Range(0f, 1f)]
    private float _a;

    // Update is called once per frame
    void Update()
    {
        if (_contacts < 0 || !_m)
        {
            _cTime = 0;
            return;
        }

        _cTime += Time.deltaTime;
        
        if (_cTime > timeThreshold)
        {
            if (_m) ApplyModification(type);
            _cTime = 0;
        }

        if (_contacts > 1 && type == WhatAreYouAddingDude.Spices && !string.IsNullOrEmpty(sound)) PlaySound();
        
        if (IsFinished())
        {
            if (transform.GetComponent<SpoonMgmt>() && !transform.GetComponent<SpoonMgmt>().enabled) transform.GetComponent<SpoonMgmt>().enabled = true;
            IsFinishedForReal();
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(tagTarget)) return;

        _contacts++;
        if (_contacts > 1) return;
        
        particles.Play();
        
        _m = other.GetComponentInParent<FoodManager>();
        _g = _m ? _m.GetComponentInChildren<CanvasGroup>(true): null;

        RefreshUI();
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag(tagTarget)) return;
        
        _contacts = Mathf.Max(0, _contacts - 1);
        if (_contacts > 0) return;

        SetUI(false);
        _m = null;
        _g = null;
        
        particles.Stop();
    }

    void OnDisable()
    {
        SetUI(false);
        _contacts = 0;
        _cTime = 0;
        _m = null;
        _g = null;
    }

    private void ApplyModification(WhatAreYouAddingDude what)
    {
        switch (what)
        {
            case WhatAreYouAddingDude.Oil:
                _m.ModifyOil(pourAmnt);
                break;
            
            case WhatAreYouAddingDude.Spices:
                _m.ModifySpice(pourAmnt);
                break;
            
            case WhatAreYouAddingDude.Water:
                _m.ModifyWater(pourAmnt);
                break;
        }

        RefreshUI();
    }

    private bool IsFinished() => _m.GiveTheOil() >= _m.oilNeeded && _m.GiveTheSpice() >= _m.spicesNeeded && _m.GiveTheWater() >= _m.waterNeeded;

    private void IsFinishedForReal()
    {
        if (!_pfinish && IsFinished())
        {
            _pfinish = true;
        }
    }

    private void RefreshUI()
    {
        if (_g && _m) _g.gameObject.SetActive(!_pfinish);
    }

    public void SetUI(bool v)
    {
        if (_g) _g.gameObject.SetActive(v);
    }

    private void PlaySound()
    {
        float r = Random.Range(0f, 1f);

        if (r > 0.75f)
        {
            FindFirstObjectByType<AudioManip>().PlaySound(sound);
        }
    }
}
