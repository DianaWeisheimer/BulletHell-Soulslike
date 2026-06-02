using UnityEngine;

/// <summary>
/// Classe base para todas as habilidades.
///
/// TIPOS:
///   Instantânea  → implementa só OnUse(). duration = 0.
///   Duração      → OnUse() inicia, OnTick() roda por X segundos, OnEnd() finaliza.
///   Toggle       → OnUse() ativa, OnCancel() desativa, OnTick() roda até cancelar. duration = -1.
/// </summary>
public abstract class Ability
{
    // ── Dados e contexto ──────────────────────────────────────────────────────

    public AbilitySO data { get; private set; }
    public Character owner { get; private set; }

    // ── Estado de runtime ─────────────────────────────────────────────────────

    public float cooldownRemaining { get; private set; }
    public bool isActive { get; private set; }
    public bool isOnCooldown => cooldownRemaining > 0f;

    protected float _activeTime;

    // ── Inicialização ─────────────────────────────────────────────────────────

    public void Initialize(AbilitySO data, Character owner)
    {
        this.data = data;
        this.owner = owner;
        cooldownRemaining = 0f;
        isActive = false;
        OnInitialize();
    }

    /// <summary>Hook para setup adicional nas subclasses.</summary>
    protected virtual void OnInitialize() { }

    // ── Interface pública ─────────────────────────────────────────────────────

    /// <summary>
    /// Tenta usar a habilidade — valida cooldown e custo antes de executar.
    /// Retorna true se foi ativada com sucesso.
    /// </summary>
    public bool TryUse()
    {
        if (!CanUse()) return false;

        owner.stats.AbilityCost(data);
        cooldownRemaining = data.cooldown;

        isActive = true;
        _activeTime = 0f;
        OnUse();

        // Instantânea — encerra imediatamente após OnUse
        if (data.duration == 0f)
        {
            isActive = false;
            OnEnd();
        }

        return true;
    }

    /// <summary>Chamado pelo AbilityHolder.Tick() a cada frame.</summary>
    public void Tick()
    {
        if (cooldownRemaining > 0f)
            cooldownRemaining -= Time.deltaTime;

        if (!isActive) return;

        _activeTime += Time.deltaTime;
        OnTick();

        // Encerra ao atingir duração (não encerra toggles — duration == -1)
        if (data.duration > 0f && _activeTime >= data.duration)
        {
            isActive = false;
            OnEnd();
        }
    }

    /// <summary>Cancela a habilidade (stun, morte, toggle desligado).</summary>
    public void Cancel()
    {
        if (!isActive) return;
        isActive = false;
        OnCancel();
        OnEnd();
    }

    public bool CanUse() =>
        !isOnCooldown && owner.stats.CheckAbilityCost(data);

    // ── Hooks para subclasses ─────────────────────────────────────────────────

    protected abstract void OnUse();
    protected virtual void OnTick() { }
    protected virtual void OnCancel() { }
    protected virtual void OnEnd() { }

    // ── Utilitários ───────────────────────────────────────────────────────────

    public float CooldownPercent =>
        data.cooldown > 0f ? cooldownRemaining / data.cooldown : 0f;

    public override string ToString() =>
        $"{data?.abilityName ?? "Ability"} " +
        $"[{(isOnCooldown ? $"CD:{cooldownRemaining:F1}s" : "Ready")}]";
}