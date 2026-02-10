using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Gestione delle proprietà globali degli shader per il clipping geometrico dei portali.
///
/// Lo shader di tutti i materiali della scena legge un array globale con le posizioni,
/// gli assi e le dimensioni dei portali attivi, e scarta (clip) i fragment che si trovano
/// "dietro" un portale. Questo evita di vedere il muro attraverso il buco.
///
/// Viene anche gestito il near-clip-plane della camera principale: quando il giocatore
/// è molto vicino a un portale, il near-plane viene ridotto per evitare il flickering
/// causato dal taglio della geometria troppo vicina.
/// </summary>
public partial class PortalLogic
{
    // ── Dati statici condivisi da tutti i portali ──
    // Supportiamo al massimo 2 portali contemporanei (blue + orange)

    private static float _cachedMainNear = CACHED_NEAR_UNSET;
    private static List<PortalLogic> _activePortals = new();
    private static Vector4[] _portalPositions = new Vector4[2];
    private static Vector4[] _portalRight = new Vector4[2];
    private static Vector4[] _portalUp = new Vector4[2];
    private static Vector4[] _portalSizes = new Vector4[2];
    
    // Shader Property IDs (cached per performance)
    private static readonly int _ID_PortalCount = Shader.PropertyToID("_PortalCount");
    private static readonly int _ID_PortalPositions = Shader.PropertyToID("_PortalPositions");
    private static readonly int _ID_PortalRight = Shader.PropertyToID("_PortalRight");
    private static readonly int _ID_PortalUp = Shader.PropertyToID("_PortalUp");
    private static readonly int _ID_PortalSizes = Shader.PropertyToID("_PortalSizes");

    /// <summary>
    /// Aggiorna le proprietà globali degli shader con posizione, orientamento e dimensione
    /// di ciascun portale attivo. Viene chiamato una volta per frame dal primo portale nella
    /// lista (evita aggiornamenti doppi).
    /// </summary>
    private static void UpdateGlobalShaderProperties()
    {
        if (Camera.main == null) return;
        
        // Cache del near-clip originale della camera (per ripristinarlo quando ci si allontana)
        if (_cachedMainNear < 0) _cachedMainNear = Camera.main.nearClipPlane;

        int count = _activePortals.Count;
        
        // ── Near Clip Plane dinamico ──
        // Se il giocatore è a meno di 1m da un portale, riduci il near-clip a 0.005
        // per evitare il flickering (la camera "taglia" il muro troppo presto).
        float minDistanceToCam = INITIAL_MIN_DISTANCE;
        Vector3 camPos = Camera.main.transform.position;

        for (int i = 0; i < count; i++)
        {
            if (_activePortals[i] != null && _activePortals[i]._surface != null)
            {
                float d = Vector3.Distance(_activePortals[i]._surface.transform.position, camPos);
                if (d < minDistanceToCam) minDistanceToCam = d;
            }
        }

        if (minDistanceToCam < NEAR_PORTAL_DISTANCE_THRESHOLD)
            Camera.main.nearClipPlane = NEAR_PORTAL_CLIP_PLANE; 
        else
            Camera.main.nearClipPlane = _cachedMainNear;

        // ── Calcolo degli array per gli shader ──
        int shaderCount = Mathf.Min(count, 2);
        Shader.SetGlobalInt(_ID_PortalCount, shaderCount);
        
        for (int i = 0; i < shaderCount; i++)
        {
            PortalLogic p = _activePortals[i];
            if (p == null || p._surface == null) continue;
            
            Transform surfaceT = p._surface.transform;
            Transform portalRootT = p.transform;
            
            // 1. POSIZIONE: quella della radice del portale (che sta sul muro)
            _portalPositions[i] = portalRootT.position;
            
            // 2. ORIENTAMENTO: vettori Right e Up con ortogonalità forzata
            Vector3 surfForward = surfaceT.forward;
            Vector3 surfRight = surfaceT.right;
            
            // Fix per portali a pavimento/soffitto (normale quasi verticale):
            // proietta Right sul piano orizzontale per evitare distorsioni
            if (Mathf.Abs(Vector3.Dot(surfForward, Vector3.up)) > VERTICAL_PORTAL_DOT_THRESHOLD)
            {
                 surfRight.y = 0;
                 surfRight.Normalize();
                 Vector3 surfUp = Vector3.Cross(surfForward.y > 0 ? Vector3.up : Vector3.down, surfRight);
                 _portalRight[i] = surfRight;
                 _portalUp[i] = surfUp;
            }
            else
            {
                // Muro standard: Right e Up dalla superficie
                Vector3 surfUp = Vector3.Cross(surfForward, surfRight); 
                _portalRight[i] = surfRight;
                _portalUp[i] = surfUp;
            }
            
            // 3. DIMENSIONI: dal trigger BoxCollider (che definisce il "buco" fisico)
            float radX = DEFAULT_PORTAL_RAD_X;
            float radY = DEFAULT_PORTAL_RAD_Y;

            if (p._disableWallCollisionTrigger != null)
            {
                Vector3 triggerSize = p._disableWallCollisionTrigger.size;
                Vector3 rootScale = portalRootT.lossyScale;

                // Raggio = metà dimensione * scala globale, con leggero shrink per non sbordare
                radX = (triggerSize.x * rootScale.x * 0.5f) * PORTAL_SIZE_CLIP_SCALE;
                radY = (triggerSize.y * rootScale.y * 0.5f) * PORTAL_SIZE_CLIP_SCALE;
            }
            else
            {
                radX = FALLBACK_PORTAL_RAD_X; 
                radY = FALLBACK_PORTAL_RAD_Y; 
            }
            
            _portalSizes[i] = new Vector4(radX, radY, 1.0f, 0.0f);
        }
        
        // Invia tutto agli shader globali
        Shader.SetGlobalVectorArray(_ID_PortalPositions, _portalPositions);
        Shader.SetGlobalVectorArray(_ID_PortalRight, _portalRight);
        Shader.SetGlobalVectorArray(_ID_PortalUp, _portalUp);
        Shader.SetGlobalVectorArray(_ID_PortalSizes, _portalSizes);
    }
}
