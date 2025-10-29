using Unity.VisualScripting;
using UnityEngine;

public class CubeGenerator : MonoBehaviour
{
    [Header("Generator")]
    // The WeightedCube prefab to instantiate
    public GameObject weightedCubePrefab;
    private WeightedCube weightedCube;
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
        if (weightedCube != null)
        {
            Destroy(weightedCube.gameObject);
        }

        // Instanzia il WeightedCube alla stessa posizione e rotazione del generatore
        GameObject instance = Instantiate(weightedCubePrefab, transform.position, transform.rotation);

        // Assicurati che l'istanza NON sia figlia del generatore (radice della scena)
        instance.transform.SetParent(null);
        // Ottieni il componente WeightedCube dall'istanza generata
        weightedCube = instance.GetComponent<WeightedCube>();
    }
}
