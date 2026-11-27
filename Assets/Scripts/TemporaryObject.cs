using UnityEngine;

public class TemporaryObject : MonoBehaviour
{
    public float halflife;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Destroy(gameObject, halflife);
    }
}
