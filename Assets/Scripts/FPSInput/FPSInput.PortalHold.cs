using UnityEngine;

/// <summary>
/// Partial class for FPSInput: handles portal-hold logic (Valve-style),
/// remote hold anchoring, and hold state transfer through portals.
/// </summary>
public partial class FPSInput
{
    // ===================== PORTAL HOLD (BEGIN / END) =====================

    public void BeginPortalHold(GameObject newHeldObj, Transform portalHoldArea, Transform portalRotationSource)
    {
        if (newHeldObj == null) return;

        heldObj = newHeldObj;
        heldObjRb = newHeldObj.GetComponent<Rigidbody>();

        if (heldObjRb != null)
        {
            heldObjRb.useGravity = false;
            heldObjRb.linearDamping = 10f;
            heldObjRb.constraints = RigidbodyConstraints.FreezeRotation;
        }

        Collider objCol = newHeldObj.GetComponent<Collider>();
        if (_playerCollider != null && objCol != null)
        {
            Physics.IgnoreCollision(_playerCollider, objCol, true);
        }

        TeleportableObject teleportable = newHeldObj.GetComponent<TeleportableObject>();
        if (teleportable != null)
        {
            teleportable.isHeld = true;
        }

        _activeHoldArea = portalHoldArea != null ? portalHoldArea : holdArea;
        _activeRotationSource = portalRotationSource != null ? portalRotationSource : transform;
        _portalHoldActive = true;

        if (Managers.Player != null && Managers.Player is PlayerManager pm)
        {
            pm.SetHoldingObject(true);
        }
    }

    public void EndPortalHold()
    {
        if (!_portalHoldActive) return;

        _activeHoldArea = holdArea;
        _activeRotationSource = transform;
        _portalHoldActive = false;
        
        // Reset Remote Anchor
        _remoteHoldAnchorObj.SetActive(false);
        _currentSourcePortal = null;
        _currentDestPortal = null;
    }

    /// <summary>
    /// Restituisce true se stiamo tenendo un oggetto attraverso un portale (remote hold).
    /// </summary>
    public bool IsRemoteHoldActive()
    {
        return _portalHoldActive && _remoteHoldAnchorObj != null && _remoteHoldAnchorObj.activeSelf;
    }

    // ===================== TRANSFER REMOTE HOLD =====================

    /// <summary>
    /// Chiamato quando un oggetto tenuto attraverso il portale (remote hold) completa
    /// l'attraversamento del portale e arriva dalla nostra parte.
    /// Questo trasferisce la presa al nuovo oggetto e disattiva il remote hold.
    /// </summary>
    public void TransferRemoteHoldToLocal(GameObject newObj)
    {
        if (!_portalHoldActive) return;

        // L'oggetto precedente viene distrutto dalla PropTeleportStrategy
        // Prendi il nuovo oggetto normalmente
        heldObj = newObj;
        heldObjRb = newObj.GetComponent<Rigidbody>();

        if (heldObjRb != null)
        {
            heldObjRb.useGravity = false;
            heldObjRb.linearDamping = 10f;
            heldObjRb.constraints = RigidbodyConstraints.FreezeRotation;
        }

        // Ignora collisioni
        Collider objCol = newObj.GetComponent<Collider>();
        if (_playerCollider != null && objCol != null)
        {
            Physics.IgnoreCollision(_playerCollider, objCol, true);
        }

        TeleportableObject teleportable = newObj.GetComponent<TeleportableObject>();
        if (teleportable != null)
        {
            teleportable.isHeld = true;
        }

        // Ora l'oggetto è dalla nostra parte, torna alla holdArea normale
        _activeHoldArea = holdArea;
        _activeRotationSource = transform;
        _portalHoldActive = false;
        
        // Reset Remote Anchor
        _remoteHoldAnchorObj.SetActive(false);
        _currentSourcePortal = null;
        _currentDestPortal = null;
        
        // Reset Valve-style state
        _heldObjectOnOppositeSide = false;
        _heldObjectPortal = null;
    }

    // ===================== VALVE-STYLE PORTAL HOLD API =====================
    // Queste funzioni implementano il sistema di Portal di Valve per il tracking
    // degli oggetti che attraversano i portali mentre sono tenuti in mano.

    /// <summary>
    /// Chiamato quando un oggetto tenuto in mano attraversa un portale.
    /// Toggle lo stato "opposite side" come fa Portal di Valve.
    /// </summary>
    /// <param name="portal">Il portale attraversato (entrata se oggetto va via, uscita se torna)</param>
    public void ToggleHeldObjectOnOppositeSide(GameObject portal)
    {
        _heldObjectOnOppositeSide = !_heldObjectOnOppositeSide;
        
        if (_heldObjectOnOppositeSide)
        {
            _heldObjectPortal = portal;
            Debug.Log($"[FPSInput] Held object now on OPPOSITE side. Portal: {portal?.name}");
        }
        else
        {
            _heldObjectPortal = null;
            Debug.Log("[FPSInput] Held object now on SAME side as player.");
        }
    }

    /// <summary>
    /// Chiamato quando il PLAYER attraversa un portale mentre tiene un oggetto.
    /// </summary>
    /// <param name="exitPortal">Il portale di USCITA del player</param>
    public void OnPlayerTeleportedWithHeldObject(GameObject exitPortal)
    {
        if (heldObj == null) return;

        _heldObjectOnOppositeSide = !_heldObjectOnOppositeSide;

        if (_heldObjectOnOppositeSide)
        {
            // Il player ha attraversato, ma l'oggetto è rimasto indietro
            // Il portale di riferimento è quello di USCITA (il linked portal)
            _heldObjectPortal = exitPortal;
            Debug.Log($"[FPSInput] Player teleported. Held object stayed behind. Portal: {exitPortal?.name}");
        }
        else
        {
            // Player e oggetto sono di nuovo dalla stessa parte
            _heldObjectPortal = null;
            Debug.Log("[FPSInput] Player teleported. Held object back on same side.");
            
            // Aggiorna la posizione dell'oggetto per evitare compenetrazioni
            SnapHeldObjectToHoldArea();
        }
    }

    /// <summary>
    /// Restituisce true se l'oggetto tenuto è dall'altra parte di un portale rispetto al player.
    /// </summary>
    public bool IsHeldObjectOnOppositeSide()
    {
        return _heldObjectOnOppositeSide && heldObj != null;
    }

    /// <summary>
    /// Restituisce il portale che "connette" player e oggetto quando sono su lati opposti.
    /// </summary>
    public GameObject GetHeldObjectPortal()
    {
        return _heldObjectPortal;
    }

    /// <summary>
    /// Forza l'oggetto tenuto alla posizione del holdArea, usato dopo teleport.
    /// </summary>
    private void SnapHeldObjectToHoldArea()
    {
        if (heldObj == null || heldObjRb == null) return;
        
        heldObjRb.MovePosition(holdArea.position);
        heldObjRb.MoveRotation(holdArea.rotation);
    }

    /// <summary>
    /// Trasferisce la presa a un nuovo oggetto senza perdere lo stato di hold.
    /// Usato quando l'oggetto viene "clonato" attraverso il portale.
    /// NON distrugge l'oggetto precedente - questo deve essere fatto dal chiamante.
    /// </summary>
    public void TransferHoldToNewObject(GameObject newObj)
    {
        if (newObj == null) return;

        // Rimuovi collisioni ignorate dal vecchio oggetto
        if (heldObj != null)
        {
            Collider oldCol = heldObj.GetComponent<Collider>();
            if (_playerCollider != null && oldCol != null)
            {
                Physics.IgnoreCollision(_playerCollider, oldCol, false);
            }
        }

        // Aggiorna riferimenti
        heldObj = newObj;
        heldObjRb = newObj.GetComponent<Rigidbody>();

        if (heldObjRb != null)
        {
            heldObjRb.useGravity = false;
            heldObjRb.linearDamping = 10f;
            heldObjRb.constraints = RigidbodyConstraints.FreezeRotation;
        }

        // Ignora collisioni con il nuovo oggetto
        Collider objCol = newObj.GetComponent<Collider>();
        if (_playerCollider != null && objCol != null)
        {
            Physics.IgnoreCollision(_playerCollider, objCol, true);
        }

        TeleportableObject teleportable = newObj.GetComponent<TeleportableObject>();
        if (teleportable != null)
        {
            teleportable.isHeld = true;
        }
        
        Debug.Log($"[FPSInput] Hold transferred to new object: {newObj.name}");
    }

    /// <summary>
    /// Reset completo dello stato di portal hold. Usato per cleanup.
    /// </summary>
    public void ResetPortalHoldState()
    {
        _heldObjectOnOppositeSide = false;
        _heldObjectPortal = null;
        _portalHoldActive = false;
        _activeHoldArea = holdArea;
        _activeRotationSource = transform;
        
        if (_remoteHoldAnchorObj != null)
        {
            _remoteHoldAnchorObj.SetActive(false);
        }
        _currentSourcePortal = null;
        _currentDestPortal = null;
    }
}
