using UnityEngine;
using UnityEngine.EventSystems;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Events;

public class IntuitiveGameplay : MonoBehaviour
{
    [Serializable]
    public class ProgressionState
    {
        public bool shouldSearch;
        public string searchName;
        
        public UnityEvent whatToDo;
        private bool _hasFired;

        public bool GotFired()
        {
            return _hasFired;
        }

        public bool SetFired(bool value)
        {
            if (value) return true;
            return false;
        }
    }

    [Serializable]
    public class ItemManipulation
    {
        public GameObject thing;
    }
    
    public List<ProgressionState> states = new List<ProgressionState>();
    public bool doInStart;
    public int CurrentIndex => Index;

    private static ProgressionControl PC => FindFirstObjectByType<ProgressionControl>();
    private int Index => PC.RelayCurrentStep();
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (doInStart) ImGoingToDoIt();
    }

    // Update is called once per frame
    void Update()
    {
        if (!states[CurrentIndex].GotFired()) ImGoingToDoIt();
    }

    void ImGoingToDoIt()
    {
        if (states[CurrentIndex].GotFired()) return;
        states[CurrentIndex].SetFired(true);
        
        states[CurrentIndex].whatToDo.Invoke();
    }
}
