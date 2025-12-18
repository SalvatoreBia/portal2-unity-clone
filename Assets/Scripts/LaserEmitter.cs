using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class LaserEmitter : MonoBehaviour
{
    private LineRenderer _laser;

    private List<LineRenderer> _replicas;
    private int _replicaIdx;

    [Header("Laser Parameters")]
    [SerializeField] private bool       _isActive = true;
    [SerializeField] private bool       _canReflect = false;
    [SerializeField] private GameObject _origin;
    [SerializeField] private LayerMask  _hitMask = ~0;
    [SerializeField] private float      _laserFallbackDistance = 150f;
    [SerializeField] private int        _maxReplica = 10;

    [Header("Laser Style")]
    [SerializeField] private Color laserColor;
    [SerializeField] private float laserWidth;

    private LaserEmitter _lastActivatedCube;
    private LaserCatcher _lastActivatedCatcher;


    void Start()
    {
        if (_origin == null) return;
        GameObject player = Managers.Player.GetPlayer();

        _laser = GetComponent<LineRenderer>();
        LaserStyleInitialization(_laser);

        _replicas = new List<LineRenderer>();
        InitializeLaserReplicas(_replicas);
    }

    void LateUpdate()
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

    public void SetActive(bool b)
    {
        _isActive = b;
    }

    private void ShootLaser()
    {
        ResetReplicas();

        _laser.positionCount = 2;
        _laser.SetPosition(0, _origin.transform.position);

        ProcessLaserRaycast(_laser, _origin.transform.position, _origin.transform.forward);
    }

    private void ProcessLaserRaycast(LineRenderer laser, Vector3 origin, Vector3 direction)
    {
        LaserEmitter hitCube = null;
        LaserCatcher hitCatcher = null;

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
                hitCube = emitter;
                HandleLaserCubeHit(emitter);
            }
            else if (hitObject.TryGetComponent(out LaserCatcher catcher))
            {
                hitCatcher = catcher;
                HandleCatcherHit(hitObject, catcher, hit);
            }
        }
        else
        {
            Vector3 endPosition = origin + (direction * _laserFallbackDistance);
            laser.SetPosition(1, endPosition);
        }

        // Only reset if we're no longer hitting the same object
        if (_lastActivatedCube != null && _lastActivatedCube != hitCube)
            ResetLastCubeReference();
        if (_lastActivatedCatcher != null && _lastActivatedCatcher != hitCatcher)
            ResetLastCatcherReference();
    }

    private void HandlePortalHit(GameObject hitObject, RaycastHit hit, Vector3 direction)
    {
        hitObject = hitObject.transform.parent.gameObject;

        GameObject bp = Managers.Portal.GetPortal("blue");
        GameObject op = Managers.Portal.GetPortal("orange");

        if (bp != null && op != null)
        {
            GameObject src  = bp == hitObject ? bp : op;
            GameObject dest = bp != hitObject ? bp : op;

            ShootReplicasRecursively(hit, src, dest, direction);
        }
    }

    private void HandleLaserCubeHit(LaserEmitter emitter)
    {
        if (_lastActivatedCube != null && _lastActivatedCube != emitter)
        {
            _lastActivatedCube.SetActive(false);
        }
        _lastActivatedCube = emitter;
        
        // Genera il laser riflesso a partire dall'emission point del cubo
        if (emitter._origin != null && _replicaIdx < _maxReplica)
        {
            Vector3 emissionPoint = emitter._origin.transform.position;
            Vector3 emissionDirection = emitter._origin.transform.forward;
            
            LineRenderer replica = getNthReplicaAndIncrementCounter();
            replica.enabled = true;
            replica.useWorldSpace = true;
            replica.positionCount = 2;
            replica.SetPosition(0, emissionPoint);
            
            ProcessLaserRaycast(replica, emissionPoint, emissionDirection);
        }
    }

    private void HandleCatcherHit(GameObject hitObject, LaserCatcher catcher, RaycastHit hit)
    {
        if (_lastActivatedCatcher != null && _lastActivatedCatcher != catcher)
        {
            catcher.SetActive(false);
        }
        Collider col = hitObject.GetComponent<BoxCollider>();
        Vector3 catcherCenter = col.bounds.center;
        
        bool isWithinRadius = Mathf.Abs(hit.point.x - catcherCenter.x) <= catcher.CatchRadius 
                           && Mathf.Abs(hit.point.y - catcherCenter.y) <= catcher.CatchRadius;
        
        if (isWithinRadius)
        {
            _lastActivatedCatcher = catcher;
            catcher.SetActive(true);
        }
    }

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

        Vector3 safeExitPoint = exitPoint + finalDirection;

        LineRenderer curr = getNthReplicaAndIncrementCounter();
        curr.enabled = true;
        curr.useWorldSpace = true;

        curr.positionCount = 2;
        curr.SetPosition(0, exitPoint);

        ProcessLaserRaycast(curr, safeExitPoint, finalDirection);
    }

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

    private void ResetReplicas()
    {
        _replicaIdx = 0;
        foreach (var r in _replicas)
        {
            r.enabled = false;
        }
    }
    
    private LineRenderer getNthReplicaAndIncrementCounter()
    {
        LineRenderer ret = _replicas[_replicaIdx];
        _replicaIdx++;

        return ret;
    }

    private void ResetLastCubeReference()
    {
        _lastActivatedCube.SetActive(false);
        _lastActivatedCube = null;
    }

    private void ResetLastCatcherReference()
    {
        _lastActivatedCatcher.SetActive(false);
        _lastActivatedCatcher = null;
    }

    public bool CanReflect()
    {
        return _canReflect;
    }
}