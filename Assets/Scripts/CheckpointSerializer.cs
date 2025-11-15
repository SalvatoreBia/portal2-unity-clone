using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public static class CheckpointSerializer
{
    [Serializable]
    public class SerializableObjSnapshot
    {
        public string     ID;
        public string     Name;
        public Vector3    Position;
        public Quaternion Rotation;
    }

    [Serializable]
    public class SerializableCheckpoint
    {
        public SerializableObjSnapshot       Player;
        public SerializableObjSnapshot       BluePortal;
        public SerializableObjSnapshot       OrangePortal;
        public List<SerializableObjSnapshot> Props = new();
    }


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

    public static void Save(string path, CheckpointSystem.CheckPoint cp)
    {
        var serial = ToSerializable(cp);
        string json = JsonUtility.ToJson(serial, true);
        File.WriteAllText(path, json);
        Debug.Log($"Checkpoint salvato in {path}");
    }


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
