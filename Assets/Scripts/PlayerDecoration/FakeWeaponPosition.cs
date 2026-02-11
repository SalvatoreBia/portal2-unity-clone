using UnityEngine;

// Allinea il view model dell'arma tra due punti di riferimento nel mondo.
public class FakeWeaponPosition : MonoBehaviour
{
    [SerializeField] private Transform startPoint;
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
