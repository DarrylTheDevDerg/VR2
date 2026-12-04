using UnityEngine;
using System;
using System.Collections.Generic;
using UnityEngine.Events;
using Vector3 = UnityEngine.Vector3;

public class Cuttable : MonoBehaviour
{
    [Serializable]
    public class CutStage
    {
        [Header("This must contain the 'piece' to display, it HAS to be\nan inactive GameObject child.")]
        public GameObject piece;
        [Header("A toggle to willingly make the original piece disappear.\nRarely needed as the script hides it natively.")]
        public bool disappear;
    }
    
    [Header("THIS MUSTN'T BE EMPTY! IT HAS TO CONTAIN\nTHE ORIGINAL GAMEOBJECT!")]
    public GameObject start;
    [Header("Fill this list in order that makes them give the illusion of cutting.")]
    public List<CutStage> steps;

    public float cutCooldown;
    
    [Header("THIS AUTOMATICALLY FIRES ONCE REACHING THE END\nOF THE LIST!")]
    public UnityEvent uponFinish;

    public string missionName;
    
    private int _currentCut;
    private float _cooldown;
    private Rigidbody _rb;
    private bool _d;
    private Vector3 _s;

    private ProgressionControl _p;

    void Start()
    {
        _rb = GetComponent<Rigidbody>();
        _p = FindFirstObjectByType<ProgressionControl>();

        if (!start)
        {
            enabled = false;
            return;
        }
        
        _s = start.transform.localScale;

        foreach (var step in steps)
        {
            if (step.piece) step.piece.SetActive(false);
        }
    }
    
    private void Update()
    {
        if (_cooldown > 0)
            _cooldown -= Time.deltaTime;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Knife") && _cooldown <= 0)
        {
            Advance();
        }
    }

    public void Advance()
    {
        if (_d || _currentCut >= steps.Count) return;
        
        CutStage stage = steps[_currentCut];
        
        if (stage.piece) stage.piece.SetActive(true);
        
        _currentCut++;

        Vector3 s = _s;
        s.x = _s.x / (_currentCut + 1);
        start.transform.localScale = s;
        
        if (stage.disappear) start.SetActive(false);
        
        _cooldown = cutCooldown;
        
        if (_currentCut == steps.Count) FuckThisShitImOut();
    }

    public void ResetRigidbodyStuff()
    {
        if (_rb) _rb.constraints = RigidbodyConstraints.None;
    }

    public void FuckThisShitImOut()
    {
        if (_d) return;
        _d = true;
        
        start.SetActive(false);
        ProgressionManipulation.Instance.SingularTaskManipulation(missionName);
        _p.IncreaseTaskCompletion(missionName);
        uponFinish.Invoke();
    }
}
