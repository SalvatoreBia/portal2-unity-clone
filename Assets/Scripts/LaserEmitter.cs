using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class LaserEmitter : MonoBehaviour
{
    private PortalShooting _ps;
    
    private LineRenderer _laser;

    private List<LineRenderer> _replicas;
    private int _replicaIdx;

    [Header("Player")]
    [SerializeField] private GameObject _player;

    [Header("Laser Parameters")]
    [SerializeField] private bool       _isActive = true;
    [SerializeField] private GameObject _origin;
    [SerializeField] private LayerMask  _hitMask = ~0;
    [SerializeField] private float      _laserFallbackDistance = 150f;
    [SerializeField] private int        _maxReplica = 10;

    [Header("Laser Style")]
    [SerializeField] private Color laserColor;
    [SerializeField] private float laserWidth;

    private LaserEmitter _lastActivatedCube;


    void Start()
    {
        if (_origin == null) return;

        _ps = _player.GetComponent<PortalShooting>();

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

        Vector3 safeExitPoint = exitPoint + (finalDirection * 0.05f);

        LineRenderer curr = getNthReplicaAndIncrementCounter();
        curr.enabled = true;
        curr.useWorldSpace = true;

        curr.positionCount = 2;
        curr.SetPosition(0, exitPoint);

        ProcessLaserRaycast(curr, safeExitPoint, finalDirection);
    }

    private void ProcessLaserRaycast(LineRenderer laser, Vector3 origin, Vector3 direction)
    {
        if (Physics.Raycast(origin, direction, out RaycastHit hit, Mathf.Infinity, _hitMask, QueryTriggerInteraction.Collide))
        {
            laser.SetPosition(1, hit.point);

            GameObject hitObject = hit.transform.gameObject;
            if (hitObject.CompareTag("PortalSurface"))
            {
                hitObject = hitObject.transform.parent.gameObject;

                GameObject bp = _ps.GetPortal("blue");
                GameObject op = _ps.GetPortal("orange");

                if (bp != null && op != null)
                {
                    GameObject src  = bp == hitObject ? bp : op;
                    GameObject dest = bp != hitObject ? bp : op;

                    ShootReplicasRecursively(hit, src, dest, direction);
                }
            }
            else if (hitObject.TryGetComponent(out LaserEmitter emitter))
            {
                if (_lastActivatedCube != null && _lastActivatedCube != emitter)
                {
                    _lastActivatedCube.SetActive(false);
                }
                _lastActivatedCube = emitter;
                emitter.SetActive(true);
                return;
            }
        }
        else
        {
            Vector3 endPosition = origin + (direction * _laserFallbackDistance);
            laser.SetPosition(1, endPosition);
        }

        if (_lastActivatedCube != null)
        {
            _lastActivatedCube.SetActive(false);
            _lastActivatedCube = null;
        }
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
}