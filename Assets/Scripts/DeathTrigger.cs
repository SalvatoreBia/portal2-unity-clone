using UnityEngine;

public class DeathTrigger : MonoBehaviour
{

    void OnTriggerEnter(Collider other)
    {
        GameObject obj = other.gameObject;
        if (obj.name.ToLower() == "player")
        {
            FPSInput fpsInput = obj.GetComponent<FPSInput>();
            fpsInput.Stop();
        }
    }

}
