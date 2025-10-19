using UnityEngine;

public interface IGrabbable
{
    void OnGrab(Transform holder);
    void OnRelease(Vector3 throwVelocity);
    bool CanBeGrabbed { get; }
}
