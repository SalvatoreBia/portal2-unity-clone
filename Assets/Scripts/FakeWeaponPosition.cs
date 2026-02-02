using UnityEngine;

public class FakeWeaponPosition : MonoBehaviour
{
    [SerializeField] private Transform startPoint;
    [SerializeField] private Transform endPoint;

    [SerializeField] private Transform holdPoint;
    
    // Per ragionare in coordinate globali:
    // 1. Ruoto l'oggetto.
    // 2. Calcolo lo spostamento necessario affinché holdPoint vada su startPoint.
    void Update()
    {
        if (startPoint == null || endPoint == null || holdPoint == null) return;

        // 1. Rotazione: L'arma è lungo l'asse X, quindi dobbiamo ruotarla di -90 su Y
        Vector3 direction = (endPoint.position - startPoint.position).normalized;
        
        // Quaternion.LookRotation allinea Z con la direzione.
        // Se l'arma punta verso il giocatore (indietro), vuol dire che X è opposto alla direzione.
        // Ruotando di 90 su Y (invece di -90) allineiamo l'altro verso dell'asse X (o invertiamo la rotazione).
        Quaternion targetRotation = Quaternion.LookRotation(direction) * Quaternion.Euler(0, 90, 0);
        
        transform.rotation = targetRotation;

        // 2. Posizionamento (coordinate globali):
        // Vogliamo che holdPoint.position coincida con startPoint.position.
        // Attualmente l'arma è in transform.position e holdPoint è in holdPoint.position (già ruotato).
        // Il vettore da holdPoint a startPoint è (startPoint.position - holdPoint.position).
        // Spostiamo l'intero oggetto di questo vettore.
        
        Vector3 displacementParams = startPoint.position - holdPoint.position;
        transform.position += displacementParams;
    }
}
