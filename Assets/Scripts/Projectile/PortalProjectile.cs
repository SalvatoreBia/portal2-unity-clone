using UnityEngine;

/// <summary>
/// Handles the movement and collision of the portal projectile.
/// Triggers portal placement on valid surfaces or spawns a destruction effect on failure.
/// </summary>
public class PortalProjectile : MonoBehaviour
{
    /// <summary>
    /// The movement speed of the projectile.
    /// </summary>
    public float Speed = 100f;

    /// <summary>
    /// The material associated with the portal this projectile will create.
    /// </summary>
    public Material PortalMaterial;

    /// <summary>
    /// The color identifier of the portal (e.g., "Blue" or "Orange").
    /// </summary>
    public string PortalColor;

    /// <summary>
    /// Reference to the shooting script that spawned this projectile.
    /// </summary>
    public PortalShooting PortalShooting;

    /// <summary>
    /// The layers that the projectile can collide with.
    /// </summary>
    public LayerMask HitMask;

    /// <summary>
    /// The position of the projectile in the previous frame.
    /// </summary>
    private Vector3 _lastPosition;

    /// <summary>
    /// The total distance this projectile has traveled since being spawned.
    /// </summary>
    private float _distanceTraveled = 0f;

    /// <summary>
    /// The maximum distance the projectile can travel before being destroyed.
    /// </summary>
    private const float MAX_DISTANCE = 300f;

    /// <summary>
    /// The cached direction of movement.
    /// </summary>
    private Vector3 _moveDirection;

    /// <summary>
    /// Initializes the projectile's position and movement direction.
    /// </summary>
    void Start()
    {
        _lastPosition = transform.position;
        _moveDirection = transform.forward;
    }

    /// <summary>
    /// Updates the projectile's rotation and performs linecasting to detect collisions.
    /// Handles portal placement or destruction upon impact.
    /// </summary>
    void Update()
    {
        transform.Rotate(new Vector3(200f, 200f, 200f) * Time.deltaTime);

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

    /// <summary>
    /// Spawns a visual effect representing the projectile shattering upon failing to place a portal.
    /// </summary>
    /// <param name="position">The world position where the impact occurred.</param>
    /// <param name="normal">The surface normal at the point of impact.</param>
    private void SpawnShatterEffect(Vector3 position, Vector3 normal)
    {
        GameObject shatterRoot = new GameObject("ProjectileDestructionEffect");
        shatterRoot.transform.position = position;
        
        ProjectileDestructionEffect destructionLogic = shatterRoot.AddComponent<ProjectileDestructionEffect>();
        destructionLogic.Initialize(normal, PortalMaterial);
        
        Destroy(gameObject);
    }
}
