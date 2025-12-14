using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CheckpointSystem : MonoBehaviour
{
    public static CheckpointSystem Instance { get; private set; }

    public readonly struct ObjSnapshot
    {
        public GameObject Obj { get; }
        public Vector3 Pos { get; }
        public Quaternion Rot { get; }
        public Vector3? LinVelocity { get; }
        public Vector3? AngVelocity { get; }

        public ObjSnapshot(GameObject o, Rigidbody rb)
        {
            Obj = o;
            Pos = o.transform.position;
            Rot = o.transform.rotation;
            LinVelocity = rb != null ? rb.linearVelocity : null;
            AngVelocity = rb != null ? rb.angularVelocity : null;
        }

        public ObjSnapshot(GameObject o)
        {
            Obj = o;
            Pos = o.transform.position;
            Rot = o.transform.rotation;
            LinVelocity = null;
            AngVelocity = null;
        }
    }

    public readonly struct CheckPoint
    {
        public ObjSnapshot Player { get; }
        public ObjSnapshot BluePortal { get; }
        public ObjSnapshot OrangePortal { get; }
        public List<ObjSnapshot> Props { get; }

        public CheckPoint(ObjSnapshot player, ObjSnapshot bluePortal, ObjSnapshot orangePortal, List<ObjSnapshot> props)
        {
            Player = player;
            BluePortal = bluePortal;
            OrangePortal = orangePortal;
            Props = props;
        }
    }

    private CheckPoint _initCheckPoint;
    private CheckPoint _lastCheckPoint;

    public GameObject player;
    private GameObject _playerHeldObjLast;
    private PortalShooting _ps;
    private FPSInput _fps;

    private GameObject _bluePortal;
    private ObjSnapshot _blueSnapshot;
    private GameObject _orangePortal;
    private ObjSnapshot _orangeSnapshot;

    private List<GameObject> _dynamicProps = new();

    [Header("Dynamic Props")]
    [Tooltip("All objects marked as draggable")]
    public List<GameObject> draggables = new();


    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        _ps = player.GetComponent<PortalShooting>();
        _fps = player.GetComponent<FPSInput>();


        _bluePortal = Managers.Portal.GetPortal("blue");
        _orangePortal = Managers.Portal.GetPortal("orange");
        _blueSnapshot = _bluePortal != null ? new ObjSnapshot(_bluePortal) : default;
        _orangeSnapshot = _orangePortal != null ? new ObjSnapshot(_orangePortal) : default;

        _playerHeldObjLast = null;


        _initCheckPoint = _lastCheckPoint = CreateCheckpointFromSnapshots();
    }

    private ObjSnapshot CreatePlayerSnapshot()
    {
        Rigidbody rb = player.GetComponent<Rigidbody>();
        return new ObjSnapshot(player, rb);
    }

    private void UpdatePortalSnapshots()
    {
        if (_bluePortal != null) _blueSnapshot = new ObjSnapshot(_bluePortal);
        if (_orangePortal != null) _orangeSnapshot = new ObjSnapshot(_orangePortal);
    }

    private List<ObjSnapshot> CreatePropsSnapshots()
    {
        return draggables.Concat(_dynamicProps)
            .Select(o =>
            {
                var rb = o.GetComponent<Rigidbody>();
                return new ObjSnapshot(o, rb);
            }).ToList();
    }

    private CheckPoint CreateCheckpointFromSnapshots()
    {
        return new CheckPoint(
            CreatePlayerSnapshot(),
            _blueSnapshot,
            _orangeSnapshot,
            CreatePropsSnapshots()
        );
    }

    public void UpdateLastCheckpoint()
    {
        _playerHeldObjLast = _fps.GetHeldObject();
        UpdatePortalSnapshots();
        _lastCheckPoint = CreateCheckpointFromSnapshots();
    }

    public void RegisterDynamicProp(GameObject obj)
    {
        if (!_dynamicProps.Contains(obj))
        {
            _dynamicProps.Add(obj);
        }
    }

    public void ResetToInitialCheckpoint() => ApplyCheckpoint(false);
    public void ResetToLastCheckpoint() => ApplyCheckpoint(true);

    private void ApplyCheckpoint(bool isLastCheckpoint)
    {
        CheckPoint cp = isLastCheckpoint ? _lastCheckPoint : _initCheckPoint;


        player.transform.SetPositionAndRotation(cp.Player.Pos, cp.Player.Rot);
        ResetRigidbody(player);


        if (cp.BluePortal.Obj != null)
        {
            cp.BluePortal.Obj.transform.SetPositionAndRotation(cp.BluePortal.Pos, cp.BluePortal.Rot);
            ResetRigidbody(cp.BluePortal.Obj);
        }

        if (cp.OrangePortal.Obj != null)
        {
            cp.OrangePortal.Obj.transform.SetPositionAndRotation(cp.OrangePortal.Pos, cp.OrangePortal.Rot);
            ResetRigidbody(cp.OrangePortal.Obj);
        }


        foreach (var snap in cp.Props)
        {
            if (snap.Obj != null)
            {
                snap.Obj.transform.SetPositionAndRotation(snap.Pos, snap.Rot);
                ResetRigidbody(snap.Obj);
            }
        }


        if (_playerHeldObjLast != null && _playerHeldObjLast.activeInHierarchy)
        {
            _fps.PickupObject(_playerHeldObjLast);
        }

        if (!isLastCheckpoint)
        {
            foreach (var obj in _dynamicProps)
            {
                if (obj != null)
                {
                    if (obj.TryGetComponent<CompanionCube>(out var cube))
                        cube.GetCubeGenerator().UpdateCubeReference(null);

                    Destroy(obj);
                }
            }
            _dynamicProps.Clear();
        }
        else
        {
            HashSet<GameObject> checkpointProps = new(cp.Props.Select(s => s.Obj));
            for (int i = _dynamicProps.Count - 1; i >= 0; i--)
            {
                GameObject obj = _dynamicProps[i];
                if (obj == null || !checkpointProps.Contains(obj))
                {
                    if (obj != null)
                    {
                        if (obj.TryGetComponent<CompanionCube>(out var cube))
                            cube.GetCubeGenerator().UpdateCubeReference(null);

                        Destroy(obj);
                    }
                    _dynamicProps.RemoveAt(i);
                }
            }
        }
    }

    private void ResetRigidbody(GameObject obj)
    {
        if (obj.TryGetComponent<Rigidbody>(out var rb))
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    public void SaveCheckpointToDisk(string filename = "checkpoint.json")
    {
        string path = System.IO.Path.Combine(Application.persistentDataPath, filename);
        UpdatePortalSnapshots();
        CheckpointSerializer.Save(path, CreateCheckpointFromSnapshots());
    }

    public void LoadCheckpointFromDisk(string filename = "checkpoint.json")
    {
        string path = System.IO.Path.Combine(Application.persistentDataPath, filename);
        var serialized = CheckpointSerializer.Load(path);
        if (serialized == null) return;

        Dictionary<string, GameObject> objectMap = BuildObjectMap();

        if (!TryReconstructCheckpoint(serialized, objectMap, out CheckPoint reconstructed))
        {
            Debug.LogError("LoadCheckpointFromDisk: impossibile ricostruire checkpoint!");
            return;
        }

        _lastCheckPoint = reconstructed;
        ApplyCheckpoint(true);
        Debug.Log($"Checkpoint caricato da {path}");
    }

    private Dictionary<string, GameObject> BuildObjectMap()
    {
        var map = new Dictionary<string, GameObject>();
        foreach (var uid in FindObjectsByType<UniqueID>(FindObjectsSortMode.None))
        {
            if (!string.IsNullOrEmpty(uid.ID))
                map[uid.ID] = uid.gameObject;
        }
        return map;
    }

    private bool TryReconstructCheckpoint(
        CheckpointSerializer.SerializableCheckpoint serialized,
        Dictionary<string, GameObject> objectMap,
        out CheckPoint checkpoint)
    {
        checkpoint = default;

        if (!objectMap.TryGetValue(serialized.Player.ID, out GameObject playerObj)) return false;

        GameObject blueObj = null;
        GameObject orangeObj = null;

        if (!string.IsNullOrEmpty(serialized.BluePortal.ID))
            objectMap.TryGetValue(serialized.BluePortal.ID, out blueObj);

        if (!string.IsNullOrEmpty(serialized.OrangePortal.ID))
            objectMap.TryGetValue(serialized.OrangePortal.ID, out orangeObj);

        var propObjs = new List<GameObject>();
        foreach (var propSnap in serialized.Props)
        {
            if (!string.IsNullOrEmpty(propSnap.ID) && objectMap.TryGetValue(propSnap.ID, out GameObject propObj))
                propObjs.Add(propObj);
        }

        ObjSnapshot blueSnapshot = blueObj != null ? new ObjSnapshot(blueObj) : default;
        ObjSnapshot orangeSnapshot = orangeObj != null ? new ObjSnapshot(orangeObj) : default;

        Rigidbody playerRb = playerObj != null ? playerObj.GetComponent<Rigidbody>() : null;
        var propSnaps = propObjs.Select(o => new ObjSnapshot(o, o.GetComponent<Rigidbody>())).ToList();

        checkpoint = new CheckPoint(
            new ObjSnapshot(playerObj, playerRb),
            blueSnapshot,
            orangeSnapshot,
            propSnaps
        );

        return true;
    }
}
