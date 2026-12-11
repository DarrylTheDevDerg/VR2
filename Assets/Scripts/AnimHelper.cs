using System.Collections.Generic;
using System;
using UnityEngine;

public class AnimHelper : MonoBehaviour
{
    [Serializable]
    public class UponTriggerContact
    {
        public string objName;
        public string animName;
    }
    
    public Animator anim;
    public List<UponTriggerContact> interactions = new List<UponTriggerContact>();
    public string objName;

    private Transform _foundYou;

    void Start()
    {
        _foundYou = transform.Find(objName);
        if (_foundYou && !anim) anim = _foundYou.GetComponent<Animator>();
    }
    
    private void OnTriggerEnter(Collider other)
    {
        foreach (UponTriggerContact contact in interactions)
        {
            if (other.name.Equals(contact.objName)) anim.Play(contact.animName);
            break;
        }
    }
}
