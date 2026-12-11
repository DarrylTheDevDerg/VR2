using UnityEngine;

public class FuckingPrefabsMan : MonoBehaviour
{
    public string objName, animationName;
    public Animator anim;
    
    private GameObject _foundYou;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _foundYou = GameObject.Find(objName);
        if (_foundYou) anim = _foundYou.GetComponent<Animator>();
    }

    public void ManipulateElement()
    {
        anim.Play(animationName);
    }

    public void ManipulateElementByName(string n)
    {
        anim.Play(n);
    }
}
