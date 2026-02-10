using System;
using UnityEngine;

/// <summary>
/// Risoluzione della sovrapposizione tra portali.
///
/// Quando un nuovo portale viene piazzato sopra (o troppo vicino) a uno esistente,
/// queste funzioni tentano di "snappare" il nuovo portale in una posizione adiacente
/// valida, evitando che due portali si sovrappongano.
///
/// Il controllo di overlap usa 9 punti di controllo per portale (centro + 4 lati + 4 angoli)
/// con un cross-check bidirezionale: verifica sia se i punti del nuovo sono dentro il vecchio,
/// sia il viceversa.
/// </summary>
public partial class PortalShooting
{
    /// <summary>
    /// Tenta di snappare due portali paralleli e complanari.
    /// Se i portali sono sullo stesso piano e si sovrappongono, calcola la direzione
    /// di snap (orizzontale o verticale) in base alla penetrazione minima.
    /// </summary>
    private (bool, Vector3) ApplyPortalSnapping(Vector3 newPosition, Quaternion newRotation, GameObject existingPortal)
    {
        if (existingPortal == null)
            return (false, newPosition);

        Transform existingTransform = existingPortal.transform;
        Vector3 existingPos = existingTransform.position;
        Quaternion existingRot = existingTransform.rotation;

        Vector3 existingForward = existingRot * Vector3.forward;
        Vector3 newForward = newRotation * Vector3.forward;

        if (!AreVectorsParallel(existingForward, newForward))
        {
            return (false, newPosition);
        }

        Vector3 toNew = newPosition - existingPos;
        float distanceFromPlane = Mathf.Abs(Vector3.Dot(toNew, existingForward));
        if (distanceFromPlane > PLANE_THRESHOLD)
        {
            return (false, newPosition);
        }

        // Coordinate locali 2D nel sistema di riferimento del portale esistente
        Vector3 existingUp = existingRot * Vector3.up;
        Vector3 existingRight = existingRot * Vector3.right;

        Vector3 delta = newPosition - existingPos;
        float deltaX = Vector3.Dot(delta, existingRight);
        float deltaY = Vector3.Dot(delta, existingUp);
        float deltaZ = Vector3.Dot(delta, existingForward);

        float requiredDistanceX = portalWidth + MIN_PORTAL_SPACING;
        float requiredDistanceY = portalHeight + MIN_PORTAL_SPACING;

        float penetrationX = requiredDistanceX - Mathf.Abs(deltaX);
        float penetrationY = requiredDistanceY - Mathf.Abs(deltaY);

        if (penetrationX <= 0f || penetrationY <= 0f)
        {
            return (false, newPosition);
        }

        Vector3 snappedPosition;

        // Snap lungo l'asse con penetrazione minore
        if (penetrationX < penetrationY)
        {
            float signX = (Mathf.Abs(deltaX) < 0.001f) ? 1f : Mathf.Sign(deltaX);
            float correctedDeltaX = signX * requiredDistanceX;

            snappedPosition = existingPos +
                             (existingRight * correctedDeltaX) +
                             (existingUp * deltaY) +
                             (existingForward * deltaZ);
        }
        else
        {
            float signY = (Mathf.Abs(deltaY) < 0.001f) ? 1f : Mathf.Sign(deltaY);
            float correctedDeltaY = signY * requiredDistanceY;

            snappedPosition = existingPos +
                             (existingRight * deltaX) +
                             (existingUp * correctedDeltaY) +
                             (existingForward * deltaZ);
        }

        return (true, snappedPosition);
    }

    /// <summary>
    /// Prova a risolvere la sovrapposizione con uno snap orizzontale o verticale,
    /// verificando che la posizione snappata sia valida (TryFitPortalOnSurface)
    /// e non generi una nuova sovrapposizione.
    /// </summary>
    private bool ResolveOverlap(Vector3 surfaceNormal, Vector3 portalUp, Vector3 portalRight, Quaternion newRot, GameObject existingPortal, ref Vector3 proposedPos, Transform originalSurface)
    {
        if (existingPortal == null) return false;

        Transform existingTr = existingPortal.transform;
        Vector3 existingForward = existingTr.forward;

        if (!AreVectorsParallel(existingForward, newRot * Vector3.forward)) return false;
        if (Mathf.Abs(Vector3.Dot(proposedPos - existingTr.position, existingForward)) > PLANE_THRESHOLD) return false;

        Vector3 existingUp = existingTr.up;
        Vector3 existingRight = existingTr.right;
        Vector3 delta = proposedPos - existingTr.position;

        float deltaX = Vector3.Dot(delta, existingRight);
        float deltaY = Vector3.Dot(delta, existingUp);
        float deltaZ = Vector3.Dot(delta, existingForward);

        float requiredDistX = portalWidth + MIN_PORTAL_SPACING;
        float requiredDistY = portalHeight + MIN_PORTAL_SPACING;

        float penetrationX = requiredDistX - Mathf.Abs(deltaX);
        float penetrationY = requiredDistY - Mathf.Abs(deltaY);

        // Calcola le due posizioni di snap candidate (orizzontale e verticale)
        float signX = (Mathf.Abs(deltaX) < 0.001f) ? 1f : Mathf.Sign(deltaX);
        Vector3 snapPosH = existingTr.position + (existingRight * (signX * requiredDistX)) + (existingUp * deltaY) + (existingForward * deltaZ);

        float signY = (Mathf.Abs(deltaY) < 0.001f) ? 1f : Mathf.Sign(deltaY);
        Vector3 snapPosV = existingTr.position + (existingRight * deltaX) + (existingUp * (signY * requiredDistY)) + (existingForward * deltaZ);

        bool tryHorizontalFirst = penetrationX < penetrationY;

        Vector3 bestPos = Vector3.zero;

        // Funzione locale: testa una posizione snappata e verifica il fit
        bool TryPosition(Vector3 testRawPos, out Vector3 fittedPos)
        {
            // Riporta il punto sulla superficie (rimuovi l'offset) prima del fit
            Vector3 testHitPoint = testRawPos - (surfaceNormal * surfaceOffset);
            
            // Verifica che il punto non sia dentro un muro
            if (Physics.CheckSphere(testHitPoint + (surfaceNormal * 0.05f), 0.01f, hitMask, QueryTriggerInteraction.Collide))
            {
                 fittedPos = testRawPos;
                 return false;
            }

            if (TryFitPortalOnSurface(testHitPoint, surfaceNormal, portalUp, portalRight, ref testHitPoint, originalSurface))
            {
                fittedPos = testHitPoint + (surfaceNormal * surfaceOffset);
                if (!CheckPortalOverlap(fittedPos, newRot, existingPortal))
                {
                    return true;
                }
            }
            fittedPos = testRawPos;
            return false;
        }

        // Tentativo 1 (preferito: asse con penetrazione minore)
        if (TryPosition(tryHorizontalFirst ? snapPosH : snapPosV, out bestPos))
        {
            proposedPos = bestPos;
            return true;
        }

        // Tentativo 2 (fallback: l'altro asse)
        if (TryPosition(tryHorizontalFirst ? snapPosV : snapPosH, out bestPos))
        {
            proposedPos = bestPos;
            return true;
        }

        return false;
    }

    // ──────────────────────────────────────────────
    //  Overlap detection con 9 punti
    // ──────────────────────────────────────────────

    /// <summary>
    /// Cross-check bidirezionale: verifica se almeno uno dei 9 punti del nuovo portale
    /// cade dentro l'area del portale esistente, e viceversa.
    /// </summary>
    private bool CheckPortalOverlap(Vector3 newPosition, Quaternion newRotation, GameObject existingPortal)
    {
        if (existingPortal == null)
            return false;

        Vector3[] newPortalPoints = GetPortal9Points(newPosition, newRotation);

        Transform existingTransform = existingPortal.transform;
        Vector3 existingPos = existingTransform.position;
        Quaternion existingRot = existingTransform.rotation;
        Vector3 existingForward = existingRot * Vector3.forward;
        Vector3 existingUp = existingRot * Vector3.up;
        Vector3 existingRight = existingRot * Vector3.right;

        float halfHeight = portalHeight / 2.0f;
        float halfWidth = portalWidth / 2.0f;

        // Punti del nuovo → dentro il vecchio?
        foreach (Vector3 newPoint in newPortalPoints)
        {
            if (IsPointInPortalArea(newPoint, existingPos, existingUp, existingRight, existingForward, halfHeight, halfWidth))
            {
                return true;
            }
        }

        // Punti del vecchio → dentro il nuovo? (caso inverso)
        Vector3[] existingPortalPoints = GetPortal9Points(existingPos, existingRot);
        Vector3 newForward = newRotation * Vector3.forward;
        Vector3 newUp = newRotation * Vector3.up;
        Vector3 newRight = newRotation * Vector3.right;

        foreach (Vector3 existingPoint in existingPortalPoints)
        {
            if (IsPointInPortalArea(existingPoint, newPosition, newUp, newRight, newForward, halfHeight, halfWidth))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Calcola 9 punti di controllo per un portale:
    /// centro + 4 punti medi dei lati + 4 angoli.
    /// </summary>
    private Vector3[] GetPortal9Points(Vector3 center, Quaternion rotation)
    {
        float halfHeight = portalHeight / 2.0f;
        float halfWidth = portalWidth / 2.0f;

        Vector3 up = rotation * Vector3.up;
        Vector3 right = rotation * Vector3.right;

        Vector3[] points = new Vector3[9];

        points[0] = center;
        points[1] = center + up * halfHeight;
        points[2] = center - up * halfHeight;
        points[3] = center - right * halfWidth;
        points[4] = center + right * halfWidth;
        points[5] = center + up * halfHeight + right * halfWidth;
        points[6] = center + up * halfHeight - right * halfWidth;
        points[7] = center - up * halfHeight + right * halfWidth;
        points[8] = center - up * halfHeight - right * halfWidth;

        return points;
    }

    /// <summary>
    /// Verifica se un punto è dentro il rettangolo di un portale, con tolleranza
    /// sulla distanza dal piano (per gestire portali su piani leggermente diversi).
    /// </summary>
    private bool IsPointInPortalArea(Vector3 pointToCheck, Vector3 portalCenter, Vector3 portalUp, Vector3 portalRight,
                                      Vector3 portalForward, float halfHeight, float halfWidth)
    {
        Vector3 toPoint = pointToCheck - portalCenter;

        float distanceFromPlane = Mathf.Abs(Vector3.Dot(toPoint, portalForward));

        const float planeThreshold = 0.5f;
        if (distanceFromPlane > planeThreshold)
            return false;

        float localY = Vector3.Dot(toPoint, portalUp);
        float localX = Vector3.Dot(toPoint, portalRight);

        return (Mathf.Abs(localY) <= halfHeight && Mathf.Abs(localX) <= halfWidth);
    }
}
