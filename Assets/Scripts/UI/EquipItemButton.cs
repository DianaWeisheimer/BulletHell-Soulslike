using UnityEngine;

public class EquipItemButton : MonoBehaviour
{
    public CharacterCore core;
    public InventorySlot slot;

    public void Equip()
    {
        if(!core || slot.item == null) return;

        if(core.character.equipment.GetSlot(EquipSlots.RightHand).item != null)
        {
            core.character.equipment.UnequipItem(EquipSlots.RightHand);
        }

        else
        {
            core.character.equipment.EquipItem(slot, EquipSlots.RightHand);
        }
    }
}
