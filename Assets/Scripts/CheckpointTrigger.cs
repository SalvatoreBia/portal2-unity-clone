using UnityEngine;

public class CheckpointTrigger : MonoBehaviour
{
    private bool _triggered = false;

    void OnTriggerEnter()
    {
        if (!_triggered)
        {
            CheckpointSystem.Instance.UpdateLastCheckpoint();
            _triggered = true;
        }
    }
}
