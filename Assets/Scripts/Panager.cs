using System;
using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using JetBrains.Annotations;
using Oculus.Interaction;
using UnityEngine.Events;

public class Panager : MonoBehaviour
{
    [Serializable]
    public class MissionData
    {
        public string objName;
        public string missionName;
    }
    
    public Transform center;
    public Collider interact;
    public string targget;
    [CanBeNull] public string validName;
    public int maxCapacity;
    public float radius, angleDeg;
    public bool shouldPlaceCircular;
    
    public UnityEvent validContact;
    
    public List<MissionData> missions;

    private string _oName;
    private List<GameObject> _o = new List<GameObject>();
    private bool _full = false;

    void Update()
    {
        _full = _o.Count == maxCapacity;
        
        if (_full) enabled = false;
    }
    
    void OnTriggerEnter(Collider other)
    {
        if ((!other.CompareTag(targget) || _full ||
             other.transform.IsChildOf(FindAnyObjectByType<Panager>().transform)) &&
            (!other.CompareTag(targget) || _full || string.IsNullOrEmpty(validName) ||
             !other.name.Contains(validName) ||
             other.transform.parent)) return;
        
        PutTheShitIn(other.gameObject);
        validContact?.Invoke();

    }

    private void PutTheShitIn(GameObject g)
    {
        if (_full) return;
        if (g.GetComponent<Grabbable>()) DisableGrabbing(g, g.GetComponent<Grabbable>());
        if (g.GetComponent<Rigidbody>()) g.GetComponent<Rigidbody>().isKinematic = true;
        if (!g.GetComponent<Collider>().isTrigger) g.GetComponent<Collider>().enabled = false;
        if (g.GetComponent<FoodManager>()) g.GetComponent<FoodManager>().enabled = true;
        
        if (shouldPlaceCircular) g.transform.position = CircularPlacing();
        else g.transform.position = center.position;
        
        g.transform.rotation = center.rotation;
        
        g.transform.SetParent(transform);
        _o.Add(g);

        foreach (MissionData m in missions)
        {
            if (m.objName.Equals(g.name))
            {
                ProgressionManipulation.Instance.SingularTaskManipulation(m.missionName);
                break;
            }
        }
        
        if (_o.Count == maxCapacity) _full = true;
    }

    private Vector3 CircularPlacing()
    {
        float r = angleDeg * Mathf.Deg2Rad;
        
        Vector3 local = new Vector3(Mathf.Cos(r),  0, Mathf.Sin(r)) * radius;
        Vector3 wld = center.TransformPoint(local);
        
        if (interact && !interact.ClosestPoint(wld).Equals(wld)) wld = interact.ClosestPoint(wld);
        return wld;
    }
    
    static void DisableGrabbing(GameObject g, Grabbable gr)
    {
        foreach (IInteractable i in g.GetComponentsInChildren<IInteractable>(true))
        {
            if (i is Behaviour b) b.enabled = false;
        }
        
        if (gr) gr.enabled = false;
    }
    
    static void EnableGrabbing(GameObject g, Grabbable gr)
    {
        foreach (IInteractable i in g.GetComponentsInChildren<IInteractable>(true))
        {
            if (i is Behaviour b) b.enabled = true;
        }
        
        if (gr) gr.enabled = true;
    }

    public void UnlockObject(string objName)
    {
        if (transform.childCount > 0)
        {
            foreach (Transform child in transform)
            {
                if (child.name.Equals(objName))
                {
                    if (child.GetComponent<Grabbable>()) EnableGrabbing(child.gameObject, child.GetComponent<Grabbable>());
                    child.GetComponent<Rigidbody>().isKinematic = false;
                    child.GetComponent<Collider>().enabled = true;
                    child.SetParent(null);
                    _o.Remove(child.gameObject);
                    
                    break;
                }
            }
        }
        
        if (transform.childCount == 0) _full = false;
    }
    
    public void UnlockAllObjects()
    {
        if (transform.childCount > 0)
        {
            foreach (Transform child in transform)
            {
                bool g = child.GetComponent<Grabbable>();
                
                if (g) EnableGrabbing(child.gameObject, child.GetComponent<Grabbable>());
                child.GetComponent<Rigidbody>().isKinematic = false;
                child.GetComponent<Collider>().enabled = true;
                child.SetParent(null);
                _o.Clear();
            }
        }
        
        _full = false;
    }
}
