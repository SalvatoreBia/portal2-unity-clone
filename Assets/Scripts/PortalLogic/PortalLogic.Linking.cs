using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Gestione del collegamento tra i due portali (blue ↔ orange).
/// Ogni portale tiene un riferimento al portale opposto: quando viene
/// creato, distrutto o sostituito, queste funzioni mantengono coerente
/// lo stato su entrambi i lati del link.
/// </summary>
public partial class PortalLogic
{
    // ──────────────────────────────────────────────
    //  Setter / Getter del portale collegato
    // ──────────────────────────────────────────────

    public void SetOtherPortal(GameObject p, Material m)
    {
        // Se stiamo sostituendo il portale collegato, forza l'uscita di tutti gli oggetti nel trigger
        bool wasReplaced = _otherPortal != null && _otherPortal != p;
        
        _otherPortal = p;
        _otherPortalMaterial = m;
        if (renderTexture != null && _otherPortalMaterial != null)
        {
            _otherPortalMaterial.SetTexture("_MainTex", renderTexture);
            _otherPortalMaterial.SetInt("displayMask", 1);
        }
        
        if (wasReplaced)
        {
            Debug.Log($"[PORTAL_LOGIC] Other portal was replaced for {name}. Forcing collision reset.");
            ResetIgnoredCollisions();
        }
    }

    public void ClearOtherPortal()
    {
        Debug.Log($"[PORTAL_LOGIC] ClearOtherPortal called on {name}. Forcing exit on {_objectsInTrigger.Count} objects and resetting collisions.");
        _otherPortal = null;
        _otherPortalMaterial = null;
        
        // Forza l'uscita su tutti i TeleportableObjects attualmente nel trigger
        ForceExitAllObjectsInTrigger();
        
        // Notifica anche tutti i PortalTeleport children per forzare l'uscita
        NotifyPortalTeleportsOfInvalidLink();
        
        ResetIgnoredCollisions();
    }

    public GameObject GetOtherPortal()
    {
        // Validate the reference is still valid
        if (_otherPortal == null) return null;
        
        // Unity implicit bool check catches destroyed objects
        if (!_otherPortal) 
        {
            _otherPortal = null;
            return null;
        }
        
        if (!_otherPortal.activeInHierarchy)
        {
            return null;
        }
        
        return _otherPortal;
    }

    // ──────────────────────────────────────────────
    //  Notifiche e pulizia al cambio/distruzione link
    // ──────────────────────────────────────────────

    /// <summary>
    /// Cerca tra tutti i TeleportableObject della scena quelli il cui PlayerTeleportStrategy
    /// sta usando questo portale come origine o destinazione, e forza la loro uscita.
    /// Va chiamato PRIMA di distruggere il portale per evitare race condition.
    /// </summary>
    private void NotifyPortalTeleportsOfInvalidLink()
    {
        try
        {
            TeleportableObject[] allTeleportables = Object.FindObjectsByType<TeleportableObject>(FindObjectsSortMode.None);
            foreach (var to in allTeleportables)
            {
                try
                {
                    if (to == null || !to) continue;
                    
                    ITeleportStrategy strategy = to.GetStrategy();
                    if (strategy is PlayerTeleportStrategy playerStrategy)
                    {
                        if (playerStrategy.IsOnPortalSurface())
                        {
                            if (playerStrategy.IsCurrentFromPortal(gameObject) || playerStrategy.IsCurrentToPortal(gameObject))
                            {
                                Debug.Log($"[PORTAL_LOGIC] Forcing player exit because this portal ({name}) lost its link.");
                                to.OnPortalExit();
                            }
                        }
                    }
                }
                catch (System.Exception) { }
            }
        }
        catch (System.Exception) { }
    }
    
    /// <summary>
    /// Forza OnPortalExit su tutti gli oggetti attualmente tracciati nel trigger
    /// di questo portale. Usato quando il link viene rimosso o sostituito.
    /// </summary>
    private void ForceExitAllObjectsInTrigger()
    {
        // Copia per evitare modifiche durante l'iterazione
        var objectsCopy = new List<TeleportableObject>(_objectsInTrigger);
        
        foreach (var to in objectsCopy)
        {
            try
            {
                if (to != null && to)
                {
                    Debug.Log($"[PORTAL_LOGIC] Forcing OnPortalExit on {to.gameObject.name} due to portal link change.");
                    to.OnPortalExit();
                }
            }
            catch (System.Exception) { }
        }
        
        _objectsInTrigger.Clear();
    }

    /// <summary>
    /// Notifica tutti i teleportable (player e prop) che stanno usando questo portale
    /// come origine o destinazione. Da chiamare prima di Destroy().
    /// </summary>
    public void NotifyTeleportablesBeforeDestruction()
    {
        try
        {
            TeleportableObject[] allTeleportables = Object.FindObjectsByType<TeleportableObject>(FindObjectsSortMode.None);
            foreach (var to in allTeleportables)
            {
                try
                {
                    if (to == null || !to) continue;
                    
                    ITeleportStrategy strategy = to.GetStrategy();
                    if (strategy == null) continue;

                    if (strategy.IsCurrentToPortal(gameObject) || strategy.IsCurrentFromPortal(gameObject))
                    {
                        Debug.Log($"[PORTAL_LOGIC] Forcing {to.name} exit because portal ({name}) is about to be destroyed.");
                        to.OnPortalExit();
                    }
                }
                catch (System.Exception) { }
            }
        }
        catch (System.Exception) { }
    }
    
    /// <summary>
    /// Fallback: delega a NotifyTeleportablesBeforeDestruction.
    /// </summary>
    private void NotifyPlayersUsingThisAsDestination()
    {
        NotifyTeleportablesBeforeDestruction();
    }
}
