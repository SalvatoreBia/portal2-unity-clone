using UnityEngine;

/// <summary>
/// Handles the Emancipation Grill which destroys portals and unauthorized objects passing through it.
/// </summary>
[RequireComponent(typeof(Collider))]
public class EmancipationGrill : MonoBehaviour
{
    /// <summary>
    /// Whether the grill is active when the scene starts.
    /// </summary>
    [Header("Initial Settings")]
    [SerializeField] private bool enabledAtStart = true;

    /// <summary>
    /// The sound effect to play when the player passes through the grill.
    /// </summary>
    [Header("Audio & Effects")]
    [SerializeField] private AudioClip playerPassSound;

    /// <summary>
    /// The sound effect to play when an object is vaporized by the grill.
    /// </summary>
    [SerializeField] private AudioClip objectVaporizeSound;

    /// <summary>
    /// Initializes the grill state based on the initial settings.
    /// </summary>
    void Start()
    {
        if (enabledAtStart) Enable();
        else Disable();
    }

    /// <summary>
    /// Handles objects entering the grill's trigger.
    /// Destroys portals if the player enters, or vaporizes other objects.
    /// </summary>
    /// <param name="other">The collider entering the trigger.</param>
    void OnTriggerEnter(Collider other)
    {
        Vector3 contactPoint = other.ClosestPoint(transform.position);

        // Check if this is the player by looking at the object itself and its hierarchy
        bool isPlayer = other.CompareTag("Player") 
                        || other.GetComponentInChildren<PortalShooting>() != null
                        || other.GetComponentInParent<PortalShooting>() != null
                        || other.GetComponent<CharacterController>() != null
                        || other.GetComponentInParent<CharacterController>() != null;

        if (isPlayer)
        {
            if (playerPassSound != null)
            {
                PlaySoundAtPoint(playerPassSound, contactPoint);
            }

            // Find PortalShooting component in the hierarchy to destroy portals
            PortalShooting ps = other.GetComponentInChildren<PortalShooting>();
            if (ps == null)
            {
                ps = other.GetComponentInParent<PortalShooting>();
            }
            
            if (ps != null)
            {
                ps.DestroyPortals();
            }
        }
        else
        {
            if (objectVaporizeSound != null)
            {
                PlaySoundAtPoint(objectVaporizeSound, contactPoint);
            }

            CreateVaporizationEffect(contactPoint);

            Destroy(other.gameObject);
        }
    }

    /// <summary>
    /// Plays an AudioClip at a specific position using the SoundSource system.
    /// Creates a temporary GameObject that destroys itself after the clip finishes.
    /// </summary>
    /// <param name="clip">The audio clip to play.</param>
    /// <param name="position">The position to play the sound at.</param>
    private void PlaySoundAtPoint(AudioClip clip, Vector3 position)
    {
        GameObject tempAudio = new GameObject("TempAudio");
        tempAudio.transform.position = position;

        AudioSource audioSource = tempAudio.AddComponent<AudioSource>();
        SoundSource soundSource = tempAudio.AddComponent<SoundSource>();

        audioSource.spatialBlend = 1.0f;
        audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
        audioSource.minDistance = 1.0f;
        audioSource.maxDistance = 500.0f;

        soundSource.IsActive = true;
        
        soundSource.PlayOneShot(clip);

        Destroy(tempAudio, clip.length);
    }

    /// <summary>
    /// Creates a procedural particle effect at the specified position.
    /// </summary>
    /// <param name="position">The position where the effect will be created.</param>
    private void CreateVaporizationEffect(Vector3 position)
    {
        GameObject effectObj = new GameObject("VaporizationEffect");
        effectObj.transform.position = position;

        ParticleSystem ps = effectObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 0.5f;
        main.startSpeed = 5f;
        main.startSize = 0.2f;
        main.startColor = Color.cyan;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.enabled = true;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0.0f, 20) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.5f;

        Destroy(effectObj, 1.0f);
    }

    /// <summary>
    /// Enables the Emancipation Grill (renderers and colliders).
    /// </summary>
    public void Enable()
    {
        foreach(var r in GetComponentsInChildren<Renderer>()) r.enabled = true;
        foreach(var c in GetComponentsInChildren<Collider>()) c.enabled = true;
    }

    /// <summary>
    /// Disables the Emancipation Grill (renderers and colliders).
    /// </summary>
    public void Disable()
    {
        foreach(var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        foreach(var c in GetComponentsInChildren<Collider>()) c.enabled = false;
    }
}