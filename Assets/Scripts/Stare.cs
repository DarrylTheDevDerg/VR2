using UnityEngine;

public class Stare : MonoBehaviour
{
    public enum Axis{X, Y, Z, XY, XZ, YZ, XYZ}
    
    public Axis whichWay;
    public Transform target;

    void Start()
    {
        if (!target) target = FindFirstObjectByType<Camera>().transform;
    }
    
    // Update is called once per frame
    void Update()
    {
        transform.LookAt(new Vector3(target.position.x * -1, target.position.y, target.position.z), Vector3.up);
    }

    void LookAtTheClown(Transform to)
    {
        switch (whichWay)
        {
            case Axis.X:
                transform.rotation = new Quaternion();
                break;
            
            case Axis.Y:
                break;
            
            case Axis.Z:
                break;
            
            case Axis.XY:
                break;
            
            case Axis.XZ:
                break;
            
            case Axis.YZ:
                break;
            
            case Axis.XYZ:
                break;
        }
    }
}
