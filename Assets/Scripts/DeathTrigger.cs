using UnityEngine;

public class DeathTrigger : MonoBehaviour
{

    void OnTriggerEnter(Collider other)
    {
        GameObject obj = other.gameObject;
        if (obj.name.ToLower() == "player")
        {
            if (Managers.Player != null)
            {
                Managers.Player.Kill();
            }
        }
    }
}
