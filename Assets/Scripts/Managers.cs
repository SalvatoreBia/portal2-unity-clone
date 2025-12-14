using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.Serialization;

[RequireComponent(typeof(PortalManager))]
[RequireComponent(typeof(PlayerManager))]
[RequireComponent(typeof(ObjectManager))]
public class Managers : MonoBehaviour {

    public static PortalManager Portal {get; private set;}
    public static PlayerManager Player {get; private set;}
    public static ObjectManager Objects {get; private set;}
    private List<IGameManager> _startSequence;
    
    void Awake() {
        Portal = GetComponent<PortalManager>();
        Player = GetComponent<PlayerManager>();
        Objects = GetComponent<ObjectManager>();

        _startSequence = new List<IGameManager>();
        _startSequence.Add(Portal);
        _startSequence.Add(Player);
        _startSequence.Add(Objects);
        StartCoroutine(StartupManagers());
    }
    private IEnumerator StartupManagers() {
        foreach (IGameManager manager in _startSequence) {
            manager.Startup();
        }
        yield return null;

        int numModules = _startSequence.Count;
        int numReady = 0;
        
        while (numReady < numModules) {
            int lastReady = numReady;
            numReady = 0;
            foreach (IGameManager manager in _startSequence)
            {
                if (manager.status == ManagerStatus.Started)
                {
                    numReady++;
                }
            }
            if (numReady > lastReady)
            {
                Debug.Log ("Progress: " + numReady + "/" + numModules);
            }
            yield return null;
        }
        Debug.Log("All managers started up");
    }
}