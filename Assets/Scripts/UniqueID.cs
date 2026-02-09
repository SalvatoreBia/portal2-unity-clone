using UnityEngine;

/// <summary>
/// Provides a persistent unique identifier for a GameObject.
/// Used by systems like the checkpoint serializer to track objects across save/load cycles.
/// </summary>
public class UniqueID : MonoBehaviour
{
    /// <summary> The unique identifier string. </summary>
    [SerializeField] private string _id;

    /// <summary> Gets the unique identifier. </summary>
    public string ID => _id;

    /// <summary>
    /// Ensures an ID is generated if missing when the script wakes up.
    /// </summary>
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

