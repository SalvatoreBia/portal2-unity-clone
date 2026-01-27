using UnityEngine;

public class MenuObjectMovement : MonoBehaviour
{
    [Header("Posizione (Fluttuazione)")]
    public float moveSpeed = 1f;        // Velocità generale movimento
    public float verticalDistance = 0.5f;   // Distanza su/giù
    public float horizontalDistance = 0.3f; // Distanza destra/sinistra

    [Header("Rotazione (Pendolo Z)")]
    public float rotationSpeed = 1f;    // Velocità dell'oscillazione
    public float maxRotationAngle = 30f; // Angolo massimo (es. 30 gradi)

    private Vector3 startPos;
    private Quaternion startRot;

    void Start()
    {
        // Memorizza posizione e rotazione iniziali per avere un punto di riferimento
        startPos = transform.position;
        startRot = transform.rotation;
    }

    void Update()
    {
        // 1. CALCOLO POSIZIONE
        float newY = startPos.y + Mathf.Sin(Time.time * moveSpeed) * verticalDistance;
        // Usiamo Cos per la X per sfasare il movimento rispetto alla Y (movimento circolare/ellittico)
        float newX = startPos.x + Mathf.Cos(Time.time * moveSpeed * 0.8f) * horizontalDistance;
        
        transform.position = new Vector3(newX, newY, startPos.z);


        // 2. CALCOLO ROTAZIONE Z
        // Calcola un angolo tra -30 e +30 usando il Seno
        float zAngle = Mathf.Sin(Time.time * rotationSpeed) * maxRotationAngle;

        // Applica la rotazione relativa alla rotazione di partenza.
        // Quaternion.Euler(0, 0, zAngle) crea una rotazione solo sull'asse Z.
        transform.rotation = startRot * Quaternion.Euler(0, 0, zAngle);
    }
}