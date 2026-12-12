using UnityEngine;

public abstract class EntityController : MonoBehaviour, IHealth, IStats
{
    [SerializeField] private CharSheet characterSheet;

    [SerializeField] private int _currentHP;
    [SerializeField] private int _maxHP;
    [SerializeField] private int _dexterity;

    public event System.Action<int, int> OnHealthChanged;


    protected virtual void Awake()
    {
        _currentHP = characterSheet.currentHP;
        _maxHP = characterSheet.maxHP;

        // characterSheet = Instantiate(characterSheet);
    }

    // удар или заклинание: может начать бой (аггро добавляет override у врага)
    public virtual void TakeDamage(int amount)
    {
        ApplyDamage(amount);
    }

    // урон от эффектов (яд и т.п.): боя не начинает
    public void TakeEffectDamage(int amount)
    {
        ApplyDamage(amount);
    }

    private void ApplyDamage(int amount)
    {
        _currentHP = Mathf.Max(0, GetHealth() - amount);
        NotifyHealthChanged();

        Combatant c = GetComponent<Combatant>();
        if (c != null) c.CheckDeath();   // сначала бой узнаёт о смерти

        ProcessZeroHP();                 // потом убираем объект
    }

    protected virtual void ProcessZeroHP()
    {
        if (GetHealth() <= 0)
        {
            Destroy(gameObject);
        }
    }

    public void Heal(int amount)
    {
        Debug.LogWarning($"Healing {gameObject.name} for {amount} HP.");
        _currentHP = Mathf.Min(_maxHP, GetHealth() + amount);
        NotifyHealthChanged();
    }

    protected void NotifyHealthChanged()
    {
        OnHealthChanged?.Invoke(GetHealth(), _maxHP);
    }

    public int GetHealth()
    {
        return _currentHP;
    }

    public int GetMaxHealth()
    {
        return _maxHP;
    }

    public int GetDexterity()
    {
        return characterSheet.dexterity;
    }

    /// <summary>Задать максимум здоровья (и вылечить до него). Например, слабые враги из улья.</summary>
    public void OverrideMaxHealth(int maxHP)
    {
        _maxHP = Mathf.Max(1, maxHP);
        _currentHP = _maxHP;
        NotifyHealthChanged();
    }
}
