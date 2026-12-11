using UnityEngine;

public class GlowHelper : MonoBehaviour
{
    public string objectName;

    public void ManageGlow(bool v)
    {
        GameObject glow = GameObject.Find(objectName);
        
        if (glow.GetComponent<GlowHelper>()) glow.GetComponent<GlowHelper>().enabled = v;
    }

    public void SetObjectName(string newName)
    {
        objectName = newName;
    }
}
