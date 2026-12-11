using UnityEngine;

public class TargetInfo
{
    public Vector3 position;
    public EntityController enemy;
    public Vector3 direction;

    public TargetInfo(Vector3 pos, EntityController enemy, Vector3 dir)
    {
        this.position = pos;
        this.enemy = enemy;
        this.direction = dir;
    }

    public TargetInfo()
    {
        this.position = Vector3.zero;
        this.enemy = null;
        this.direction = Vector3.zero;
    }
}
