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

    [Header("Audio")]
    [Tooltip("The audio source to play when colliding")]
    [SerializeField] private SoundSource _collisionSound;
    
    [Tooltip("Minimum relative velocity to trigger collision sound")]
    [SerializeField] private float _minCollisionVelocity = 2.0f;

    [Tooltip("Velocity at which the collision sound plays at max volume")]
    [SerializeField] private float _maxCollisionVelocity = 10.0f;

    /// <summary>
    /// Plays a sound when colliding with something hard enough.
    /// </summary>
    /// <param name="collision">Collision data.</param>
    private void OnCollisionEnter(Collision collision)
    {
        float magnitude = collision.relativeVelocity.magnitude;
        if (_collisionSound != null && magnitude >= _minCollisionVelocity)
        {
            float volume = Mathf.Clamp01((magnitude - _minCollisionVelocity) / (_maxCollisionVelocity - _minCollisionVelocity));
            _collisionSound.PlayOneShot(volume);
        }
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
