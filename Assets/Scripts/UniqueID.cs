using UnityEngine;

// ID persistente per il serializzatore dei checkpoint.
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

    /// <summary>
    /// Ensures an ID is generated in the Editor when the component is added or modified.
    /// </summary>
    private void OnValidate()
    {
        if (string.IsNullOrEmpty(_id))
        {
            _id = System.Guid.NewGuid().ToString();
        }
    }
}

