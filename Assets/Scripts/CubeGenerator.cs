using Unity.VisualScripting;
using UnityEngine;

public class CubeGenerator : MonoBehaviour
{
    [Header("Generator")]
    // The companionCube prefab to instantiate
    public GameObject companionCubePrefab;
    private CompanionCube companionCube;

    // <summary>
    // Generates a cube instance from the specified prefab at the generator's position and rotation.
    // </summary>
    public void GenerateCube()
    {
        if (companionCube != null)
        {
            Destroy(companionCube.gameObject);
        }

        Vector3 newPosition = transform.position + new Vector3(0, -1.5f, 0);

        GameObject instance = Instantiate(companionCubePrefab, newPosition, transform.rotation);

        instance.transform.SetParent(null);
        companionCube = instance.GetComponent<CompanionCube>();
        companionCube.SetCubeGenerator(this);

        CheckpointSystem.Instance.RegisterDynamicProp(companionCube.gameObject);
    }

    public void UpdateCubeReference(CompanionCube cube)
    {
        companionCube = cube;
    }
}
