using UnityEngine;

public class PickupSystem : MonoBehaviour
{
    [Header("References")]
    public Transform cam;         // La camera del player
    public Transform holdPoint;   // Il punto davanti alla camera dove tenere il cubo

    [Header("Settings")]
    public float grabDistance = 3f;
    public float throwForce = 12f;
    public LayerMask grabbableMask;

    private IGrabbable held;
    private Rigidbody heldRB;

    void Update()
    {
        // Premi E per prendere o rilasciare
        if (Input.GetKeyDown(KeyCode.E))
        {
            if (held == null)
                TryGrab();
            else
                Release(false); // rilascio normale
        }

        // (Opzionale) Click destro per lanciare
        if (Input.GetMouseButtonDown(1) && held != null)
        {
            Release(true); // rilascio con lancio
        }
    }

    void TryGrab()
    {
        Ray ray = new Ray(cam.position, cam.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, grabDistance, grabbableMask, QueryTriggerInteraction.Ignore))
        {
            var g = hit.collider.GetComponentInParent<IGrabbable>();
            if (g != null && g.CanBeGrabbed)
            {
                g.OnGrab(holdPoint);
                held = g;
                heldRB = hit.collider.attachedRigidbody;
            }
        }
    }

    void Release(bool throwIt)
    {
        Vector3 v = throwIt ? cam.forward * throwForce : Vector3.zero;
        held.OnRelease(v);
        held = null;
        heldRB = null;
    }
}
