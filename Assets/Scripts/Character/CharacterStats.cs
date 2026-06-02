using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum StatType
{
    Health, Mana, Stamina, Vitality, Endurance, Arcane, Strength, Dexterity, Umbra, Lumen,
    PhysicalDefense,
}

[System.Serializable]
public class CharacterStats
{
    public List<ItemStatBonus> itemStatBonus;
    public LevelingSystem levelingSystem;
    public CharacterCore core;

    [SerializeField]
    private int level;

    private int xp;

    //public LevelingSystem levelingSystem;

    private BaseStats baseStat;
    public event Action Died;
    public event Action UpdatedStats;

    public Dictionary<StatType, Stat> stats = new();

    public Stat GetStat(StatType type)
    {
        if (stats.TryGetValue(type, out var stat))
            return stat;

        Debug.LogWarning($"Stat {type} not found.");
        return null;
    }
    public int GetLevel() => level;
    public int GetXP() => xp;
    public void AddXP(int amount) => xp += amount;
    public bool SpendXP(int amount)
    {
        if (xp < amount) return false;
        xp -= amount;
        return true;
    }
    public void SetLevel(int value)
    {
        level = value;
    }
    public void SetXP(int value)
    {
        xp = value;
    }


    public void Initialize(CharacterCore core, BaseStats baseStats)
    {
        this.core = core;
        this.baseStat = baseStats;
        levelingSystem = new LevelingSystem(this);

        if (itemStatBonus == null)
            itemStatBonus = new List<ItemStatBonus>();

        // Monta o dicionário de stats (igual ao seu código atual)
        stats = new Dictionary<StatType, Stat>
    {
        { StatType.Health,          new Stat() },
        { StatType.Mana,            new Stat() },
        { StatType.Stamina,         new Stat() },
        { StatType.Vitality,        new Stat() },
        { StatType.Endurance,       new Stat() },
        { StatType.Arcane,          new Stat() },
        { StatType.Strength,        new Stat() },
        { StatType.Dexterity,       new Stat() },
        { StatType.Umbra,           new Stat() },
        { StatType.Lumen,           new Stat() },
        { StatType.PhysicalDefense, new Stat() },
    };

        // Aplica valores base do BaseStat SO (igual ao seu código atual)
        stats[StatType.Health].SetBaseValue(baseStat.health);
        stats[StatType.Mana].SetBaseValue(baseStat.mana);
        stats[StatType.Stamina].SetBaseValue(baseStat.stamina);
        stats[StatType.Vitality].SetBaseValue(baseStat.vitality);
        stats[StatType.Endurance].SetBaseValue(baseStat.endurance);
        stats[StatType.Arcane].SetBaseValue(baseStat.arcane);
        stats[StatType.Strength].SetBaseValue(baseStat.strength);
        stats[StatType.Dexterity].SetBaseValue(baseStat.dexterity);
        stats[StatType.Umbra].SetBaseValue(baseStat.umbra);
        stats[StatType.Lumen].SetBaseValue(baseStat.lumen);

        stats[StatType.Health].isDerived = true;
        stats[StatType.Mana].isDerived = true;
        stats[StatType.Stamina].isDerived = true;

        CalculateDerivedStats();
        SetCurrentValue();

        // ── NOVO: inscrição no evento de equipment ────────────────────────────
        // Stats não chama equipment diretamente — ele reage ao evento.
        // O unsubscribe acontece quando o personagem é destruído (via CharacterCore).
        core.character.equipment.OnEquipmentChanged += RecalculateItemBonuses;
    }

    public void SetCurrentValue()
    {
        stats[StatType.Health].ResetCurrentValue();
        stats[StatType.Mana].ResetCurrentValue();
        stats[StatType.Stamina].ResetCurrentValue();
    }

    public void CalculateDerivedStats()
    {
        float vitality = stats[StatType.Vitality].baseValue + stats[StatType.Vitality].investedPoints;
        float endurance = stats[StatType.Endurance].baseValue + stats[StatType.Endurance].investedPoints;
        float arcane = stats[StatType.Arcane].baseValue + stats[StatType.Arcane].investedPoints;

        stats[StatType.Health].SetBaseValue(
            baseStat.health + vitality * 25
        );

        stats[StatType.Stamina].SetBaseValue(
            baseStat.stamina + endurance * 15
        );

        stats[StatType.Mana].SetBaseValue(
            baseStat.mana + arcane * 20
        );
    }


    public void Recharge()
    {
        stats[StatType.Health].Heal(stats[StatType.Health].maxValue * 0.0001f * (stats[StatType.Vitality].maxValue / 100));
        stats[StatType.Mana].Heal(stats[StatType.Mana].maxValue * 0.0002f * (stats[StatType.Arcane].maxValue / 100));
        stats[StatType.Stamina].Heal(stats[StatType.Stamina].maxValue * 0.002f * (stats[StatType.Endurance].maxValue / 100));

        UpdatedStats?.Invoke();
    }
    private void RecalculateItemBonuses()
    {
        // Zera bônus anteriores antes de recalcular
        foreach (var stat in stats.Values)
            stat.ClearBonus();

        // Pede o total consolidado ao equipment — stats não sabe quais slots existem
        ItemStatBonus total = core.character.equipment.GetTotalStatBonuses();

        stats[StatType.Health].AddBonus(total.health);
        stats[StatType.Mana].AddBonus(total.mana);
        stats[StatType.Stamina].AddBonus(total.stamina);
        stats[StatType.Vitality].AddBonus(total.vitality);
        stats[StatType.Endurance].AddBonus(total.endurance);
        stats[StatType.Arcane].AddBonus(total.arcane);
        stats[StatType.Strength].AddBonus(total.strength);
        stats[StatType.Dexterity].AddBonus(total.dexterity);
        stats[StatType.PhysicalDefense].AddBonus(total.physicalDefense);

        // Recalcula derivados pois Vitality/Endurance podem ter mudado
        CalculateDerivedStats();

        UpdatedStats?.Invoke();
    }

    public delegate void DamageModifier(ref float[] damages, GameObject source);
    public event DamageModifier OnBeforeTakeDamage;

    public DamageStack TakeDamage(AttackStack attackStack)
    {
        /*if (attackStack.critEffects != null && attackStack.critEffects.Count > 0)
        {
            foreach (var effect in attackStack.critEffects)
            {
                effect.ApplyCritEffect(attackStack.attacker, character);
            }
        }*/


        float physical = attackStack.damages[0] - stats[StatType.PhysicalDefense].maxValue;
        physical = Mathf.Clamp(physical, 0, physical);
        float trueDamage = attackStack.damages[1];
        trueDamage = Mathf.Clamp(trueDamage, 0, trueDamage);

        float[] finalDamage = { physical, trueDamage };

        if (OnBeforeTakeDamage != null)
        {
            OnBeforeTakeDamage(ref finalDamage, attackStack.attacker.model.gameObject);
        }

        DamageStack stack = stats[StatType.Health].TakeDamage(finalDamage);

        /*if (attackStack.statusEffects != null && attackStack.statusEffects.Count > 0)
        {
            foreach (var effect in attackStack.statusEffects)
            {
                character.statusEffects.ApplyEffect(effect);
            }
        }*/

        if(stack.died)
        {
            Die();
        }

        return stack;
    }

    public void Heal(float heal)
    {
        stats[StatType.Health].Heal(heal);
    }

    public bool CheckStaminaCost(float cost)
    {
        if (stats[StatType.Stamina].currentValue >= cost)
        {
            stats[StatType.Stamina].Drain(cost);
            return true;
        }

        else
        {
            return false;
        }
    }

    public void Die()
    {
        Died?.Invoke();
    }

    internal bool CheckAbilityCost(AbilitySO data)
    {
        bool canCast = true;

        if(stats[StatType.Health].currentValue < data.healthCost)
            canCast = false;
        if(stats[StatType.Mana].currentValue < data.manaCost)
            canCast = false;
        if(stats[StatType.Stamina].currentValue < data.staminaCost)
            canCast = false;

        return canCast;
    }

    internal void AbilityCost(AbilitySO data)
    {
        stats[StatType.Health].Drain(data.healthCost);
        stats[StatType.Mana].Drain(data.manaCost);
        stats[StatType.Stamina].Drain(data.staminaCost);
    }
}
