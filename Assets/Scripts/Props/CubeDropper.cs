using UnityEngine;
using System.Collections;

/// <summary>
/// Manages the spawning and dropping of Companion Cubes.
/// Handles the animation and sound effects for the dropper mechanism.
/// </summary>
public class CubeDropper : MonoBehaviour
{
    [Header("Configuration")]
    [Tooltip("The Companion Cube prefab to instantiate.")]
    [SerializeField] private GameObject companionCubePrefab;

    [Header("Audio")]
    [Tooltip("The SoundSource component used to play sounds.")]
    [SerializeField] private SoundSource soundSource;

    private CompanionCube currentCube;
    private CompanionCube nextCube;
    private Animator animator;
    private bool isGenerating = false;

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
        
        // Destroy the previous cube if it still exists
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
        
        // Position the cube inside the dropper
        nextCube.transform.localPosition = new Vector3(0, 0.75f, 0);
        nextCube.transform.localRotation = Quaternion.identity;
        
        // Disable physics and interaction until dropped
        nextCube.GetComponent<Rigidbody>().isKinematic = true;
        nextCube.CanPickup = false;
    }

    private void PlayOpenSound()
    {
        if (soundSource != null)
        {
            soundSource.PlayOneShot();
        }
    }

    private IEnumerator DropAndCloseSequence()
    {
        // Wait for the opening animation to complete
        yield return new WaitForSeconds(1f);

        currentCube = nextCube;
        nextCube = null;

        // Release the cube
        currentCube.transform.SetParent(null, true);
        currentCube.GetComponent<Rigidbody>().isKinematic = false;
        currentCube.SetCubeGenerator(this);
        currentCube.CanPickup = true;

        // Wait for the cube to clear the mechanism
        yield return new WaitForSeconds(0.5f);

        animator.SetBool("open", false);

        // Wait for the closing animation to complete
        yield return new WaitForSeconds(1f);

        PrepareNextCube();
        isGenerating = false;
    }
}
