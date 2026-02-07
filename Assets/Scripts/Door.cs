using UnityEngine;

public class Door : MonoBehaviour
{
    public Transform leftDoor;
    public Transform rightDoor;
    
    [Tooltip("Distance the doors slide open along the local X axis")]
    public float openDistance = 1.0f;
    public float speed = 5.0f;

    private Vector3 _initialLeftPos;
    private Vector3 _initialRightPos;
    private bool _isOpen;

    [Header("Audio")]
    [SerializeField] private SoundSource _soundSource;

    void Start()
    {
        if (leftDoor) _initialLeftPos = leftDoor.localPosition;
        if (rightDoor) _initialRightPos = rightDoor.localPosition;
    }

    void Update()
    {
        if (leftDoor && rightDoor)
        {
            Vector3 targetLeft = _isOpen ? _initialLeftPos - Vector3.right * openDistance : _initialLeftPos;
            Vector3 targetRight = _isOpen ? _initialRightPos + Vector3.right * openDistance : _initialRightPos;

            leftDoor.localPosition = Vector3.Lerp(leftDoor.localPosition, targetLeft, Time.deltaTime * speed);
            rightDoor.localPosition = Vector3.Lerp(rightDoor.localPosition, targetRight, Time.deltaTime * speed);
        }
    }

    public void Toggle(bool b)
    {
        if (b) Open();
        else Close();
    }

    public void Open()
    {
        if (_isOpen) return;
        _isOpen = true;
        _soundSource?.PlayOneShot();
    }

    public void Close()
    {
        if (!_isOpen) return;
        _isOpen = false;
        _soundSource?.PlayOneShot();
    }
}
