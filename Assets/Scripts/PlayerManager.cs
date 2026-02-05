using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class PlayerManager : MonoBehaviour, IGameManager {
    
    [SerializeField] private GameObject _player;
    
    private FPSInput fpsInput;
    private PortalGunSway portalGunSway;

    public ManagerStatus status {get; private set;}
    
    public void Startup()
    {
        status = ManagerStatus.Started;
        
        // Auto-detect se non assegnati
        if (_player == null) _player = GameObject.FindWithTag("Player");
        if (_player != null)
        {
            if (fpsInput == null) fpsInput = _player.GetComponent<FPSInput>();
            if (portalGunSway == null) portalGunSway = _player.GetComponentInChildren<PortalGunSway>();
        }
    }

    public GameObject GetPlayer(){
        if(_player != null)
        {
            return _player;
        } else
        {
            _player = GameObject.FindWithTag("Player");
            if (_player == null) {
                Debug.LogError("Player not found!");
            }
            return _player;
        }
    }

    // ================= STATE MANAGEMENT =================

    // Chiamato da FPSInput quando raccoglie/lascia un oggetto
    public void SetHoldingObject(bool isHolding)
    {
        // Se stiamo tenendo un oggetto, l'arma va abbassata (Hold = false)
        // Se NON stiamo tenendo nulla, l'arma va alzata (Hold = true)
        if (portalGunSway != null)
        {
            portalGunSway.Hold(!isHolding);
        }
    }

    public bool IsHoldingObject()
    {
        return fpsInput != null && fpsInput.GetHeldObject() != null;
    }

    // ================= ANIMATION STATE PROXY =================
    public float MoveSpeed => fpsInput != null ? fpsInput.HorizontalSpeed : 0f;
    public bool IsJumping => fpsInput != null ? fpsInput.IsJumping : false;
    public bool IsGrounded => fpsInput != null ? fpsInput.IsGrounded : false;
    public bool IsFalling => fpsInput != null ? fpsInput.IsFalling : false;

    // ================= KILL LOGIC =================
    public void Kill()
    {
        if (Managers.GameMenu != null)
        {
            Managers.GameMenu.ShowGameOver();
        }
    }
}