using UnityEngine;

public class SpicingFood : MonoBehaviour
{
    public enum WhatAreYouAddingDude {Oil, Spices};
    
    public string tagTarget;
    public WhatAreYouAddingDude type;
    public float pourAmnt, timeThreshold;

    private float _cTime;
    private int _contacts;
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
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(tagTarget)) return;

        _contacts++;
        if (_contacts > 1) return;
        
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
        }

        RefreshUI();
    }

    private bool IsFinished() => _m.GiveTheOil() >= _m.oilNeeded && _m.GiveTheSpice() >= _m.spicesNeeded;

    private void RefreshUI()
    {
        if (_g && _m) _g.gameObject.SetActive(!IsFinished());
    }

    private void SetUI(bool v)
    {
        if (_g) _g.gameObject.SetActive(v);
    }
}
