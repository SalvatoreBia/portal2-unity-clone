using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public class PlayerCheckpoint : MonoBehaviour
{
    private List<Vector3> _playerSnapshots = new();
    private Dictionary<GameObject, Vector3> _propSnapshots = new();

    private string _savePath;

    private PortalShooting _ps;

    private void Awake()
    {
        _savePath = Path.Combine(Application.persistentDataPath, "checkpoint_save.json");
    }

    void Start()
    {
        _ps = GetComponent<PortalShooting>();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.L))
        {
            LoadCheckpointFromJSON();
        }
    }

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
        Debug.Log("Checkpoint Salvato!");
    }

    public void LoadCheckpointFromJSON()
    {
        if (!File.Exists(_savePath))
        {
            Debug.LogWarning("Nessun file di salvataggio trovato.");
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

        _ps.DestroyPortals();

        Debug.Log("Checkpoint Caricato!");
    }
}

[System.Serializable]
public class SaveDataWrapper
{
    public List<Vector3> playerHistory = new List<Vector3>();
    public List<PropData> propsList = new List<PropData>();
}

[System.Serializable]
public class PropData
{
    public string id;
    public Vector3 position;
}