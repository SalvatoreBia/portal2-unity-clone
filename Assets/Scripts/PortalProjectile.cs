using UnityEngine;

public class PortalProjectile : MonoBehaviour
{
    public float Speed = 100f;
    public Material PortalMaterial;
    public string PortalColor;
    public PortalShooting PortalShooting;
    public LayerMask HitMask;

    private Vector3 _lastPosition;
    private float _distanceTraveled = 0f;
    private const float MAX_DISTANCE = 300f; 

    private Vector3 _moveDirection;

    void Start()
    {
        _lastPosition = transform.position;
        _moveDirection = transform.forward; // Capture direction before we start spinning
    }

    void Update()
    {
        // Rotation effect (Visual only)
        transform.Rotate(new Vector3(200f, 200f, 200f) * Time.deltaTime);

        float moveDistance = Speed * Time.deltaTime;
        
        // Move along the captured direction, ignoring the object's current rotation
        Vector3 nextPosition = transform.position + _moveDirection * moveDistance;
        
        // Raycast from last position to next position to detect hits
        if (Physics.Linecast(_lastPosition, nextPosition, out RaycastHit hit, HitMask, QueryTriggerInteraction.Collide))
        {
            if (PortalShooting != null)
            {
                bool placementSuccess = PortalShooting.ProcessPortalHit(hit, PortalMaterial, PortalColor);

                // MODIFICA QUI:
                // Se il piazzamento NON ha successo (placementSuccess == false), ALLORA fai l'effetto shatter.
                // Se ha successo, il portale appare e non vogliamo l'esplosione.
                if (!placementSuccess) 
                {
                    SpawnShatterEffect(hit.point, hit.normal);
                }
            }

            // Destroy projectile on impact regardless of surface validity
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
        int cubeCount = Random.Range(5, 15);
        float scatterForce = 0.5f; 
        
        // Find ALL dynamic colliders to ignore
        System.Collections.Generic.List<Collider> collidersToIgnore = new System.Collections.Generic.List<Collider>();

        // 1. Player
        if (PortalShooting != null)
        {
            Rigidbody playerRb = PortalShooting.GetComponentInParent<Rigidbody>();
            Transform playerRoot = playerRb ? playerRb.transform : PortalShooting.transform.root;
            collidersToIgnore.AddRange(playerRoot.GetComponentsInChildren<Collider>());
        }

        // 2. All other Rigidbodies in scene (Prevent pushing movable objects)
        Rigidbody[] allRbs = FindObjectsByType<Rigidbody>(FindObjectsSortMode.None);
        foreach(Rigidbody rb in allRbs)
        {
            // We ignore all rigidbodies. The fragments should only bounce on Static World geometry (Colliders without Rigidbody).
            if (rb != null)
            {
                 collidersToIgnore.AddRange(rb.GetComponentsInChildren<Collider>());
            }
        }
        
        // 3. CharacterControllers (if any other than player)
        CharacterController[] ccs = FindObjectsByType<CharacterController>(FindObjectsSortMode.None);
        foreach(CharacterController cc in ccs)
        {
            collidersToIgnore.Add(cc);
        }

        for (int i = 0; i < cubeCount; i++)
        {
            GameObject fragment = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fragment.transform.localScale = new Vector3(0.05f, 0.05f, 0.05f);
            
            // Spawn very close to impact point
            fragment.transform.position = position + (normal * 0.05f) + Random.insideUnitSphere * 0.02f;
            
            // Assign material
            Renderer rend = fragment.GetComponent<Renderer>();
            if (rend != null && PortalMaterial != null)
            {
                rend.material = PortalMaterial;
            }

            // Add physics
            Rigidbody rb = fragment.AddComponent<Rigidbody>();
            rb.mass = 0.1f;

            // Ignore collision with all dynamic objects
            Collider fragmentCollider = fragment.GetComponent<Collider>();
            if (fragmentCollider != null)
            {
                foreach (Collider col in collidersToIgnore)
                {
                    if (col != null && col.enabled && col.gameObject != fragment)
                    {
                        Physics.IgnoreCollision(fragmentCollider, col, true);
                    }
                }
            }
            
            // Minimal force away from wall
            Vector3 bounceDir = normal * 0.2f + Random.insideUnitSphere * 0.1f;
            
            rb.AddForce(bounceDir.normalized * scatterForce, ForceMode.Impulse);

            // Cleanup with shrinking effect
            fragment.AddComponent<ShrinkAndDestroy>();
        }
    }
}
