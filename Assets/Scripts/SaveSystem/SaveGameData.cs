using UnityEngine;
using System;


[Serializable] public class SaveGameData
{
    public int slotIndex;

    public string sceneName;

    public string levelName;

    public float playTimeSeconds;

    public long lastSavedDate;

    public bool hasPlayerPosition;

    public Vector3 playerPosition;

    public Quaternion playerRotation;
}
