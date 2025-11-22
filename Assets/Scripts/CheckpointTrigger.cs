using System.Collections.Generic;
using UnityEngine;

public class CheckpointTrigger : MonoBehaviour
{
    private bool _triggered = false;

    [SerializeField] private GameObject _player;
    [SerializeField] private List<GameObject> _currentProps;

    void OnTriggerEnter(Collider other)
    {
        GameObject obj = other.gameObject;
        if (obj != _player) return;

        if (!_triggered)
        {
            PlayerCheckpoint cp = _player.GetComponent<PlayerCheckpoint>();
            cp.UpdateCheckpoint(_currentProps);

            _triggered = true;
        }
    }
}
