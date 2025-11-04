using UnityEngine;
using Unity.VisualScripting;

public class PortalTeleport : MonoBehaviour
{
    // Aumentato per un cooldown reale, 0.0002s è troppo poco
    [SerializeField]
    private float _teleportCooldown = 0.1f; 
    
    // Distanza "prima" del portale per far scattare il teletrasporto
    [SerializeField]
    private float _teleportGraceDistance = 0.5f; 

    private float _nextTeleportTime = 0f;
    private PortalLogic _portalLogic;
    private GameObject _parentPortal;

    private GameObject _player;
    private Vector3 _lastPlayerPosition;

    void Start()
    {
        _parentPortal = transform.root.gameObject;
        _portalLogic = GetComponentInParent<PortalLogic>();

        if (_portalLogic == null)
        {
            Debug.LogError("PortalTeleport: Cannot find PortalLogic component in parents!", this);
            enabled = false;
        }
    }

    void LateUpdate()
    {
        if (_player == null) return;
        _lastPlayerPosition = _player.transform.position;
    }

    void OnTriggerStay(Collider other)
    {
        if (_player == null || other.gameObject != _player) return;
        if (Time.time < _nextTeleportTime) return;
        if (!_portalLogic.IsActive()) return;

        Vector3 localPosNow = transform.InverseTransformPoint(_player.transform.position);
        Vector3 localPosLast = transform.InverseTransformPoint(_lastPlayerPosition);

        float currentPlayerDot = localPosNow.z;
        float lastPlayerDot = localPosLast.z;

        // --- CORREZIONE LOGICA PRINCIPALE ---
        // Controlliamo l'ATTRAVERSAMENTO di un "piano virtuale" posto a _teleportGraceDistance
        // La tua logica (lastPlayerDot > currentPlayerDot) è vera ad ogni frame di movimento
        // e causa teletrasporti multipli e imprevedibili.
        // Questa logica è vera SOLO per UN frame, al momento dell'attraversamento.
        if (currentPlayerDot < _teleportGraceDistance && lastPlayerDot >= _teleportGraceDistance)
        {
            GameObject otherPortal = _portalLogic.GetOtherPortal();
            if (otherPortal == null)
            {
                Debug.LogWarning("Portal is not linked to another portal.", this);
                return;
            }
            
            Teleport(_player, otherPortal);

            // Imposta il cooldown sul portale di USCITA per evitare il ping-pong
            PortalTeleport otherPortalTeleporter = otherPortal.GetComponentInChildren<PortalTeleport>();
            if(otherPortalTeleporter != null)
            {
                otherPortalTeleporter.SetCooldown();
            }
        }
    }

    private void Teleport(GameObject objectToTeleport, GameObject toPortal)
    {
        GameObject fromPortal = _portalLogic.gameObject;

        Rigidbody rb = objectToTeleport.GetComponent<Rigidbody>();
        if (rb == null) return;

        // --- QUESTA MATEMATICA È CORRETTA ---
        // (E la causa del tuo bug "diagonale" non è qui)
        Quaternion src = Quaternion.LookRotation(-fromPortal.transform.forward, fromPortal.transform.up);
        Quaternion dst = Quaternion.LookRotation(toPortal.transform.forward, toPortal.transform.up);
        Quaternion delta = dst * Quaternion.Inverse(src);

        Vector3 localPosition = fromPortal.transform.InverseTransformPoint(objectToTeleport.transform.position);

        const float epsilon = 0.05f; // Mantenuto piccolo
        localPosition = new Vector3(
            -localPosition.x,
            localPosition.y,
            -localPosition.z + epsilon
        );

        Vector3 newPosition = toPortal.transform.TransformPoint(localPosition);
        Quaternion newRotation = delta * objectToTeleport.transform.rotation;

        // --- CORREZIONE VELOCITÀ ---
        // Il tuo tentativo di salvare "yVelocity" era un "cerotto"
        // per un sintomo. Il "saltino" verticale è causato dallo stesso
        // problema di assi non allineati che causa l'offset diagonale.
        // Risolvendo il problema degli assi, questa singola linea 
        // trasformerà correttamente la velocità.
        
        objectToTeleport.transform.SetPositionAndRotation(newPosition, newRotation);
        Physics.SyncTransforms();

        rb.linearVelocity = delta * rb.linearVelocity;
        rb.angularVelocity = delta * rb.angularVelocity;
    }
    
    public void SetPlayer(GameObject obj)
    {
        _player = obj;
        if (obj != null)
        {
            _lastPlayerPosition = obj.transform.position;
        }
    }

    public void SetCooldown()
    {
        _nextTeleportTime = Time.time + _teleportCooldown;
    }
}