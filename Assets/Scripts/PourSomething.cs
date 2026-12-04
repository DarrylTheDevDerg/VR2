using JetBrains.Annotations;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class PourSomething : MonoBehaviour
{
    public float timeThreshold, pourAmnt;
    [CanBeNull] public GameObject prefab;
    public SpicingFood.WhatAreYouAddingDude valueMod;
    public string targget;
    
    public bool oneTimeOnly, shouldMission;
    [CanBeNull] public string missionName;
    
    private float _cTime;
    private bool _inContact, _d;
    private GameObject _obj;

    // Update is called once per frame
    void Update()
    {
        if (!_obj || _d) return;
        
        _cTime += Time.deltaTime;

        if (_cTime >= timeThreshold)
        {
            _cTime = 0f;
            
            if (!prefab) PourFunction(_obj);
            if (prefab) PourPrefab(_obj);
            
            if (shouldMission) ProgressionManipulation.Instance.SingularTaskManipulation(missionName);
            if (oneTimeOnly) _d = true;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(targget))
        {
            _inContact = true;
            _obj = other.gameObject;
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(targget) && _obj)
        {
            _inContact = false;
            _obj = null;
        }
    }

    private void PourFunction(GameObject g)
    {
        FoodManager f = g.GetComponent<FoodManager>();
        
        switch (valueMod)
        {
            case SpicingFood.WhatAreYouAddingDude.Oil:
                f.ModifyOil(pourAmnt);
                break;
                    
            case SpicingFood.WhatAreYouAddingDude.Water:
                f.ModifyWater(pourAmnt);
                break;
                    
            case SpicingFood.WhatAreYouAddingDude.Spices:
                f.ModifySpice(pourAmnt);
                break;
        }
    }
    
    private void PourPrefab(GameObject g)
    {
        Instantiate(prefab, g.transform.position, g.transform.rotation);
    }
}
