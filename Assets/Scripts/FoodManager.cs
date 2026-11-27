using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

public class FoodManager : MonoBehaviour
{
    public float oilNeeded, spicesNeeded;
    public Image uiOil, uiSpice;
    public UnityEvent onceFinish;
    public string missionName;
    
    private float _cOil, _cSpice;
    private bool _full, _d;
    private ProgressionControl _p;

    void Start()
    {
        if (uiOil.type != Image.Type.Filled) uiOil.type = Image.Type.Filled;
        if (uiSpice.type != Image.Type.Filled) uiSpice.type = Image.Type.Filled;
        
        _p = FindFirstObjectByType<ProgressionControl>();
    }
    
    // Update is called once per frame
    void Update()
    {
        SetUI();
        
        _full = _cOil >= oilNeeded && _cSpice >= spicesNeeded;
        
        if (_full && !_d)
        {
            _d = true;
            //onceFinish?.Invoke();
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

    public Image SetUI()
    {
        uiOil.fillAmount = Mathf.Lerp(0f, 1f, _cOil / oilNeeded);
        uiSpice.fillAmount = Mathf.Lerp(0f, 1f, _cSpice / spicesNeeded);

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
}
