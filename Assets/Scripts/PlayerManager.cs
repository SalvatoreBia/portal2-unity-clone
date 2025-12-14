using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class PlayerManager : MonoBehaviour, IGameManager {
    
    [SerializeField] private GameObject _player;
    public ManagerStatus status {get; private set;}
    public void Startup()
    {
        status = ManagerStatus.Started;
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
}