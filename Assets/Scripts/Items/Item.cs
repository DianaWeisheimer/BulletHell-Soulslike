using UnityEngine;

public enum ItemCategory
{
    Weapon,
    Consumable,
    Material,
    Quest
}
[CreateAssetMenu(fileName = "Item", menuName = "Scriptable Objects/Item")]
public class Item : ScriptableObject
{
    public string itemName;
    public bool stackable;
    public ItemCategory itemCategory;
}
