using JetBrains.Annotations;
using UnityEngine;
using Oculus.Interaction;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public class AlchemyFromTriggers : MonoBehaviour
{
    [CanBeNull] public GameObject targetObject;
    public GameObject newObject;
    
    [CanBeNull] public string targetName;
    public string missionName;
    public bool shouldDestroy;
    public UnityEvent uponCombine;

    private bool _done;
    private ProgressionControl _p;

    void Start()
    {
        _p = FindFirstObjectByType<ProgressionControl>();
    }

    void OnTriggerEnter(Collider other)
    {
        if (!newObject) return;
        
        if (other.gameObject.Equals(targetObject)) 
            Alakazam(targetObject);
        
        else if (!targetObject && other.name.Equals(targetName) && !string.IsNullOrEmpty(targetName))
            Alakazam(other.gameObject);
    }

    void Alakazam(GameObject obj)
    {
        if (_done) return;
        
        if (obj.GetComponent<Grabbable>()) DisableGrabbing(obj, obj.GetComponent<Grabbable>());
        
        Instantiate(newObject, obj.transform.position, Quaternion.identity);
        uponCombine?.Invoke();
        _p.IncreaseTaskCompletion(missionName);
        
        if (shouldDestroy)
        {
            Destroy(obj);
            Destroy(this);
        }
        else
        {
            obj.SetActive(false);
            this.gameObject.SetActive(false);
        }
        
        enabled = false;
        _done = true;
    }
    
    static void DisableGrabbing(GameObject g, Grabbable gr)
    {
        foreach (IInteractable i in g.GetComponentsInChildren<IInteractable>(true))
        {
            if (i is Behaviour b) b.enabled = false;
        }
        
        if (gr) gr.enabled = false;
    }
}
