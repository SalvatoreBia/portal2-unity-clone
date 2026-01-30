using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public class LoadingTitle : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        TMP_Text textComponent = GetComponent<TMP_Text>();
        if (textComponent != null)
        {
            textComponent.text = SceneManager.GetActiveScene().name;
        }
        else
        {
            Debug.LogError("LoadingTitle: No TextMeshPro component found on this object!");
        }
    }
}
