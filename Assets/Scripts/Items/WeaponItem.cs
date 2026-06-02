using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum WeaponCategory
{
    Partisan, Sword, Axe, Greatsword
}

[CreateAssetMenu(fileName = "NewWeapon", menuName = "Item/New Weapon")]
public class WeaponItem : EquipmentItem
{
    public WeaponObject weaponObject;
    public AnimatorOverrideController animations;
    public Vector2 physicalDamage;
    public Vector2 trueDamage;
    public float critChance;
    public float scaleStrength;
    public float scaleDexterity;
    public WeaponCategory category;
    //public List<OnHitEffectSO> critEffects;
}
