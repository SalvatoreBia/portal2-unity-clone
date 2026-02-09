using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Central hub for accessing and initializing global game managers.
/// Ensures all managers are started in the correct sequence.
/// </summary>
[RequireComponent(typeof(PortalManager))]
[RequireComponent(typeof(PlayerManager))]
[RequireComponent(typeof(ObjectManager))]
[RequireComponent(typeof(SoundManager))]
[RequireComponent(typeof(GameMenuManager))]
public class Managers : MonoBehaviour {

    /// <summary> Singleton access to the PortalManager. </summary>
    public static PortalManager Portal {get; private set;}
    /// <summary> Singleton access to the PlayerManager. </summary>
    public static PlayerManager Player {get; private set;}
    /// <summary> Singleton access to the ObjectManager. </summary>
    public static ObjectManager Objects {get; private set;}
    /// <summary> Singleton access to the SoundManager. </summary>
    public static SoundManager Sound {get; private set;}
    /// <summary> Singleton access to the GameMenuManager. </summary>
    public static GameMenuManager GameMenu {get; set;}

    /// <summary> The list of managers to be initialized in order. </summary>
    private List<IGameManager> _startSequence;
    
    /// <summary>
    /// Initializes singleton references and starts the manager initialization sequence.
    /// </summary>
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

    /// <summary>
    /// Coroutine that iterates through the start sequence, calling Startup on each manager
    /// and waiting until all reports are in the Started status.
    /// </summary>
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