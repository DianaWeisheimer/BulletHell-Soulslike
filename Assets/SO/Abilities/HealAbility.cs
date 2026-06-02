using UnityEngine;

[CreateAssetMenu(menuName = "Abilities/Heal Over Time")]
public class HealOverTimeAbilitySO : AbilitySO
{
    [Tooltip("Porcentagem do HP máximo curada ao longo da duração. 0.3 = 30%.")]
    [Range(0f, 1f)]
    public float healPercent = 0.3f;

    public override Ability CreateAbility() => new HealOverTimeAbility();
}

public class HealOverTimeAbility : Ability
{
    private HealOverTimeAbilitySO _config => data as HealOverTimeAbilitySO;

    private float _healPerSecond;
    private float _totalHealed;

    protected override void OnInitialize()
    {
        // Pré-calcula a cura por segundo com base no HP máximo atual
        // Recalcula no OnUse também, pois o HP máximo pode ter mudado (level up, equip)
    }

    protected override void OnUse()
    {
        float maxHp = owner.stats.GetStat(StatType.Health)?.maxValue ?? 100f;
        float totalHeal = maxHp * _config.healPercent;
        _healPerSecond = data.duration > 0f ? totalHeal / data.duration : totalHeal;
        _totalHealed = 0f;

        // Aqui você spawnaria um efeito visual de cura
        Debug.Log($"[HealOverTime] {owner.characterName} — curando {_healPerSecond:F1} HP/s por {data.duration}s.");
    }

    protected override void OnTick()
    {
        float healThisFrame = _healPerSecond * Time.deltaTime;
        owner.stats.Heal(healThisFrame);
        _totalHealed += healThisFrame;
    }

    protected override void OnEnd()
    {
        Debug.Log($"[HealOverTime] Encerrada. Total curado: {_totalHealed:F1} HP.");
        // Remove efeito visual aqui
    }

    protected override void OnCancel()
    {
        Debug.Log($"[HealOverTime] Interrompida em {_activeTime:F1}s.");
    }
}
