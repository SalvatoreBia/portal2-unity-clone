using UnityEngine;

/// <summary>
/// Partial class for FPSInput: handles collision events (FaithPlate wall unlock,
/// draggable object pushing), emancipation grill detection, and capsule helpers.
/// </summary>
public partial class FPSInput
{
    // ===================== COLLISION EVENTS =====================

    void OnCollisionEnter(Collision collision)
    {
        // Se lanciato dalla FaithPlate e tocchiamo qualcosa (muro), sblocca l'input
        if (_launchedByFaithPlate)
        {
            // Controlla se la collisione è prevalentemente orizzontale (muro)
            foreach (ContactPoint contact in collision.contacts)
            {
                // Se la normale è quasi orizzontale, è un muro
                if (Mathf.Abs(contact.normal.y) < WALL_NORMAL_THRESHOLD)
                {
                    _launchedByFaithPlate = false;
                    return;
                }
            }
        }
    }

    void OnCollisionStay(Collision collision)
    {
        // Se lanciato dalla FaithPlate e stiamo toccando qualcosa (muro), sblocca l'input
        if (_launchedByFaithPlate)
        {
            // Controlla se la collisione è prevalentemente orizzontale (muro)
            foreach (ContactPoint contact in collision.contacts)
            {
                // Se la normale è quasi orizzontale, è un muro
                if (Mathf.Abs(contact.normal.y) < WALL_NORMAL_THRESHOLD)
                {
                    _launchedByFaithPlate = false;
                    break;
                }
            }
        }

        // === Spinta oggetti draggable quando NON li stiamo tenendo in mano ===
        if (heldObj == null && (_inputX != 0 || _inputZ != 0))
        {
            GameObject otherObj = collision.gameObject;
            if (((1 << otherObj.layer) & draggableMask) != 0)
            {
                Rigidbody objRb = otherObj.GetComponent<Rigidbody>();
                if (objRb != null && !objRb.isKinematic)
                {
                    // Calcola direzione di spinta basata sul movimento del player
                    Vector3 pushDir = new Vector3(_inputX, 0f, _inputZ);
                    pushDir = transform.TransformDirection(pushDir);
                    pushDir.y = 0;
                    pushDir.Normalize();

                    // Applica forza all'oggetto proporzionale alla velocità del player
                    float pushForce = speed * PUSH_FORCE_MULTIPLIER;
                    objRb.AddForce(pushDir * pushForce, ForceMode.Force);
                }
            }
        }
    }

    // ===================== EMANCIPATION GRILL =====================

    public bool IsOnEmancipationGrill()
    {
        CapsuleCollider cc = (CapsuleCollider)_playerCollider;
        GetCapsulePoints(cc, out Vector3 point1, out Vector3 point2);
        
        return Physics.CheckCapsule(point1, point2, cc.radius, LayerMask.GetMask("EmancipationGrill"), QueryTriggerInteraction.Collide);
    }

    void GetCapsulePoints(CapsuleCollider cc, out Vector3 p1, out Vector3 p2)
    {
        float halfHeight = (cc.height /2f) - cc.radius;
        Vector3 direction = Vector3.up * halfHeight;

        p1 = cc.transform.position + cc.center + direction;
        p2 = cc.transform.position + cc.center - direction;
    }
}
