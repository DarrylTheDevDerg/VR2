using UnityEngine;

public class ProgressionManipulation : MonoBehaviour
{
    public static ProgressionManipulation Instance;

    private ProgressionControl _p;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        if (!Instance)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }
    
    void Start() => _p = FindFirstObjectByType<ProgressionControl>();

    public void SingularTaskManipulation(string n)
    {
        int x = _p.RelayCurrentStep();

        foreach (ProgressionControl.Task t in _p.steps[x].groceryList)
        {
            if (t.name.Equals(n)) t.isDone = true;
            break;
        }
    }

    public void MultipleTaskManipulation(string[] n)
    {
        int x = _p.RelayCurrentStep();

        foreach (ProgressionControl.Task t in _p.steps[x].groceryList)
        {
            foreach (string no in n)
            {
                if (t.name.Equals(no)) t.isDone = true;
            }
        }
    }
}
