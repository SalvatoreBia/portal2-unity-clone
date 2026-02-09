using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Manages the game's checkpoint system, including taking snapshots of the player, portals, and props.
/// Allows resetting the game state to either the initial start state or the last reached checkpoint.
/// </summary>
public class CheckpointSystem : MonoBehaviour
{
    /// <summary> Singleton instance of the CheckpointSystem. </summary>
    public static CheckpointSystem Instance { get; private set; }

    /// <summary>
    /// Represents a snapshot of a GameObject's physical state at a specific point in time.
    /// </summary>
    public readonly struct ObjSnapshot
    {
        /// <summary> The GameObject that was snapped. </summary>
        public GameObject Obj { get; }
        /// <summary> World position of the object. </summary>
        public Vector3 Pos { get; }
        /// <summary> World rotation of the object. </summary>
        public Quaternion Rot { get; }
        /// <summary> Linear velocity of the object's Rigidbody, if it exists. </summary>
        public Vector3? LinVelocity { get; }
        /// <summary> Angular velocity of the object's Rigidbody, if it exists. </summary>
        public Vector3? AngVelocity { get; }

        /// <summary>
        /// Creates a snapshot including Rigidbody physics state.
        /// </summary>
        public ObjSnapshot(GameObject o, Rigidbody rb)
        {
            Obj = o;
            Pos = o.transform.position;
            Rot = o.transform.rotation;
            LinVelocity = rb != null ? rb.linearVelocity : null;
            AngVelocity = rb != null ? rb.angularVelocity : null;
        }

        /// <summary>
        /// Creates a snapshot without Rigidbody physics state.
        /// </summary>
        public ObjSnapshot(GameObject o)
        {
            Obj = o;
            Pos = o.transform.position;
            Rot = o.transform.rotation;
            LinVelocity = null;
            AngVelocity = null;
        }
    }

    /// <summary>
    /// Represents a full game state checkpoint.
    /// </summary>
    public readonly struct CheckPoint
    {
        /// <summary> Snapshot of the player. </summary>
        public ObjSnapshot Player { get; }
        /// <summary> Snapshot of the blue portal. </summary>
        public ObjSnapshot BluePortal { get; }
        /// <summary> Snapshot of the orange portal. </summary>
        public ObjSnapshot OrangePortal { get; }
        /// <summary> List of snapshots for all props in the scene. </summary>
        public List<ObjSnapshot> Props { get; }

        /// <summary>
        /// Initializes a new checkpoint with the provided snapshots.
        /// </summary>
        public CheckPoint(ObjSnapshot player, ObjSnapshot bluePortal, ObjSnapshot orangePortal, List<ObjSnapshot> props)
        {
            Player = player;
            BluePortal = bluePortal;
            OrangePortal = orangePortal;
            Props = props;
        }
    }

    /// <summary> The checkpoint captured at the very beginning of the level. </summary>
    private CheckPoint _initCheckPoint;
    /// <summary> The most recently updated checkpoint. </summary>
    private CheckPoint _lastCheckPoint;

    /// <summary> Reference to the player GameObject. </summary>
    public GameObject player;
    /// <summary> Stores the object the player was holding when the last checkpoint was updated. </summary>
    private GameObject _playerHeldObjLast;
    /// <summary> Reference to the player's PortalShooting component. </summary>
    private PortalShooting _ps;
    /// <summary> Reference to the player's FPSInput component. </summary>
    private FPSInput _fps;

    /// <summary> Reference to the blue portal GameObject. </summary>
    private GameObject _bluePortal;
    /// <summary> Current snapshot of the blue portal. </summary>
    private ObjSnapshot _blueSnapshot;
    /// <summary> Reference to the orange portal GameObject. </summary>
    private GameObject _orangePortal;
    /// <summary> Current snapshot of the orange portal. </summary>
    private ObjSnapshot _orangeSnapshot;

    /// <summary> List of dynamically registered props (e.g., spawned cubes). </summary>
    private List<GameObject> _dynamicProps = new();

    /// <summary> List of pre-placed draggable objects in the scene. </summary>
    [Header("Dynamic Props")]
    [Tooltip("All objects marked as draggable")]
    public List<GameObject> draggables = new();


    /// <summary>
    /// Awake is used to initialize the singleton instance.
    /// </summary>
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    /// <summary>
    /// Start is used to initialize references and capture the initial checkpoint.
    /// </summary>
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

    /// <summary>
    /// Creates a physics-enabled snapshot of the player.
    /// </summary>
    /// <returns>A new ObjSnapshot of the player.</returns>
    private ObjSnapshot CreatePlayerSnapshot()
    {
        Rigidbody rb = player.GetComponent<Rigidbody>();
        return new ObjSnapshot(player, rb);
    }

    /// <summary>
    /// Updates the internal snapshots for both portals.
    /// </summary>
    private void UpdatePortalSnapshots()
    {
        if (_bluePortal != null) _blueSnapshot = new ObjSnapshot(_bluePortal);
        if (_orangePortal != null) _orangeSnapshot = new ObjSnapshot(_orangePortal);
    }

    /// <summary>
    /// Creates physics-enabled snapshots for all tracked props and draggables.
    /// </summary>
    /// <returns>A list of ObjSnapshots for all props.</returns>
    private List<ObjSnapshot> CreatePropsSnapshots()
    {
        return draggables.Concat(_dynamicProps)
            .Select(o =>
            {
                var rb = o.GetComponent<Rigidbody>();
                return new ObjSnapshot(o, rb);
            }).ToList();
    }

    /// <summary>
    /// Combines player, portal, and prop snapshots into a complete CheckPoint.
    /// </summary>
    /// <returns>A new CheckPoint representing the current game state.</returns>
    private CheckPoint CreateCheckpointFromSnapshots()
    {
        return new CheckPoint(
            CreatePlayerSnapshot(),
            _blueSnapshot,
            _orangeSnapshot,
            CreatePropsSnapshots()
        );
    }

    /// <summary>
    /// Updates the 'last checkpoint' to the current game state, including held objects and portal positions.
    /// </summary>
    public void UpdateLastCheckpoint()
    {
        _playerHeldObjLast = _fps.GetHeldObject();
        UpdatePortalSnapshots();
        _lastCheckPoint = CreateCheckpointFromSnapshots();
    }

    /// <summary>
    /// Registers a new dynamic property to be tracked by the checkpoint system.
    /// </summary>
    /// <param name="obj">The GameObject to track.</param>
    public void RegisterDynamicProp(GameObject obj)
    {
        if (!_dynamicProps.Contains(obj))
        {
            _dynamicProps.Add(obj);
        }
    }

    /// <summary> Resets the entire level state to the initial checkpoint. </summary>
    public void ResetToInitialCheckpoint() => ApplyCheckpoint(false);

    /// <summary> Resets the entire level state to the last reached checkpoint. </summary>
    public void ResetToLastCheckpoint() => ApplyCheckpoint(true);

    /// <summary>
    /// Restores the game state from either the initial or last captured checkpoint.
    /// This includes positioning the player, portals, and props, and restoring held object states.
    /// </summary>
    /// <param name="isLastCheckpoint">Whether to apply the last reached checkpoint (true) or the initial one (false).</param>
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

    /// <summary>
    /// Resets the velocities of a Rigidbody attached to the given GameObject.
    /// </summary>
    /// <param name="obj">The GameObject containing the Rigidbody to reset.</param>
    private void ResetRigidbody(GameObject obj)
    {
        if (obj.TryGetComponent<Rigidbody>(out var rb))
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    /// <summary>
    /// Saves the current checkpoint state to a JSON file on disk.
    /// </summary>
    /// <param name="filename">The name of the file to save.</param>
    public void SaveCheckpointToDisk(string filename = "checkpoint.json")
    {
        string path = System.IO.Path.Combine(Application.persistentDataPath, filename);
        UpdatePortalSnapshots();
        CheckpointSerializer.Save(path, CreateCheckpointFromSnapshots());
    }

    /// <summary>
    /// Loads a checkpoint state from a JSON file on disk and applies it.
    /// </summary>
    /// <param name="filename">The name of the file to load.</param>
    public void LoadCheckpointFromDisk(string filename = "checkpoint.json")
    {
        string path = System.IO.Path.Combine(Application.persistentDataPath, filename);
        var serialized = CheckpointSerializer.Load(path);
        if (serialized == null) return;

        Dictionary<string, GameObject> objectMap = BuildObjectMap();

        if (!TryReconstructCheckpoint(serialized, objectMap, out CheckPoint reconstructed))
        {
            Debug.LogError("LoadCheckpointFromDisk: Failed to reconstruct checkpoint from disk!");
            return;
        }

        _lastCheckPoint = reconstructed;
        ApplyCheckpoint(true);
        Debug.Log($"Checkpoint loaded from {path}");
    }

    /// <summary>
    /// Builds a mapping of UniqueIDs to their respective GameObjects in the scene.
    /// </summary>
    /// <returns>A dictionary mapping string IDs to GameObjects.</returns>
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

    /// <summary>
    /// Attempts to reconstruct a runtime CheckPoint object from its serialized form using an object map.
    /// </summary>
    /// <param name="serialized">The serialized checkpoint data.</param>
    /// <param name="objectMap">A map of IDs to active GameObjects.</param>
    /// <param name="checkpoint">The output reconstructed CheckPoint.</param>
    /// <returns>True if reconstruction was successful, false otherwise.</returns>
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
