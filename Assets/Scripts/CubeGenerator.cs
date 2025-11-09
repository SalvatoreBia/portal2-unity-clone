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

        // Instanzia il CompanionCube alla stessa posizione e rotazione del generatore
        GameObject instance = Instantiate(companionCubePrefab, transform.position, transform.rotation);

        // Assicurati che l'istanza NON sia figlia del generatore (radice della scena)
        instance.transform.SetParent(null);
        // Ottieni il componente CompanionCube dall'istanza generata
        companionCube = instance.GetComponent<CompanionCube>();
    }
}
