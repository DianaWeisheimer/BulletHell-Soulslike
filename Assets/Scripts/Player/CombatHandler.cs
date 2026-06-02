using UnityEngine;
using UnityEngine.Animations.Rigging;
[System.Serializable]
public class CombatHandler
{
    private PlayerController movement;
    private float attackTime;
    public int comboIndex;

    public CombatHandler(PlayerController _movement)
    {
        movement = _movement;
    }

    public void Tick()
    {
        if (Time.deltaTime - attackTime > 2f)
        {
            comboIndex = 0;
        }
    }

    public void Attack(bool heavyAttack)
    {

            if (heavyAttack)
            {
                movement.core.character.stats.CheckStaminaCost(35);
                //movement.core.Character.equipment.CalculateWeaponDamage(50);
            }

            else
            {
                movement.core.character.stats.CheckStaminaCost(25);
                //movement.core.character.equipment.RightHand.CalculateDamage(movement.core.character.equipment.RightHand, movement.core.character);
            }

        movement.animator.SetTrigger("Attack" + (comboIndex + 1));
        //movement.animator.SetTrigger("Attack");
        //movement.animator.SetBool("HeavyAttack", heavyAttack);

            //GameEventsManager.instance.combatEvents.PlayerAttack();

            comboIndex++;
            attackTime = Time.time;

            if (comboIndex > 1)
            {
                comboIndex = 0;
            }
    }

    public void SetWeaponCollider(bool hehe, bool rightHand)
    {
        Character character = movement.core.character;
        ItemObject target = rightHand ? character.model.equippedWeapons[0] : character.model.equippedWeapons[1];

        if (hehe)
        {
            InventorySlot item = rightHand ? character.equipment.RightHand : character.equipment.LeftHand;

            if (target is WeaponObject weapon)
            {
                weapon.StartAttack(weapon.CalculateDamage(item, character));
            }
        }

        else
        {
            if (target is WeaponObject weapon)
            {
                weapon.StopAttack();
            }
        }
    }
}