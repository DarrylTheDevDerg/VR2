using UnityEngine;

public class FollowThing : MonoBehaviour
{
    public enum FollowAxis { X, Y, Z, XY, XZ, YZ, XYZ }
    
    public Transform track;
    public float speed;
    public FollowAxis whichAxis;

    // Update is called once per frame
    void Update()
    {
        Follow();
    }

    void Follow()
    {
        if (!track) return;
        
        switch (whichAxis)
        {
            case FollowAxis.X:
                transform.position = Vector3.MoveTowards(transform.position, new Vector3(track.position.x, transform.position.y, transform.position.z), Time.deltaTime * speed);
                break;
            
            case FollowAxis.Y:
                transform.position = Vector3.MoveTowards(transform.position, new Vector3(transform.position.x, track.position.y, transform.position.z), Time.deltaTime * speed);
                break;
            
            case FollowAxis.Z:
                transform.position = Vector3.MoveTowards(transform.position, new Vector3(transform.position.x, transform.position.y, track.position.z), Time.deltaTime * speed);
                break;
            
            case FollowAxis.XY:
                transform.position = Vector3.MoveTowards(transform.position, new Vector3(track.position.x, track.position.y, transform.position.z), Time.deltaTime * speed);
                break;
            
            case FollowAxis.XZ:
                transform.position = Vector3.MoveTowards(transform.position, new Vector3(track.position.x, transform.position.y, track.position.z), Time.deltaTime * speed);
                break;
            
            case FollowAxis.YZ:
                transform.position = Vector3.MoveTowards(transform.position, new Vector3(transform.position.x, track.position.y, track.position.z), Time.deltaTime * speed);
                break;
            
            case FollowAxis.XYZ:
                transform.position = Vector3.MoveTowards(transform.position, new Vector3(track.position.x, track.position.y, track.position.z), Time.deltaTime * speed);
                break;
        }
    }

    public void ChangeFollowObject(GameObject obj)
    {
        track = obj.transform;
    }
}
