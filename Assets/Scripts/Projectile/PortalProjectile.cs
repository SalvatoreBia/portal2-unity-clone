using UnityEngine;

/// <summary>
/// Handles the movement and collision of the portal projectile.
/// Triggers portal placement on valid surfaces or spawns a destruction effect on failure.
/// </summary>
public class PortalProjectile : MonoBehaviour
{
    private const float MAX_DISTANCE = 300f;
    private const float ROTATION_SPEED = 200f;

    public float Speed = 100f;
    public Material PortalMaterial;
    public string PortalColor;
    public PortalShooting PortalShooting;
    public LayerMask HitMask;

    private Vector3 _lastPosition;
    private float _distanceTraveled = 0f;

    private Vector3 _moveDirection;

    void Start()
    {
        _lastPosition = transform.position;
        _moveDirection = transform.forward; // Capture direction before we start spinning
    }

    void Update()
    {
        transform.Rotate(new Vector3(ROTATION_SPEED, ROTATION_SPEED, ROTATION_SPEED) * Time.deltaTime);

        float moveDistance = Speed * Time.deltaTime;
        Vector3 nextPosition = transform.position + _moveDirection * moveDistance;
        
        if (Physics.Linecast(_lastPosition, nextPosition, out RaycastHit hit, HitMask, QueryTriggerInteraction.Collide))
        {
            if (PortalShooting != null)
            {
                bool placementSuccess = PortalShooting.ProcessPortalHit(hit, PortalMaterial, PortalColor);

                if (!placementSuccess) 
                {
                    SpawnShatterEffect(hit.point, hit.normal);
                    return; 
                }
            }

            Destroy(gameObject);
            return;
        }

        transform.position = nextPosition;
        _distanceTraveled += moveDistance;
        _lastPosition = transform.position;

        if (_distanceTraveled > MAX_DISTANCE)
        {
            Destroy(gameObject);
        }
    }

    private void SpawnShatterEffect(Vector3 position, Vector3 normal)
    {
        GameObject shatterRoot = new GameObject("ProjectileDestructionEffect");
        shatterRoot.transform.position = position;
        
        ProjectileDestructionEffect destructionLogic = shatterRoot.AddComponent<ProjectileDestructionEffect>();
        destructionLogic.Initialize(normal, PortalMaterial);
        
        Destroy(gameObject);
    }
}
