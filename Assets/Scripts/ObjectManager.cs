using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class ObjectManager : MonoBehaviour, IGameManager {
    
    private List<(GameObject, GameObject)> _duplicated = new();

    public ManagerStatus status {get; private set;}
    public void Startup()
    {
        status = ManagerStatus.Started;
    }


    public GameObject GetObject(string id){
        return null;
    }
}