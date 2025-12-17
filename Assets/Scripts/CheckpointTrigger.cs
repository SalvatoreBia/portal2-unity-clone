using System.Collections.Generic;
using UnityEngine;

public class CheckpointTrigger : MonoBehaviour
{
    private bool _triggered = false;

    [SerializeField] private List<GameObject> _currentProps;

    void OnTriggerEnter(Collider other)
    {
        GameObject obj = other.gameObject;
        GameObject player = Managers.Player.GetPlayer();
        if (obj != player) return;

        if (!_triggered)
        {
            PlayerCheckpoint cp = player.GetComponent<PlayerCheckpoint>();
            cp.UpdateCheckpoint(_currentProps);

            _triggered = true;
        }
    }
}
