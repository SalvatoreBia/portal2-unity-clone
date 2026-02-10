using System;
using UnityEngine;

/// <summary>
/// Metodi di utilità usati da tutto il sistema di piazzamento portali.
/// Inclusi: controllo dello stato di sparo, test di parallelismo/perpendicolarità
/// tra vettori, raycast visualizzabili in Scene View per il debug.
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
    /// Raycast con debug visivo nella Scene View.
    /// Colore pieno se colpisce, colore sbiadito se va a vuoto.
    /// </summary>
    public bool LanciaRaycastVisivo(
        Vector3 origine, Vector3 direzione, 
        out RaycastHit infoColpo, float distanza, 
        LayerMask maschera, QueryTriggerInteraction queryTriggerInteraction, 
        Color coloreRaycast, float durataRay = durataDebugScene)
    {
        bool haColpito = Physics.Raycast(origine, direzione, out infoColpo, distanza, maschera, queryTriggerInteraction);

        if (visualizzaRaycast)
        {
            Color coloreDebug = haColpito ? coloreRaycast : new Color(coloreRaycast.r * 0.5f, coloreRaycast.g * 0.5f, coloreRaycast.b * 0.5f, 0.5f);
            float distanzaDebug = haColpito ? infoColpo.distance : (float.IsInfinity(distanza) ? 1000f : distanza);

            Debug.DrawRay(origine, direzione.normalized * distanzaDebug, coloreDebug, durataRay);
        }

        return haColpito;
    }

    /// <summary>
    /// Wrapper: raycast con durata doppia per il debug (utile per i casi di angolo).
    /// </summary>
    public bool LanciaRaycastVisivoConDurataDoppia(
        Vector3 origine, Vector3 direzione, 
        out RaycastHit infoColpo, float distanza, 
        LayerMask maschera, QueryTriggerInteraction queryTriggerInteraction, 
        Color coloreRaycast, float durataRay = durataDebugScene*2f)
    {
        return LanciaRaycastVisivo(origine, direzione, out infoColpo, distanza, maschera, queryTriggerInteraction, coloreRaycast, durataRay);
    }

    private static bool IsPortableSurface(Transform t)
    {
        return t.CompareTag("PortableSurface");
    }

    private static bool isEmancipatedSurface(Transform t)
    {
        return t.CompareTag("EmancipatedSurface");
    }
}
