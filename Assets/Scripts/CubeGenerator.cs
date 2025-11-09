using Unity.VisualScripting;
using UnityEngine;

public class CubeGenerator : MonoBehaviour
{
    [Header("Generator")]
    // The companionCube prefab to instantiate
    public GameObject companionCubePrefab;
    private CompanionCube companionCube;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }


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
        // Ottieni il componente CompanionCube dall'istanza generata
        companionCube = instance.GetComponent<CompanionCube>();
    }
}
