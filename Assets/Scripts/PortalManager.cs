using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class PortalManager : MonoBehaviour, IGameManager
{

    public ManagerStatus status { get; private set; }

    private GameObject _orangePortal;
    private GameObject _bluePortal;

    public void Startup()
    {
        status = ManagerStatus.Started;
        _orangePortal = null;
        _bluePortal = null;
    }
    public void SetPortal(GameObject portal, string color)
    {
        if (color == "orange")
        {
            _orangePortal = portal;
        }
        else if (color == "blue")
        {
            _bluePortal = portal;
        }
        else
        {
            // exception to be added here
        }
    }

    public GameObject GetPortal(string color)
    {
        if (color == "orange")
        {
            return _orangePortal;
        }
        else if (color == "blue")
        {
            return _bluePortal;
        }
        else
        {
            // exception to be added here
            return null;
        }
    }
}