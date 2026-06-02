using System;
using UnityEngine;

/// <summary>
/// Representa um atributo de uma entidade (vida, stamina, força, etc.)
///
/// RESPONSABILIDADES:
///   - Calcular maxValue a partir de base + pontos investidos + bônus de item
///   - Manter e modificar currentValue (dano, cura, drain)
///   - Notificar listeners via onStatChange sempre que valor mudar
///
/// NÃO PERTENCE AQUI:
///   - Saber o que causou a mudança (isso é responsabilidade de CharacterStats)
///   - Lógica de derivação (ex: HP = base + Vitality * 25) → CharacterStats.CalculateDerivedStats
/// </summary>
[System.Serializable]
public class Stat
{
    // ── Valores base ──────────────────────────────────────────────────────────

    public float baseValue { get; private set; }
    public int investedPoints { get; private set; }
    public bool isDerived;

    // ── Bônus de item ─────────────────────────────────────────────────────────

    // Privado — modificado só via AddBonus/ClearBonus
    // Evita que código externo escreva aqui e perca o valor no próximo CalculateMaxValue
    private StatBonus _itemBonus = new StatBonus(0f, 0f);

    // ── Valores calculados ────────────────────────────────────────────────────

    public float maxValue { get; private set; }
    public float currentValue { get; private set; }

    // Exposto como readonly para debug/UI — não escreva por fora
    public float TotalModifier => _itemBonus.modifier;
    public float TotalMultiplier => _itemBonus.multiplier;

    // ── Evento ────────────────────────────────────────────────────────────────

    /// <summary>
    /// Disparado sempre que maxValue ou currentValue mudam.
    /// UI e outros sistemas devem escutar aqui.
    /// </summary>
    public event Action<Stat> onStatChange;

    // ── Configuração ──────────────────────────────────────────────────────────

    public float SetBaseValue(float value)
    {
        baseValue = value;
        CalculateMaxValue();
        onStatChange?.Invoke(this);
        return baseValue;
    }

    public void IncreaseStat(int amount = 1)
    {
        investedPoints += amount;
        CalculateMaxValue();
        onStatChange?.Invoke(this);
    }

    public void ResetCurrentValue()
    {
        currentValue = maxValue;
        onStatChange?.Invoke(this);
    }

    // ── Bônus de item ─────────────────────────────────────────────────────────

    /// <summary>
    /// Acumula um bônus de item. Chame ClearBonus antes de recalcular do zero.
    /// </summary>
    public void AddBonus(StatBonus bonus)
    {
        _itemBonus.Add(bonus);
        CalculateMaxValue();
        onStatChange?.Invoke(this);
    }

    /// <summary>
    /// Zera todos os bônus de item. Sempre chame antes de re-aplicar equipamentos.
    /// </summary>
    public void ClearBonus()
    {
        _itemBonus = new StatBonus(0f, 0f);
        CalculateMaxValue();
        onStatChange?.Invoke(this);
    }

    // ── Cálculo ───────────────────────────────────────────────────────────────

    public float CalculateMaxValue()
    {
        maxValue = baseValue;

        // Stats não derivados (ex: Força, Destreza) crescem com pontos investidos
        if (!isDerived)
            maxValue += investedPoints;

        // Aplica bônus de item: primeiro flat, depois percentual
        maxValue += _itemBonus.modifier;
        maxValue *= (_itemBonus.multiplier + 1f);

        maxValue = Mathf.Max(maxValue, 0f);

        // currentValue nunca ultrapassa o novo máximo
        if (currentValue > maxValue)
        {
            currentValue = maxValue;
            onStatChange?.Invoke(this);
        }

        return maxValue;
    }

    // ── Modificação de currentValue ───────────────────────────────────────────

    /// <summary>
    /// Aplica array de danos tipados e retorna um DamageStack com os resultados.
    /// </summary>
    public DamageStack TakeDamage(float[] damage)
    {
        float total = 0f;
        for (int i = 0; i < damage.Length; i++)
            total += damage[i];

        currentValue = Mathf.Max(currentValue - total, 0f);

        var stack = new DamageStack
        {
            damageTaken = damage,
            totalDamage = total,
            percentHealthLost = maxValue > 0f ? total * 100f / maxValue : 0f,
            currentValue = currentValue,
            percentHealth = maxValue > 0f ? currentValue * 100f / maxValue : 0f,
            died = currentValue <= 0f
        };

        onStatChange?.Invoke(this);
        return stack;
    }

    /// <summary>
    /// Aplica dano de poise. Retorna true se o personagem foi staggered (poise zerou).
    /// Reseta poise automaticamente ao stagger.
    /// </summary>
    public bool Staggered(float damage)
    {
        currentValue -= damage;

        if (currentValue > 0f)
        {
            onStatChange?.Invoke(this);
            return false;
        }

        // Stagger — reseta poise para máximo
        currentValue = maxValue;
        onStatChange?.Invoke(this);
        return true;
    }

    /// <summary>Cura, respeitando o máximo.</summary>
    public void Heal(float amount)
    {
        currentValue = Mathf.Min(currentValue + amount, maxValue);
        onStatChange?.Invoke(this);
    }

    /// <summary>Drena sem aplicar defesa (stamina, mana costs, etc.)</summary>
    public void Drain(float amount)
    {
        currentValue = Mathf.Max(currentValue - amount, 0f);
        onStatChange?.Invoke(this);
    }

    public override string ToString() =>
        $"{currentValue:F0} / {maxValue:F0} (base: {baseValue}, pts: {investedPoints}, mod: {TotalModifier:+0.#;-0.#;0}, mult: {TotalMultiplier:+0.##;-0.##;0})";
}