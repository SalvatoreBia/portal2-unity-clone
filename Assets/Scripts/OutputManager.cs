using System;
using System.Collections.Generic;
using UnityEngine;

public class OutputManager : MonoBehaviour
{
    [Serializable]
    public class OutputBinding
    {
        public GameObject target;
        public string methodName = "";
        public bool passCollider = false;
        public bool sendUpwards = false; // se true, manda il message anche ai parent, risalendo la gerarchia
        public bool requireReceiver = false;

        public void Invoke(Collider other)
        {
            if (!target || string.IsNullOrEmpty(methodName)) return;

            var opts = requireReceiver ? SendMessageOptions.RequireReceiver
                                       : SendMessageOptions.DontRequireReceiver;

            if (sendUpwards)
            {
                if (passCollider) target.SendMessageUpwards(methodName, other, opts);
                else              target.SendMessageUpwards(methodName, opts);
            }
            else
            {
                if (passCollider) target.SendMessage(methodName, other, opts);
                else              target.SendMessage(methodName, opts);
            }
        }
    }

    [Header("Trigger Outputs")]
    public List<OutputBinding> onEnter = new List<OutputBinding>();
    public List<OutputBinding> onExit  = new List<OutputBinding>();
    public List<OutputBinding> onStay  = new List<OutputBinding>();

    void OnTriggerEnter(Collider other)
    {
        if (onEnter.Count == 0) return;
        foreach (var binding in onEnter)
        {
            binding?.Invoke(other);
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (onExit.Count == 0) return;
        foreach (var binding in onExit)
        {
            binding?.Invoke(other);
        }
    }

    void OnTriggerStay(Collider other)
    {
        if (onStay.Count == 0) return;
        foreach (var binding in onStay)
        {
            binding?.Invoke(other);
        }    
    }
}
