using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// <summary>
/// Static utility class responsible for serializing and deserializing game checkpoints to and from JSON files.
/// </summary>
public static class CheckpointSerializer
{
    /// <summary>
    /// Represents a serializable snapshot of a game object's state.
    /// </summary>
    [Serializable]
    public class SerializableObjSnapshot
    {
        /// <summary> Unique identifier for the object. </summary>
        public string ID;
        /// <summary> Name of the game object. </summary>
        public string Name;
        /// <summary> World position of the object. </summary>
        public Vector3 Position;
        /// <summary> World rotation of the object. </summary>
        public Quaternion Rotation;
    }

    /// <summary>
    /// Root object for serializing a complete game checkpoint.
    /// </summary>
    [Serializable]
    public class SerializableCheckpoint
    {
        /// <summary> Snapshot of the player's state. </summary>
        public SerializableObjSnapshot Player;
        /// <summary> Snapshot of the blue portal's state. </summary>
        public SerializableObjSnapshot BluePortal;
        /// <summary> Snapshot of the orange portal's state. </summary>
        public SerializableObjSnapshot OrangePortal;
        /// <summary> List of snapshots for all props in the scene. </summary>
        public List<SerializableObjSnapshot> Props = new();
    }

    /// <summary>
    /// Converts a runtime CheckPoint object to its serializable equivalent.
    /// </summary>
    /// <param name="cp">The runtime CheckPoint to convert.</param>
    /// <returns>A SerializableCheckpoint object ready for JSON conversion.</returns>
    public static SerializableCheckpoint ToSerializable(CheckpointSystem.CheckPoint cp)
    {
        var serial = new SerializableCheckpoint
        {
            Player = ToSerializable(cp.Player),
            BluePortal = ToSerializable(cp.BluePortal),
            OrangePortal = ToSerializable(cp.OrangePortal),
            Props = cp.Props.Select(ToSerializable).ToList()
        };

        return serial;
    }

    /// <summary>
    /// Converts a runtime ObjSnapshot to its serializable equivalent.
    /// </summary>
    /// <param name="snap">The runtime ObjSnapshot to convert.</param>
    /// <returns>A SerializableObjSnapshot object.</returns>
    private static SerializableObjSnapshot ToSerializable(CheckpointSystem.ObjSnapshot snap)
    {
        string id = "";
        string name = "";
        
        if (snap.Obj != null)
        {
            name = snap.Obj.name;
            if (snap.Obj.TryGetComponent<UniqueID>(out var uniqueID))
            {
                id = uniqueID.ID;
            }
        }

        return new SerializableObjSnapshot
        {
            ID = id,
            Name = name,
            Position = snap.Pos,
            Rotation = snap.Rot
        };
    }

    /// <summary>
    /// Serializes a CheckPoint object to a JSON file at the specified path.
    /// </summary>
    /// <param name="path">The file path to save to.</param>
    /// <param name="cp">The runtime CheckPoint to save.</param>
    public static void Save(string path, CheckpointSystem.CheckPoint cp)
    {
        var serial = ToSerializable(cp);
        string json = JsonUtility.ToJson(serial, true);
        File.WriteAllText(path, json);
        Debug.Log($"Checkpoint saved at {path}");
    }

    /// <summary>
    /// Deserializes a SerializableCheckpoint from a JSON file at the specified path.
    /// </summary>
    /// <param name="path">The file path to load from.</param>
    /// <returns>The deserialized SerializableCheckpoint, or null if the file doesn't exist.</returns>
    public static SerializableCheckpoint Load(string path)
    {
        if (!File.Exists(path))
        {
            Debug.LogWarning($"Checkpoint file not found: {path}");
            return null;
        }

        string json = File.ReadAllText(path);
        var cp = JsonUtility.FromJson<SerializableCheckpoint>(json);
        return cp;
    }
}
