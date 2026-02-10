using UnityEngine;

[RequireComponent(typeof(Collider))]
public class VictoryTrigger : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (Managers.GameMenu != null)
            {
                Managers.GameMenu.ShowLevelComplete();
            }
        }
    }
}

