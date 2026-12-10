using UnityEngine;
[CreateAssetMenu(fileName = "NewCharSheet", menuName = "Characters/Character Sheet")]

public class CharSheet : ScriptableObject
{
    [field: SerializeField] public Texture2D CharSheetTexture { get; private set; }
    
    public string characterName;
    public int maxHP;
    public int currentHP;

    //МОДИФИКАТОРЫ ХАРАКТЕРИСТИК
    public int strength;
    public int dexterity;
    public int constitution;
    public int intelligence;
    public int wisdom;
    public int charisma;

    public void Heal(int amount)
    {
        Debug.LogWarning($"Healing {characterName} for {amount} HP.");
        currentHP += amount;
        if (currentHP > maxHP)
        {
            currentHP = maxHP;
        }
    }

    public void GetDamage(int amount)
    {
        currentHP -= amount;
        if (currentHP < 0)
        {
            currentHP = 0;
        }
    }
}