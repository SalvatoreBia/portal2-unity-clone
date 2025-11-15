using UnityEngine;

public class UniqueID : MonoBehaviour
{
    [SerializeField] private string _id;

    public string ID => _id;

    private void Awake()
    {
        if (string.IsNullOrEmpty(_id))
        {
            _id = System.Guid.NewGuid().ToString();
        }
    }

    private void OnValidate()
    {
        if (string.IsNullOrEmpty(_id))
        {
            _id = System.Guid.NewGuid().ToString();
        }
    }
}
