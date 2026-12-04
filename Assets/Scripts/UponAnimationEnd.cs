using UnityEngine;
using UnityEngine.Events;

public class UponAnimationEnd : MonoBehaviour
{
    public Animator main;
    public AnimationClip clip;
    
    public UnityEvent onAnimationEnd;
    private bool _d;

    // Update is called once per frame
    void Update()
    {
        if (_d) return;
        
        if (main.GetCurrentAnimatorStateInfo(0).IsName(clip.name))
        {
            if (main.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1)
            {
                onAnimationEnd.Invoke();
                _d = true;
            }
        }
    }
}
