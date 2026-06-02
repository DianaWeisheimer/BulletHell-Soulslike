using UnityEngine;

[System.Serializable]
public class ItemStatBonus
{
    public StatBonus health;
    public StatBonus mana;
    public StatBonus stamina;
    public StatBonus vitality;
    public StatBonus endurance;
    public StatBonus arcane;
    public StatBonus strength;
    public StatBonus dexterity;
    public StatBonus physicalDefense;

    public ItemStatBonus()
    {
        health = new StatBonus(0, 0);
        mana = new StatBonus(0, 0);
        stamina = new StatBonus(0, 0);
        vitality = new StatBonus(0, 0);
        endurance = new StatBonus(0, 0);
        arcane = new StatBonus(0, 0);
        strength = new StatBonus(0, 0);
        dexterity = new StatBonus(0, 0);
        physicalDefense = new StatBonus(0, 0);
    }

    public void AddBonus(ItemStatBonus bonus)
    {
        health.Add(bonus.health);
        mana.Add(bonus.mana);
        stamina.Add(bonus.stamina);
        vitality.Add(bonus.vitality);
        endurance.Add(bonus.endurance);
        arcane.Add(bonus.arcane);
        strength.Add(bonus.strength);
        dexterity.Add(bonus.dexterity);
        physicalDefense.Add(bonus.physicalDefense);
    }
}
