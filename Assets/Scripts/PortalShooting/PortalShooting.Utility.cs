using System;
using UnityEngine;

/// <summary>
/// Utility methods for portal placement system.
/// </summary>
public partial class PortalShooting
{
    private bool CanShootPortals()
    {
        PlayerTeleportStrategy ps = (PlayerTeleportStrategy)_tpObject.GetStrategy();
        return !ps.IsOnPortalSurface() && !_fpsInput.IsOnEmancipationGrill();
    }
    
    private bool AreVectorsParallel(Vector3 a, Vector3 b)
    {
        float dot = Vector3.Dot(a.normalized, b.normalized);
        return Mathf.Abs(dot) > PARALLEL_DOT_THRESHOLD;
    }

    private bool AreVectorsPerpendicular(Vector3 a, Vector3 b)
    {
        float dot = Vector3.Dot(a.normalized, b.normalized);
        return Mathf.Abs(dot) < PERPENDICULAR_DOT_THRESHOLD;
    }

    /// <summary>
    /// Raycast with Scene View debug visualization.
    /// </summary>
    public bool CastVisualRaycast(
        Vector3 origin, Vector3 direction, 
        out RaycastHit hitInfo, float distance, 
        LayerMask mask, QueryTriggerInteraction queryTriggerInteraction, 
        Color rayColor, float rayDuration = sceneDebugDuration)
    {
        bool didHit = Physics.Raycast(origin, direction, out hitInfo, distance, mask, queryTriggerInteraction);

        if (visualizzaRaycast)
        {
            Color debugColor = didHit ? rayColor : new Color(rayColor.r * 0.5f, rayColor.g * 0.5f, rayColor.b * 0.5f, 0.5f);
            float debugDistance = didHit ? hitInfo.distance : (float.IsInfinity(distance) ? 1000f : distance);

            Debug.DrawRay(origin, direction.normalized * debugDistance, debugColor, rayDuration);
        }

        return didHit;
    }

    public bool CastVisualRaycastDoubleDuration(
        Vector3 origin, Vector3 direction, 
        out RaycastHit hitInfo, float distance, 
        LayerMask mask, QueryTriggerInteraction queryTriggerInteraction, 
        Color rayColor, float rayDuration = sceneDebugDuration*2f)
    {
        return CastVisualRaycast(origin, direction, out hitInfo, distance, mask, queryTriggerInteraction, rayColor, rayDuration);
    }

    private static bool IsPortableSurface(Transform t)
    {
        return t.CompareTag("PortableSurface");
    }

    private static bool IsEmancipatedSurface(Transform t)
    {
        return t.CompareTag("EmancipatedSurface");
    }
}
