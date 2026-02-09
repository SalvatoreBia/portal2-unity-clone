using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Controls the emission and behavior of a laser beam.
/// Handles laser rendering, collision detection with portals, reflection cubes, and laser catchers.
/// Use this script in conjunction with a LineRenderer component.
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public class LaserEmitter : MonoBehaviour
{
    /// <summary>
    /// The LineRenderer component used for the primary laser segment.
    /// </summary>
    private LineRenderer _laser;

    /// <summary>
    /// A list of LineRenderer components used for laser replicas (reflections, portal passages).
    /// </summary>
    private List<LineRenderer> _replicas;

    /// <summary>
    /// The current index in the replicas pool.
    /// </summary>
    private int _replicaIdx;

    /// <summary>
    /// Whether the laser is currently active and emitting.
    /// </summary>
    [Header("Laser Parameters")]
    [Tooltip("Whether the laser is currently active and emitting.")]
    [SerializeField] private bool       _isActive = true;

    /// <summary>
    /// If true, this emitter acts as a reflector (e.g., a redirection cube) rather than a source.
    /// </summary>
    [Tooltip("If true, this emitter acts as a reflector (e.g., a redirection cube) rather than a source.")]
    [SerializeField] private bool       _canReflect = false;

    /// <summary>
    /// The origin point from which the laser is emitted.
    /// </summary>
    [Tooltip("The origin point from which the laser is emitted.")]
    [SerializeField] private GameObject _origin;

    /// <summary>
    /// Layers that the laser can hit and interact with.
    /// </summary>
    [Tooltip("Layers that the laser can hit and interact with.")]
    [SerializeField] private LayerMask  _hitMask = ~0;

    /// <summary>
    /// Maximum distance the laser travels if it doesn't hit anything.
    /// </summary>
    [Tooltip("Maximum distance the laser travels if it doesn't hit anything.")]
    [SerializeField] private float      _laserFallbackDistance = 150f;

    /// <summary>
    /// Maximum number of laser segments (reflections/portal passages) allowed.
    /// </summary>
    [Tooltip("Maximum number of laser segments (reflections/portal passages) allowed.")]
    [SerializeField] private int        _maxReplica = 10;

    /// <summary>
    /// Color of the laser beam.
    /// </summary>
    [Header("Laser Style")]
    [Tooltip("Color of the laser beam.")]
    [SerializeField] private Color laserColor;

    /// <summary>
    /// Width of the laser beam.
    /// </summary>
    [Tooltip("Width of the laser beam.")]
    [SerializeField] private float laserWidth;

    /// <summary>
    /// The last redirection cube that was activated by this laser.
    /// </summary>
    private LaserEmitter _lastActivatedCube;

    /// <summary>
    /// The last laser catcher that was activated by this laser.
    /// </summary>
    private LaserCatcher _lastActivatedCatcher;

    /// <summary>
    /// The redirection cube hit by the laser in the current frame.
    /// </summary>
    private LaserEmitter _hitCubeThisFrame;

    /// <summary>
    /// The laser catcher hit by the laser in the current frame.
    /// </summary>
    private LaserCatcher _hitCatcherThisFrame;

    /// <summary>
    /// Initializes the laser emitter, line renderer, and replica pool.
    /// </summary>
    private void Start()
    {
        if (_origin == null) return;
        _laser = GetComponent<LineRenderer>();
        LaserStyleInitialization(_laser);

        _replicas = new List<LineRenderer>();
        InitializeLaserReplicas(_replicas);

        _lastActivatedCatcher = null;
    }

    /// <summary>
    /// Updates the laser emission every frame in LateUpdate to ensure it accounts for object movements.
    /// </summary>
    private void LateUpdate()
    {
        if (_isActive)
        {
            ShootLaser();
        }
        else
        {
            _laser.positionCount = 0;
            ResetReplicas();
        }
    }

    /// <summary>
    /// Sets the active state of the laser emitter.
    /// </summary>
    /// <param name="b">True to activate the laser, false to deactivate.</param>
    public void SetActive(bool b)
    {
        _isActive = b;
    }

    /// <summary>
    /// Core logic for shooting the laser. Resets state, calculates raycast, and handles interactions.
    /// </summary>
    private void ShootLaser()
    {
        _hitCatcherThisFrame = null;
        _hitCubeThisFrame = null;

        ResetReplicas();

        _laser.positionCount = 2;
        _laser.SetPosition(0, _origin.transform.position);

        ProcessLaserRaycast(_laser, _origin.transform.position, _origin.transform.forward);

        if (_lastActivatedCatcher != _hitCatcherThisFrame)
        {
            if (_lastActivatedCatcher != null) _lastActivatedCatcher.SetActive(false);
            _lastActivatedCatcher = _hitCatcherThisFrame;
        }

        if (_lastActivatedCatcher != null)
        {
            _lastActivatedCatcher.SetActive(true);
        }

        if (_lastActivatedCube != _hitCubeThisFrame)
        {
            if (_lastActivatedCube != null) _lastActivatedCube.SetActive(false);
            _lastActivatedCube = _hitCubeThisFrame;
            if (_lastActivatedCube != null) _lastActivatedCube.SetActive(true);
        }
    }

    /// <summary>
    /// Casts a ray for the laser segment and handles what it hits (Portals, Cubes, Catchers, or Walls).
    /// </summary>
    /// <param name="laser">The LineRenderer to update for this segment.</param>
    /// <param name="origin">Start point of the ray.</param>
    /// <param name="direction">Direction of the ray.</param>
    private void ProcessLaserRaycast(LineRenderer laser, Vector3 origin, Vector3 direction)
    {
        if (Physics.Raycast(origin, direction, out RaycastHit hit, Mathf.Infinity, _hitMask, QueryTriggerInteraction.Collide))
        {
            laser.SetPosition(1, hit.point);

            GameObject hitObject = hit.transform.gameObject;
            if (hitObject.CompareTag("PortalSurface"))
            {
                HandlePortalHit(hitObject, hit, direction);
            }
            else if (hitObject.TryGetComponent(out LaserEmitter emitter) && emitter.CanReflect())
            {
                HandleLaserCubeHit(emitter);
            }
            else if (hitObject.TryGetComponent(out LaserCatcher catcher))
            {
                HandleCatcherHit(hitObject, catcher, hit);
            }
        }
        else
        {
            Vector3 endPosition = origin + (direction * _laserFallbackDistance);
            laser.SetPosition(1, endPosition);
        }
    }

    /// <summary>
    /// Handles logic when the laser hits a portal surface, attempting to teleport the beam.
    /// </summary>
    /// <param name="hitObject">The portal surface object.</param>
    /// <param name="hit">The RaycastHit information.</param>
    /// <param name="direction">The incoming laser direction.</param>
    private void HandlePortalHit(GameObject hitObject, RaycastHit hit, Vector3 direction)
    {
        PortalLogic hitPortalLogic = hitObject.GetComponentInParent<PortalLogic>();
        if (hitPortalLogic == null)
        {
            hitPortalLogic = hitObject.GetComponentInChildren<PortalLogic>();
        }

        if (hitPortalLogic == null)
        {
            PortalTeleport portalTeleport = hitObject.GetComponentInParent<PortalTeleport>();
            if (portalTeleport == null)
            {
                portalTeleport = hitObject.GetComponentInChildren<PortalTeleport>();
            }

            if (portalTeleport != null)
            {
                hitPortalLogic = portalTeleport.GetPortalLogic();
            }
        }

        if (hitPortalLogic == null) return;

        GameObject bp = Managers.Portal.GetPortal("blue");
        GameObject op = Managers.Portal.GetPortal("orange");

        if (bp == null || op == null) return;

        GameObject hitPortalRoot = hitPortalLogic.gameObject;
        GameObject src = bp == hitPortalRoot ? bp : op;
        GameObject dest = bp != hitPortalRoot ? bp : op;

        ShootReplicasRecursively(hit, src, dest, direction);
    }

    /// <summary>
    /// Handles logic when the laser hits a redirection cube (another LaserEmitter).
    /// </summary>
    /// <param name="emitter">The LaserEmitter on the redirection cube.</param>
    private void HandleLaserCubeHit(LaserEmitter emitter)
    {
        _hitCubeThisFrame = emitter;
        
        if (emitter._origin != null && _replicaIdx < _maxReplica)
        {
            Vector3 emissionPoint = emitter._origin.transform.position;
            Vector3 emissionDirection = emitter._origin.transform.forward;
            
            LineRenderer replica = GetNthReplicaAndIncrementCounter();
            replica.enabled = true;
            replica.useWorldSpace = true;
            replica.positionCount = 2;
            replica.SetPosition(0, emissionPoint);
            
            ProcessLaserRaycast(replica, emissionPoint, emissionDirection);
        }
    }

    /// <summary>
    /// Handles logic when the laser hits a LaserCatcher.
    /// </summary>
    /// <param name="hitObject">The laser catcher object.</param>
    /// <param name="catcher">The LaserCatcher component.</param>
    /// <param name="hit">The RaycastHit information.</param>
    private void HandleCatcherHit(GameObject hitObject, LaserCatcher catcher, RaycastHit hit)
    {
        Collider col = hitObject.GetComponent<BoxCollider>();
        if (col != null)
        {
            Vector3 catcherCenter = col.bounds.center;
            
            bool isWithinRadius = Mathf.Abs(hit.point.x - catcherCenter.x) <= catcher.CatchRadius 
                            && Mathf.Abs(hit.point.y - catcherCenter.y) <= catcher.CatchRadius;
            
            if (isWithinRadius)
            {
                _hitCatcherThisFrame = catcher;
            }
        }
        else
        {
             _hitCatcherThisFrame = catcher;
        }
    }

    /// <summary>
    /// Recursively shoots laser replicas through portals.
    /// </summary>
    /// <param name="rayHit">The RaycastHit at the portal entrance.</param>
    /// <param name="srcPortal">The entry portal.</param>
    /// <param name="destPortal">The exit portal.</param>
    /// <param name="incomingLaserDirection">The incoming laser direction.</param>
    private void ShootReplicasRecursively(RaycastHit rayHit, GameObject srcPortal, GameObject destPortal, Vector3 incomingLaserDirection)
    {
        if (_replicaIdx >= _maxReplica) return;

        Vector3 entryPoint = srcPortal.transform.InverseTransformPoint(rayHit.point);
        entryPoint.x = -entryPoint.x;
        entryPoint.z = -entryPoint.z;
        Vector3 exitPoint  = destPortal.transform.TransformPoint(entryPoint);

        Vector3 localDirection = srcPortal.transform.InverseTransformDirection(incomingLaserDirection);
        Vector3 exitDirection  = destPortal.transform.TransformDirection(localDirection);
        Vector3 finalDirection = Quaternion.AngleAxis(180, destPortal.transform.up) * exitDirection;

        Vector3 safeExitPoint = exitPoint + finalDirection * 0.01f; 

        LineRenderer curr = GetNthReplicaAndIncrementCounter();
        curr.enabled = true;
        curr.useWorldSpace = true;

        curr.positionCount = 2;
        curr.SetPosition(0, exitPoint);

        ProcessLaserRaycast(curr, safeExitPoint, finalDirection);
    }

    /// <summary>
    /// Applies visual style (color, width, material) to a LineRenderer.
    /// </summary>
    /// <param name="laser">The LineRenderer to style.</param>
    private void LaserStyleInitialization(LineRenderer laser)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            Material mat = new Material(shader);
            mat.color = laserColor;
            laser.material = mat;
        }

        laser.startColor = laserColor;
        laser.endColor   = laserColor;

        laser.startWidth = laserWidth;
        laser.endWidth   = laserWidth;
    }

    /// <summary>
    /// Pre-instantiates a pool of LineRenderer GameObjects to be used as laser segments.
    /// </summary>
    /// <param name="lasers">The list of replicas to initialize.</param>
    private void InitializeLaserReplicas(List<LineRenderer> lasers)
    {
        _replicaIdx = 0;

        for (int i = 0; i < _maxReplica; i++)
        {
            GameObject orig = new($"LaserReplica_{i}");
            orig.transform.SetParent(transform);
            
            LineRenderer curr = orig.AddComponent<LineRenderer>();
            LaserStyleInitialization(curr);
            curr.enabled = false;
            lasers.Add(curr);
        }
    }

    /// <summary>
    /// Resets all laser replicas to be invisible and resets the pool index.
    /// </summary>
    private void ResetReplicas()
    {
        _replicaIdx = 0;
        if (_replicas != null)
        {
            foreach (var r in _replicas)
            {
                r.enabled = false;
            }
        }
    }
    
    /// <summary>
    /// Gets the next available LineRenderer from the pool and increments the counter.
    /// </summary>
    /// <returns>The LineRenderer to use, or null if the pool is exhausted.</returns>
    private LineRenderer GetNthReplicaAndIncrementCounter()
    {
        if (_replicaIdx < _replicas.Count)
        {
            LineRenderer ret = _replicas[_replicaIdx];
            _replicaIdx++;
            return ret;
        }
        return null;
    }

    /// <summary>
    /// Checks if this emitter is configured to reflect lasers (like a redirection cube).
    /// </summary>
    /// <returns>True if it can reflect, false otherwise.</returns>
    public bool CanReflect()
    {
        return _canReflect;
    }
}