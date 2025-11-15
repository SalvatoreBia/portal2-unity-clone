using UnityEngine;

public class CompanionCube : MonoBehaviour
{
    private CubeDropper _gen = null;

    void OnDestroy()
    {
        Debug.Log("WeightedCube destroyed");
    }

    public void SetCubeGenerator(CubeDropper gen)
    {
        _gen = gen;
    }

    public CubeDropper GetCubeGenerator()
    {
        return _gen;
    }
}
