using Unity.VisualScripting;
using UnityEngine;
using System.Collections;

public class CubeDropper : MonoBehaviour
{
    [Header("Generator")]
    // The companionCube prefab to instantiate
    [SerializeField] private GameObject companionCubePrefab;
    private CompanionCube companionCube;
    private CompanionCube nextCompanionCube;
    private Animator animator;
    private bool isGenerating = false;

    // <summary>
    // Generates a cube instance from the specified prefab at the generator's position and rotation.
    // </summary>
    public void Start()
    {
        GenerateCubeAtGenerator();
        animator = GetComponent<Animator>();
    }

    private void GenerateCubeAtGenerator()
    {
        if (nextCompanionCube != null)
        {
            Destroy(nextCompanionCube.gameObject);
        }

        // Instantiate the cube as a child of this generator so it follows the generator
        var instance = Instantiate(companionCubePrefab, transform);
        nextCompanionCube = instance.GetComponent<CompanionCube>();
        // place it relative to the generator
        nextCompanionCube.transform.localPosition = new Vector3(0, 0.75f, 0);
        nextCompanionCube.transform.localRotation = Quaternion.identity;
        nextCompanionCube.GetComponent<Rigidbody>().isKinematic = true;
        nextCompanionCube.CanPickup = false;
    }


    public void GenerateCube()
    {
        if (isGenerating || nextCompanionCube == null) return;
        isGenerating = true;
        
        if (companionCube != null)
        {
            Destroy(companionCube.gameObject);
        }

        animator.SetBool("open", true);
        StartCoroutine(DropAndCloseSequence());
    }

    private IEnumerator DropAndCloseSequence()
    {
        // Wait for opening animation
        yield return new WaitForSeconds(0.5f);

        companionCube = nextCompanionCube;
        nextCompanionCube = null;

        // Drop the cube
        companionCube.transform.SetParent(null, true);
        companionCube.GetComponent<Rigidbody>().isKinematic = false;
        companionCube.SetCubeGenerator(this);

        // Enable pickup
        if (companionCube != null) 
        {
            companionCube.CanPickup = true;
        }

        // Wait a bit before closing (e.g. let it fall clear)
        yield return new WaitForSeconds(0.5f);

        animator.SetBool("open", false);

        // Wait for closing animation
        yield return new WaitForSeconds(0.5f);

        GenerateCubeAtGenerator();
        isGenerating = false;
    }

    public void UpdateCubeReference(CompanionCube cube)
    {
        companionCube = cube;
    }
}
