using UnityEngine;

public class MouseLook : MonoBehaviour
{
    public enum RotAxis
    {
        MouseXandY = 0,
        MouseX = 1,
        MouseY = 2
    }

    public RotAxis axes = RotAxis.MouseXandY;
    public float sensHor = 9.0f;
    public float sensVer = 9.0f;
    public float minVert = -80;
    public float maxVert = 80;
    private float _rotX = 0;

    private bool _dead;

    void Start()
    {
        Rigidbody body = GetComponent<Rigidbody>();
        if (body != null)
            body.freezeRotation = true; // this avoid physics interaction
                                        // you can only use the mouse to move it

        _dead = false;
    }

    void Update()
    {
        if (_dead) return;
        
        if (axes == RotAxis.MouseX)
        {
            transform.Rotate(0, Input.GetAxis("Mouse X") * sensHor, 0);
        }
        else if (axes == RotAxis.MouseY)
        {
            _rotX -= Input.GetAxis("Mouse Y") * sensVer;
            _rotX = Mathf.Clamp(_rotX, minVert, maxVert);

            float rotY = transform.localEulerAngles.y;

            transform.localEulerAngles = new Vector3(_rotX, rotY, 0);
        }
        else
        {
            _rotX -= Input.GetAxis("Mouse Y") * sensVer;
            _rotX = Mathf.Clamp(_rotX, minVert, maxVert);

            float delta = Input.GetAxis("Mouse X") * sensHor;
            float rotY = transform.localEulerAngles.y + delta;

            transform.localEulerAngles = new Vector3(_rotX, rotY, 0);
        }

    }

    public void SetPitch(float pitchDegrees)
    {
        if (axes == RotAxis.MouseX) return;

        _rotX = Mathf.Clamp(pitchDegrees, minVert, maxVert);

        Vector3 localEuler = transform.localEulerAngles;
        localEuler.x = _rotX;
        localEuler.z = 0f;
        transform.localEulerAngles = localEuler;
    }

    public void Stop()
    {
        _dead = true;
    }
    
    public void Resume()
    {
        _dead = false;
    }
}
