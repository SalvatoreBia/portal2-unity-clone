using UnityEngine;

public class CompanionCube : MonoBehaviour
{
    private CubeGenerator _gen = null;

    void OnDestroy()
    {
        Debug.Log("WeightedCube destroyed");
    }

    public void SetCubeGenerator(CubeGenerator gen)
    {
        _gen = gen;
    }

    public CubeGenerator GetCubeGenerator()
    {
        return _gen;
    }
}
