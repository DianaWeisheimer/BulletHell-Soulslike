using System;
using UnityEngine;

[System.Serializable]
public class InventorySlot
{
    public Item item;
    public int stackAmmount;

    public InventorySlot(Item item, int stackAmmount)
    {
        this.item = item;
        this.stackAmmount = stackAmmount;
    }

    public ItemStatBonus GetStatBonuses()
    {
        if (item == null) return new ItemStatBonus();
        if (item is WeaponItem weapon) return weapon.statBonus;
        // outros tipos de item aqui no futuro
        return new ItemStatBonus();
    }
}
