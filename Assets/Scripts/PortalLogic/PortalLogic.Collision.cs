using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Sistema di collisione del portale con reference counting.
///
/// Quando un oggetto entra nel trigger del portale e si trova dentro l'apertura
/// ellittica (non negli angoli del box collider), la collisione con il muro
/// dietro al portale viene disabilitata — così l'oggetto può "passare attraverso".
///
/// Il reference counting serve perché due portali possono essere sullo stesso muro:
/// la collisione col muro viene riattivata SOLO quando tutti i portali hanno
/// rilasciato l'oggetto (count = 0).
///
/// L'ellisse inscritta nel rettangolo del portale evita il bug in cui il giocatore,
/// avvicinandosi dal bordo del trigger (angoli del box), cadeva attraverso il muro
/// pur non essendo nell'apertura effettiva.
/// </summary>
public partial class PortalLogic
{
    // Reference counting per la collision ignore:
    // Key: (collider dell'oggetto, collider del muro), Value: numero di portali che stanno ignorando questa coppia.
    // La collisione viene ripristinata solo quando il conteggio scende a 0.
    private static readonly Dictionary<(Collider, Collider), int> _collisionIgnoreCount = new();

    // ──────────────────────────────────────────────
    //  Ellipse check
    // ──────────────────────────────────────────────

    /// <summary>
    /// Verifica se una posizione world è dentro l'apertura ellittica del portale.
    /// Trasforma il punto in coordinate locali stabilizzate e controlla
    /// l'equazione dell'ellisse: (x/rx)² + (y/ry)² ≤ 1.
    /// </summary>
    public bool IsInsidePortalOpening(Vector3 worldPos)
    {
        Vector3 localPos = InverseTransformPointStabilized(this, worldPos);

        float radX, radY;

        if (_disableWallCollisionTrigger != null)
        {
            Vector3 triggerSize = _disableWallCollisionTrigger.size;
            Vector3 rootScale = transform.lossyScale;
            radX = triggerSize.x * Mathf.Abs(rootScale.x) * 0.5f;
            radY = triggerSize.y * Mathf.Abs(rootScale.y) * 0.5f;
        }
        else
        {
            radX = DEFAULT_PORTAL_RAD_X;
            radY = DEFAULT_PORTAL_RAD_Y;
        }

        float nx = localPos.x / radX;
        float ny = localPos.y / radY;
        return (nx * nx + ny * ny) <= 1.0f;
    }

    // ──────────────────────────────────────────────
    //  Trigger callbacks
    // ──────────────────────────────────────────────

    /// <summary>
    /// Registra un clone (es. da PropTeleportStrategy) nel trigger di questo portale,
    /// garantendo che venga tracciato anche se è stato spawnato dentro il trigger.
    /// </summary>
    public void RegisterClone(Collider clone)
    {
        OnTriggerEnter(clone);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!_isActive) return;
        if (other == null) return;
        
        TeleportableObject to = other.GetComponent<TeleportableObject>();
        if (to != null)
        {
            if (_objectsInTrigger.Contains(to)) return;

            _objectsInTrigger.Add(to);
            
            // Disabilita la collisione col muro solo se esiste un portale collegato
            // e l'oggetto è dentro l'apertura ellittica (non negli angoli del box)
            GameObject otherPortal = GetOtherPortal();
            if (IsValidGameObject(otherPortal))
            {
                if (IsInsidePortalOpening(other.transform.position))
                {
                    SetWallCollisionIgnored(other, true);
                    _wallCollisionDisabledByThis.Add(other);
                    Debug.Log($"[PORTAL_LOGIC] OnTriggerEnter: Disabled collision for {other.name} on {name}");
                }
                else
                {
                    Debug.Log($"[PORTAL_LOGIC] OnTriggerEnter: Skipped collision disable for {other.name} - outside portal opening on {name}");
                }
            }
        }
        
        if (other.gameObject.name.ToLower() == "player")
        {
            BackPhantom.Init();
        }
    }

    void OnTriggerStay(Collider other)
    {
        if (!_isActive) return;
        if (other == null) return;

        try
        {
            if (!other || !other.gameObject) return;
            
            // Gestisce il caso in cui il portale di destinazione viene creato DOPO l'ingresso
            // dell'oggetto, oppure l'oggetto si sposta dal bordo verso il centro dell'apertura.
            TeleportableObject to = other.GetComponent<TeleportableObject>();
            if (to != null)
            {
                GameObject otherPortal = GetOtherPortal();
                if (IsValidGameObject(otherPortal))
                {
                    bool insideEllipse = IsInsidePortalOpening(other.transform.position);
                    Collider wallCollider = GetWallCollider();
                    if (wallCollider != null)
                    {
                        var key = (other, wallCollider);
                        if (insideEllipse)
                        {
                            if (!_collisionIgnoreCount.ContainsKey(key))
                            {
                                SetWallCollisionIgnored(other, true);
                                _wallCollisionDisabledByThis.Add(other);
                                Debug.Log($"[PORTAL_LOGIC] OnTriggerStay: Late collision disable for {other.name} on {name}");
                            }
                        }
                        else if (_wallCollisionDisabledByThis.Contains(other))
                        {
                            // L'oggetto è uscito dall'ellisse ma è ancora nel box trigger:
                            // riattiva la collisione col muro per evitare che cada attraverso ai bordi
                            SetWallCollisionIgnored(other, false);
                            _wallCollisionDisabledByThis.Remove(other);
                            Debug.Log($"[PORTAL_LOGIC] OnTriggerStay: Re-enabled collision for {other.name} - moved outside portal opening on {name}");
                        }
                    }
                }
            }
            
            // Sincronizza il BackPhantom (il "doppio" del giocatore visibile dall'altro lato)
            if (other.gameObject.name.ToLower() == "player")
            {
                GameObject otherPortal = GetOtherPortal();
                if (IsValidGameObject(otherPortal))
                {
                    BackPhantom.Sync(gameObject, otherPortal);
                }
            }
        }
        catch (System.Exception)
        {
            // Oggetto distrutto durante il trigger
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (!_isActive) return;
        if (other == null) return;
        
        TeleportableObject to = null;
        try
        {
            to = other.GetComponent<TeleportableObject>();
            if (to != null)
            {
                _objectsInTrigger.Remove(to);
            }
        }
        catch (System.Exception) { }
        
        try
        {
            if (!other || !other.gameObject) return;
            
            // Ripristina la collisione solo se è stata disabilitata da QUESTO portale
            if (to != null && _wallCollisionDisabledByThis.Remove(other))
            {
                // Controlla la distanza dal muro prima di ripristinare:
                // se l'oggetto è ancora troppo vicino, la riattivazione causerebbe
                // una "spinta" improvvisa della fisica
                if (_surface != null)
                {
                    Vector3 localPos = _surface.transform.InverseTransformPoint(other.transform.position);
                    float distanceFromWall = Mathf.Abs(localPos.z);
                    
                    if (distanceFromWall > WALL_DISTANCE_RESTORE_THRESHOLD)
                    {
                        SetWallCollisionIgnored(other, false);
                        Debug.Log($"[PORTAL_LOGIC] OnTriggerExit: Restored collision for {other.name} on {name} (dist={distanceFromWall:F2})");
                    }
                    else
                    {
                        Debug.Log($"[PORTAL_LOGIC] OnTriggerExit: Skipped restore for {other.name} - too close to wall (dist={distanceFromWall:F2})");
                    }
                }
                else
                {
                    SetWallCollisionIgnored(other, false);
                }
            }
            
            if (other.gameObject.name.ToLower() == "player")
            {
                BackPhantom.Destroy();
            }
        }
        catch (System.Exception)
        {
            // Oggetto distrutto durante il trigger
        }
    }

    // ──────────────────────────────────────────────
    //  Collision ignore con reference counting
    // ──────────────────────────────────────────────

    public void OnPlayerTeleported(GameObject player)
    {
        Collider playerCollider = player.GetComponent<Collider>();
        if (playerCollider != null)
        {
            // Placeholder per eventuali azioni post-teleport
        }
    }
    
    /// <summary>
    /// Ripristina la collisione per un collider specifico.
    /// Usa ForceRestoreCollision per bypassare il reference counting.
    /// Chiamato dal portale SORGENTE quando un oggetto si teletrasporta via
    /// (il teletrasporto non passa per OnTriggerExit).
    /// </summary>
    public void RestoreCollisionForObject(Collider col)
    {
        if (col == null) return;
        ForceRestoreCollision(col);
    }
    
    /// <summary>
    /// Punto unico per la gestione della collision ignore con reference counting.
    /// Ogni chiamata con ignore=true incrementa il contatore; ignore=false lo decrementa.
    /// La collisione fisica viene effettivamente modificata solo alla prima attivazione
    /// (count 0→1) e all'ultimo rilascio (count 1→0).
    /// </summary>
    public void SetWallCollisionIgnored(Collider objCollider, bool ignore)
    {
        if (objCollider == null) return;
        
        Collider wallCollider = GetWallCollider();
        if (wallCollider == null) return;
        
        var key = (objCollider, wallCollider);
        
        if (ignore)
        {
            if (_collisionIgnoreCount.TryGetValue(key, out int currentCount))
            {
                _collisionIgnoreCount[key] = currentCount + 1;
                Debug.Log($"[PORTAL_LOGIC] SetWallCollisionIgnored: {objCollider.name} vs {wallCollider.name} count++ = {currentCount + 1}");
            }
            else
            {
                // Prima volta: disabilita effettivamente la collisione
                _collisionIgnoreCount[key] = 1;
                Physics.IgnoreCollision(objCollider, wallCollider, true);
                Debug.Log($"[PORTAL_LOGIC] SetWallCollisionIgnored: {objCollider.name} vs {wallCollider.name} DISABLED (count=1)");
            }
        }
        else
        {
            if (_collisionIgnoreCount.TryGetValue(key, out int currentCount))
            {
                if (currentCount <= 1)
                {
                    // Ultimo rilascio: riattiva la collisione
                    _collisionIgnoreCount.Remove(key);
                    Physics.IgnoreCollision(objCollider, wallCollider, false);
                    Debug.Log($"[PORTAL_LOGIC] SetWallCollisionIgnored: {objCollider.name} vs {wallCollider.name} ENABLED (count=0)");
                }
                else
                {
                    _collisionIgnoreCount[key] = currentCount - 1;
                    Debug.Log($"[PORTAL_LOGIC] SetWallCollisionIgnored: {objCollider.name} vs {wallCollider.name} count-- = {currentCount - 1}");
                }
            }
        }
    }
    
    /// <summary>
    /// Forza il ripristino della collisione ignorando il conteggio.
    /// Usato quando l'oggetto viene distrutto o teletrasportato.
    /// </summary>
    public void ForceRestoreCollision(Collider objCollider)
    {
        if (objCollider == null) return;
        
        _wallCollisionDisabledByThis.Remove(objCollider);
        
        Collider wallCollider = GetWallCollider();
        if (wallCollider == null) return;
        
        var key = (objCollider, wallCollider);
        if (_collisionIgnoreCount.ContainsKey(key))
        {
            _collisionIgnoreCount.Remove(key);
            Physics.IgnoreCollision(objCollider, wallCollider, false);
            Debug.Log($"[PORTAL_LOGIC] ForceRestoreCollision: {objCollider.name} vs {wallCollider.name} FORCE ENABLED");
        }
    }
    
    /// <summary>
    /// Ritorna il collider del muro (il padre nella gerarchia) su cui è piazzato il portale.
    /// </summary>
    public Collider GetWallCollider()
    {
        GameObject parentSurface = this.gameObject.transform.parent != null ? this.gameObject.transform.parent.gameObject : null;
        return parentSurface != null ? parentSurface.GetComponent<Collider>() : null;
    }

    // DEPRECATED: usa SetWallCollisionIgnored
    private void IgnoreWallCollision(Collider other, bool enable)
    {
        SetWallCollisionIgnored(other, enable);
    }

    /// <summary>
    /// Ripristina tutte le collisioni ignorate da questo portale.
    /// Chiamato su OnDisable, OnDestroy e quando il link viene cambiato.
    /// </summary>
    private void ResetIgnoredCollisions()
    {
        _wallCollisionDisabledByThis.Clear();
        
        Collider wallCollider = GetWallCollider();
        if (wallCollider == null) return;

        var keysToRemove = new List<(Collider, Collider)>();
        foreach (var kvp in _collisionIgnoreCount)
        {
            if (kvp.Key.Item2 == wallCollider)
            {
                keysToRemove.Add(kvp.Key);
            }
        }

        int restored = 0;
        foreach (var key in keysToRemove)
        {
            _collisionIgnoreCount.Remove(key);
            if (key.Item1 != null)
            {
                Physics.IgnoreCollision(key.Item1, wallCollider, false);
                restored++;
            }
        }

        if (restored > 0)
        {
            Debug.Log($"[PORTAL_LOGIC] ResetIgnoredCollisions restored {restored} collider pair(s) for portal {name}");
        }
    }

    // ──────────────────────────────────────────────
    //  Utilità
    // ──────────────────────────────────────────────

    /// <summary>
    /// Helper statico per verificare se un GameObject è valido e attivo.
    /// </summary>
    private static bool IsValidGameObject(GameObject obj)
    {
        if (obj == null) return false;
        try
        {
            if (!obj) return false;
            return obj.activeInHierarchy;
        }
        catch (System.Exception)
        {
            return false;
        }
    }
}
