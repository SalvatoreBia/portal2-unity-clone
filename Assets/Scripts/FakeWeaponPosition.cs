using UnityEngine;

/// <summary>
/// Adjusts the position and rotation of a "fake" weapon (or view model) to align with specific target points.
/// This is used to ensure the weapon appears correctly in the player's view relative to world anchors.
/// </summary>
public class FakeWeaponPosition : MonoBehaviour
{
    /// <summary> The starting world point for weapon alignment. </summary>
    [SerializeField] private Transform startPoint;
    /// <summary> The ending world point for weapon alignment, defining the weapon's direction. </summary>
    [SerializeField] private Transform endPoint;

    /// <summary> The specific point on the weapon model that should align with 'startPoint'. </summary>
    [SerializeField] private Transform holdPoint;
    
    /// <summary>
    /// Updates the weapon's rotation to face from startPoint to endPoint, and then 
    /// adjusts its position so that holdPoint coincides exactly with startPoint.
    /// </summary>
    void Update()
    {
        if (startPoint == null || endPoint == null || holdPoint == null) return;

        Vector3 direction = (endPoint.position - startPoint.position).normalized;
        
        Quaternion targetRotation = Quaternion.LookRotation(direction) * Quaternion.Euler(0, 90, 0);
        
        transform.rotation = targetRotation;

        Vector3 displacementParams = startPoint.position - holdPoint.position;
        transform.position += displacementParams;
    }
}
