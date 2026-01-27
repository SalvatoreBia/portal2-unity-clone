using UnityEngine;

public class QuitGame : MonoBehaviour
{
    public void Exit()
    {
        // Questo chiude l'applicazione buildata (exe, apk, ecc.)
        Application.Quit();

        // Questo serve solo per vedere se funziona mentre sei nell'Editor di Unity
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #endif

        Debug.Log("Il gioco è stato chiuso!");
    }
}