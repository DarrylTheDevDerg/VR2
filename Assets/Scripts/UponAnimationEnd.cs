using UnityEngine;
using UnityEngine.Events;

public class UponAnimationEnd : MonoBehaviour
{
    public Animator main;
    public AnimationClip clip;
    public int layer;
    
    public UnityEvent onAnimationEnd;
    private bool _d;

    void Start()
    {
        if (!main) main = GetComponent<Animator>();
    }
    
    // Update is called once per frame
    void Update()
    {
        if (!main || !clip) return;

        if (!IsPlayingClip())
        {
            _d = false;
            return;
        }
        
        if (_d) return;

        if (main.GetCurrentAnimatorStateInfo(layer).normalizedTime >= 1)
        {
            _d = true;
            onAnimationEnd.Invoke();
        }
    }

    private bool IsPlayingClip()
    {
        foreach (AnimatorClipInfo info in main.GetCurrentAnimatorClipInfo(layer))
        {
            if (info.clip == clip) return true;
        }
        
        return false;
    }
}
