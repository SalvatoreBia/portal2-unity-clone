using System.Reflection;
using UnityEngine;

public class OutputManager : MonoBehaviour
{
    public enum Output
    {
        OnTriggerEnter,
        OnTriggerExit,
        OnTriggerStay
    };

    public Output outputType;

    [Header("Output Entity")]
    [SerializeField]
    private GameObject _targetEntity;
    [SerializeField]
    private string _targetMethod;

    void OnTriggerEnter(Collider other)
    {
        if (outputType == Output.OnTriggerEnter)
        {
            InvokeTargetFunction(other);
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (outputType == Output.OnTriggerExit)
        {
            InvokeTargetFunction(other);
        }
    }

    void OnTriggerStay(Collider other)
    {
        if (outputType == Output.OnTriggerStay)
        {
            InvokeTargetFunction(other);
        }
    }

    void InvokeTargetFunction(Collider other)
    {
        if (_targetEntity == null || string.IsNullOrEmpty(_targetMethod)) return;

        _targetEntity.SendMessage(_targetMethod, SendMessageOptions.DontRequireReceiver);
    }

}
