using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

public class PortalLogic : MonoBehaviour
{
    [SerializeField]
    private GameObject player;

    private bool isBluePortal;

    private GameObject otherPortal;


    void Start()
    {
        // per ruotare bene le camere dei rispettivi portali,
        // abbiamo bisogno di sapere su quale dei due portali sta runnando
        // l'istanza dello script.
        isBluePortal = this.gameObject.CompareTag("BluePortalTag");

        // una volta che sappiamo in quale portale ci troviamo,
        // identifichiamo l'altro portale, su cui poi applicheremo le rotazioni
        // alla rispettiva camera
        otherPortal = GameObject.FindWithTag(
            isBluePortal ? "OrangePortalTag" : "BluePortalTag"
        );

    }

    void Update()
    {
        // qui stiamo calcolando l'angolo tra il punto che identifica il giocatore
        // e l'asse z (blu) del portale. InverseTransformPoint prende il vettore
        // del player, espresso in coordinate globali, e lo converte nelle coordinate
        // locali (immagina un vettore che parte dal centro del portale e arriva fino
        // alla capsula).
        Vector3 toPlayerLocal = transform.InverseTransformPoint(player.transform.position);
        toPlayerLocal.y = 0f;

        float horizontalAngle = Vector3.SignedAngle(Vector3.forward, toPlayerLocal, Vector3.up);

        // setto il nuovo angolo della camera a horizontalAngle gradi
        // posso semplicemente settare poiché se vedi entrambi i portali hanno stesso
        // orientamento del sistema di coordinate locale
        Camera otherCamera = otherPortal.GetComponentInChildren<Camera>();
        otherCamera.transform.localRotation = Quaternion.Euler(0f, horizontalAngle, 0f);

        // infine, per far si che le distanze degli oggetti rimangano coerenti, devo spostare
        // la camera dell'altro portale indietro. Di quanto? prendo il vettore toPlayerLocal e lo inverto
        Vector3 otherCameraLocalMovement = new Vector3(-toPlayerLocal.x, -toPlayerLocal.y, -toPlayerLocal.z);
        Vector3 otherCameraMovement = otherPortal.transform.TransformPoint(otherCameraLocalMovement);
        otherCamera.transform.position = otherCameraMovement;
    }
}
