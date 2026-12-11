using UnityEngine;

public class HealthComponent : MonoBehaviour
{
    public event System.Action<int, int> OnDamaged;
    public event System.Action<int, int> OnDied;
}
