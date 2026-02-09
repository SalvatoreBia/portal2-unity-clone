using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Component attached to the player to manage saving and loading of position snapshots for both the player and tracked props.
/// </summary>
public class PlayerCheckpoint : MonoBehaviour
{
    /// <summary> Historical list of player position snapshots. </summary>
    private List<Vector3> _playerSnapshots = new();
    /// <summary> Map of current prop game objects to their snapshotted positions. </summary>
    private Dictionary<GameObject, Vector3> _propSnapshots = new();

    /// <summary> Absolute path to the checkpoint JSON file. </summary>
    private string _savePath;

    /// <summary> Reference to the PortalShooting script to clear portals on load. </summary>
    private PortalShooting _ps;

    /// <summary>
    /// Initializes the save file path.
    /// </summary>
    private void Awake()
    {
        _savePath = Path.Combine(Application.persistentDataPath, "checkpoint_save.json");
    }

    /// <summary>
    /// Gets required components.
    /// </summary>
    void Start()
    {
        _ps = GetComponent<PortalShooting>();
    }

    /// <summary>
    /// Listens for the 'L' key to trigger a checkpoint load.
    /// </summary>
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.L))
        {
            LoadCheckpointFromJSON();
        }
    }

    /// <summary>
    /// Updates the current checkpoint with new snapshots and saves it to disk.
    /// </summary>
    /// <param name="props">List of prop game objects to track.</param>
    public void UpdateCheckpoint(List<GameObject> props)
    {
        _playerSnapshots.Add(transform.position);
        _propSnapshots.Clear();

        foreach (GameObject obj in props)
        {
            if (obj != null) _propSnapshots[obj] = obj.transform.position;
        }

        SaveCheckpointToJSON();
    }

    /// <summary>
    /// Serializes the current snapshot state to a JSON file.
    /// </summary>
    private void SaveCheckpointToJSON()
    {
        SaveDataWrapper dataToSave = new SaveDataWrapper();
        
        dataToSave.playerHistory = new List<Vector3>(_playerSnapshots);

        foreach (KeyValuePair<GameObject, Vector3> entry in _propSnapshots)
        {
            GameObject obj = entry.Key;
            if (obj == null) continue;

            UniqueID idComponent = obj.GetComponent<UniqueID>();
            if (idComponent != null)
            {
                PropData propData = new PropData();
                propData.id = idComponent.ID;
                propData.position = entry.Value;
                dataToSave.propsList.Add(propData);
            }
        }

        string json = JsonUtility.ToJson(dataToSave, true);
        File.WriteAllText(_savePath, json);
        Debug.Log("Checkpoint Saved!");
    }

    /// <summary>
    /// Loads the checkpoint state from the JSON file and restores positions.
    /// </summary>
    public void LoadCheckpointFromJSON()
    {
        if (!File.Exists(_savePath))
        {
            Debug.LogWarning("No save file found.");
            return;
        }

        string json = File.ReadAllText(_savePath);
        SaveDataWrapper loadedData = JsonUtility.FromJson<SaveDataWrapper>(json);

        if (loadedData.playerHistory.Count > 0)
        {
            Vector3 lastPos = loadedData.playerHistory[loadedData.playerHistory.Count - 1];
            
            CharacterController cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            
            transform.position = lastPos;
            
            if (cc != null) cc.enabled = true;

            _playerSnapshots = loadedData.playerHistory;
        }

        UniqueID[] allSceneObjects = FindObjectsByType<UniqueID>(FindObjectsSortMode.None);

        Dictionary<string, GameObject> sceneLookup = new();
        foreach (var obj in allSceneObjects)
        {
            if (!sceneLookup.ContainsKey(obj.ID))
            {
                sceneLookup.Add(obj.ID, obj.gameObject);
            }
        }

        _propSnapshots.Clear();

        foreach (PropData data in loadedData.propsList)
        {
            if (sceneLookup.ContainsKey(data.id))
            {
                GameObject realObject = sceneLookup[data.id];
                
                Rigidbody rb = realObject.GetComponent<Rigidbody>();
                if (rb != null) 
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                    rb.Sleep();
                }

                realObject.transform.position = data.position;

                _propSnapshots[realObject] = data.position;
            }
        }

        if (_ps != null) _ps.DestroyPortals();

        Debug.Log("Checkpoint Loaded!");
    }
}

/// <summary>
/// Wrapper class for serializing checkpoint data.
/// </summary>
[System.Serializable]
public class SaveDataWrapper
{
    /// <summary> List of historical player positions. </summary>
    public List<Vector3> playerHistory = new List<Vector3>();
    /// <summary> List of tracked prop data (IDs and positions). </summary>
    public List<PropData> propsList = new List<PropData>();
}

/// <summary>
/// Serializable data structure for a single prop's snapshot.
/// </summary>
[System.Serializable]
public class PropData
{
    /// <summary> The unique identifier for the prop. </summary>
    public string id;
    /// <summary> The recorded position of the prop. </summary>
    public Vector3 position;
}