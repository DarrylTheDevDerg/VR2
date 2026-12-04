using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

public class FoodManager : MonoBehaviour
{
    public float oilNeeded, spicesNeeded, waterNeeded;
    public Image uiOil, uiSpice, uiWater, finish;
    public UnityEvent onceFinish;
    public string missionName;
    
    private float _cOil, _cSpice, _cWater;
    private bool _full, _d;
    private ProgressionControl _p;

    void Start()
    {
        if (uiOil.type != Image.Type.Filled) uiOil.type = Image.Type.Filled;
        if (uiSpice.type != Image.Type.Filled) uiSpice.type = Image.Type.Filled;
        if (uiWater.type != Image.Type.Filled) uiWater.type = Image.Type.Filled;
        
        finish.gameObject.SetActive(false);
        
        _p = FindFirstObjectByType<ProgressionControl>();
    }
    
    // Update is called once per frame
    void Update()
    {
        SetUI();
        
        _full = _cOil >= oilNeeded && _cSpice >= spicesNeeded && _cWater >= waterNeeded;

        if (_full)
        {
            uiOil.gameObject.SetActive(false);
            uiSpice.gameObject.SetActive(false);
            uiWater.gameObject.SetActive(false);
            finish.gameObject.SetActive(true);
            
            
        }
        
        if (_full && !_d)
        {
            _d = true;
            //onceFinish?.Invoke();
            if (transform.GetComponent<SpoonMgmt>() && !transform.GetComponent<SpoonMgmt>().enabled) transform.GetComponent<SpoonMgmt>().enabled = true;
            _p.IncreaseTaskCompletion(missionName);
        }
    }

    public float ModifyOil(float amt)
    {
        if (_cOil >= oilNeeded) return _cOil = oilNeeded;
        return _cOil += amt;
    }

    public float ModifySpice(float amt)
    {
        if (_cSpice >= spicesNeeded) return _cSpice = spicesNeeded;
        return _cSpice += amt;
    }

    public float ModifyWater(float amt)
    {
        if (_cWater >= waterNeeded) return _cWater = waterNeeded;
        return _cWater += amt;
    }

    public Image SetUI()
    {
        uiOil.fillAmount = Mathf.Lerp(0f, 1f, _cOil / oilNeeded);
        uiSpice.fillAmount = Mathf.Lerp(0f, 1f, _cSpice / spicesNeeded);
        uiWater.fillAmount = Mathf.Lerp(0f, 1f, _cWater / waterNeeded);

        return null;
    }

    public float GiveTheOil()
    {
        return _cOil;
    }
    
    public float GiveTheSpice()
    {
        return _cSpice;
    }

    public float GiveTheWater()
    {
        return _cWater;
    }

    public float GiveSomething(SpicingFood.WhatAreYouAddingDude what)
    {
        switch (what)
        {
            case SpicingFood.WhatAreYouAddingDude.Oil:
                return _cOil;
            
            case SpicingFood.WhatAreYouAddingDude.Spices:
                return _cSpice;
            
            case SpicingFood.WhatAreYouAddingDude.Water:
                return _cWater;
        }
        
        return 0;
    }
}
