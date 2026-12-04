using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class VRMenu : MonoBehaviour
{
    public Transform head;
    public float distance, followSpeed, yOffset, fadeTime, stayTime;
    public CanvasGroup cg;

    private float _cTime;
    private bool _d;

    // Update is called once per frame
    void LateUpdate()
    {
        if (!head) return;
        
        _cTime += Time.deltaTime;
        
        Vector3 target = head.position + head.forward * distance;
        target.y += yOffset;
        
        transform.position = Vector3.Lerp(transform.position, target, followSpeed * Time.deltaTime);
        
        Quaternion targetRot = Quaternion.LookRotation(transform.position - head.position);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, followSpeed * Time.deltaTime);
        
        if (_cTime > stayTime && !_d)
        {
            _d = true;
        }
    }

    IEnumerator Fade(CanvasGroup cl, float from, float to)
    {
        float t = 0f;
        float c = cl.alpha;

        while (t < fadeTime)
        {
            t += Time.deltaTime;
            c = Mathf.Lerp(from, to, t / fadeTime);
            cl.alpha = c;
            
            yield return null;
        }
    }

    public void ResetCanvasGroup()
    {
        _d = false;
        cg.alpha = 1f;
    }
}
