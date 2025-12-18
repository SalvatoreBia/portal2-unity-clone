using Unity.VisualScripting;
using UnityEngine;

public class CubeDropper : MonoBehaviour
{
    [Header("Generator")]
    // The companionCube prefab to instantiate
    [SerializeField] private GameObject companionCubePrefab;
    private CompanionCube companionCube;
    private CompanionCube nextCompanionCube;
    private Animator animator;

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
    }


    public void GenerateCube()
    {
        Debug.Log("generating new cube...");
        if (companionCube != null)
        {
            Destroy(companionCube.gameObject);
        }

        animator.SetBool("open", true);

        companionCube = Instantiate(nextCompanionCube);
        companionCube.transform.position = transform.position;
        // Detach from generator so physics acts on world-space object
        companionCube.transform.SetParent(null, true);
        companionCube.GetComponent<Rigidbody>().isKinematic = false;

        companionCube.SetCubeGenerator(this);

        animator.SetBool("open", false);
        GenerateCubeAtGenerator();
    }

    public void UpdateCubeReference(CompanionCube cube)
    {
        companionCube = cube;
    }
}
