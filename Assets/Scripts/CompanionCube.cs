using UnityEngine;

/// <summary>
/// Represents a Companion Cube or Weighted Storage Cube in the game.
/// Handles tracking its origin dropper and whether it's currently pickable.
/// </summary>
public class CompanionCube : MonoBehaviour
{
    /// <summary> The CubeDropper that spawned this cube. </summary>
    private CubeDropper _gen = null;

    /// <summary>
    /// Debug log when the cube is destroyed.
    /// </summary>
    void OnDestroy()
    {
        Debug.Log("WeightedCube destroyed");
    }

    /// <summary> Whether the player can currently pick up this cube. </summary>
    public bool CanPickup = true;

    /// <summary>
    /// Sets the reference to the CubeDropper that generated this cube.
    /// </summary>
    /// <param name="gen">The CubeDropper instance.</param>
    public void SetCubeGenerator(CubeDropper gen)
    {
        _gen = gen;
    }

    /// <summary>
    /// Gets the Reference to the CubeDropper that generated this cube.
    /// </summary>
    /// <returns>The CubeDropper instance.</returns>
    public CubeDropper GetCubeGenerator()
    {
        return _gen;
    }
}
