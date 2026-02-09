using UnityEngine;
using System.Collections;

/// <summary>
/// Manages the spawning and dropping of Companion Cubes.
/// Handles the animation and sound effects for the dropper mechanism.
/// </summary>
public class CubeDropper : MonoBehaviour
{
    /// <summary>
    /// The Companion Cube prefab to instantiate.
    /// </summary>
    [Header("Configuration")]
    [Tooltip("The Companion Cube prefab to instantiate.")]
    [SerializeField] private GameObject companionCubePrefab;

    /// <summary>
    /// The SoundSource component used to play sounds.
    /// </summary>
    [Header("Audio")]
    [Tooltip("The SoundSource component used to play sounds.")]
    [SerializeField] private SoundSource soundSource;

    /// <summary>
    /// The currently active CompanionCube instance in the world.
    /// </summary>
    private CompanionCube currentCube;

    /// <summary>
    /// The next CompanionCube instance being prepared inside the dropper.
    /// </summary>
    private CompanionCube nextCube;

    /// <summary>
    /// The Animator component for the dropper mechanism.
    /// </summary>
    private Animator animator;

    /// <summary>
    /// Flag indicating if the dropper is currently in the process of generating a cube.
    /// </summary>
    private bool isGenerating = false;

    /// <summary>
    /// Initializes the component by getting the animator and preparing the first cube.
    /// </summary>
    private void Start()
    {
        animator = GetComponent<Animator>();
        PrepareNextCube();
    }

    /// <summary>
    /// Initiates the cube generation process.
    /// Opens the dropper, plays a sound, and drops the pre-instantiated cube.
    /// </summary>
    public void GenerateCube()
    {
        if (isGenerating || nextCube == null) return;
        
        isGenerating = true;
        
        if (currentCube != null)
        {
            Destroy(currentCube.gameObject);
        }

        PlayOpenSound();
        animator.SetBool("open", true);
        StartCoroutine(DropAndCloseSequence());
    }

    /// <summary>
    /// Updates the reference to the currently active cube.
    /// This is typically called when the cube is destroyed or reset.
    /// </summary>
    /// <param name="cube">The new CompanionCube instance.</param>
    public void UpdateCubeReference(CompanionCube cube)
    {
        currentCube = cube;
    }

    /// <summary>
    /// Instantiates and prepares the next cube inside the dropper.
    /// </summary>
    private void PrepareNextCube()
    {
        if (nextCube != null)
        {
            Destroy(nextCube.gameObject);
        }

        GameObject instance = Instantiate(companionCubePrefab, transform);
        nextCube = instance.GetComponent<CompanionCube>();
        
        nextCube.transform.localPosition = new Vector3(0, 0.75f, 0);
        nextCube.transform.localRotation = Quaternion.identity;
        
        nextCube.GetComponent<Rigidbody>().isKinematic = true;
        nextCube.CanPickup = false;
    }

    /// <summary>
    /// Plays the sound effect for opening the dropper mechanism.
    /// </summary>
    private void PlayOpenSound()
    {
        if (soundSource != null)
        {
            soundSource.PlayOneShot();
        }
    }

    /// <summary>
    /// Coroutine that handles the sequence of dropping the cube and closing the dropper.
    /// </summary>
    /// <returns>An IEnumerator for the coroutine.</returns>
    private IEnumerator DropAndCloseSequence()
    {
        yield return new WaitForSeconds(1f);

        currentCube = nextCube;
        nextCube = null;

        currentCube.transform.SetParent(null, true);
        currentCube.GetComponent<Rigidbody>().isKinematic = false;
        currentCube.SetCubeGenerator(this);
        currentCube.CanPickup = true;

        yield return new WaitForSeconds(0.5f);

        animator.SetBool("open", false);

        yield return new WaitForSeconds(1f);

        PrepareNextCube();
        isGenerating = false;
    }
}
