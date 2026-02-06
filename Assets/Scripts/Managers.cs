using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.Serialization;

[RequireComponent(typeof(PortalManager))]
[RequireComponent(typeof(PlayerManager))]
[RequireComponent(typeof(ObjectManager))]
[RequireComponent(typeof(SoundManager))]
[RequireComponent(typeof(GameMenuManager))]
public class Managers : MonoBehaviour {

    public static PortalManager Portal {get; private set;}
    public static PlayerManager Player {get; private set;}
    public static ObjectManager Objects {get; private set;}
    public static SoundManager Sound {get; private set;}
    public static GameMenuManager GameMenu {get; set;}
    private List<IGameManager> _startSequence;
    
    void Awake() {
        Portal = GetComponent<PortalManager>();
        Player = GetComponent<PlayerManager>();
        Objects = GetComponent<ObjectManager>();
        Sound = GetComponent<SoundManager>();
        GameMenu = GetComponent<GameMenuManager>();

        _startSequence = new List<IGameManager>();
        _startSequence.Add(Portal);
        _startSequence.Add(Player);
        _startSequence.Add(Objects);
        _startSequence.Add(Sound);
        _startSequence.Add(GameMenu);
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