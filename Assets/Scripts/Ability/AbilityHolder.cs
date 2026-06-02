using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gerencia as habilidades equipadas de uma entidade.
/// Não sabe o que cada habilidade faz — só orquestra o ciclo de vida.
/// </summary>
[System.Serializable]
public class AbilityHolder
{
    [SerializeField] private List<AbilitySO> _abilityData = new();

    private List<Ability> _abilities = new();
    private Character _owner;
    private bool _initialized;

    // ── Inicialização ─────────────────────────────────────────────────────────

    public void Initialize(Character owner)
    {
        _owner = owner;
        _abilities.Clear();
        _initialized = true;

        foreach (var data in _abilityData)
        {
            if (data == null) continue;

            // Cada SO sabe qual classe instanciar — sem reflection
            var ability = data.CreateAbility();
            ability.Initialize(data, owner);
            _abilities.Add(ability);
        }

        Debug.Log($"[AbilityHolder] {owner.characterName} — {_abilities.Count} habilidade(s) carregada(s).");
    }

    // ── Loop ──────────────────────────────────────────────────────────────────

    public void Tick()
    {
        if (!_initialized) return;
        foreach (var ability in _abilities)
            ability.Tick();
    }

    // ── Interface pública ─────────────────────────────────────────────────────

    /// <summary>Tenta usar a habilidade no índice. Retorna true se ativada.</summary>
    public bool UseAbility(int index)
    {
        if (!IsValidIndex(index)) return false;

        var ability = _abilities[index];
        if (ability.TryUse()) return true;

        // Feedback de falha
        if (ability.isOnCooldown)
            Debug.Log($"[AbilityHolder] '{ability.data.abilityName}' em cooldown: {ability.cooldownRemaining:F1}s.");
        else
            Debug.Log($"[AbilityHolder] '{ability.data.abilityName}' — recursos insuficientes.");

        return false;
    }

    /// <summary>Cancela a habilidade no índice (toggle off, interrupção).</summary>
    public void CancelAbility(int index)
    {
        if (!IsValidIndex(index)) return;
        _abilities[index].Cancel();
    }

    /// <summary>Cancela todas as habilidades ativas — ao morrer, ao ser stunado, etc.</summary>
    public void CancelAll()
    {
        foreach (var ability in _abilities)
            if (ability.isActive) ability.Cancel();
    }

    // ── Consultas ─────────────────────────────────────────────────────────────

    public Ability GetAbility(int index) =>
        IsValidIndex(index) ? _abilities[index] : null;

    public int Count => _abilities.Count;

    public bool IsReady(int index) =>
        IsValidIndex(index) && _abilities[index].CanUse();

    private bool IsValidIndex(int index)
    {
        if (index >= 0 && index < _abilities.Count) return true;
        Debug.LogWarning($"[AbilityHolder] Índice {index} inválido. Total: {_abilities.Count}.");
        return false;
    }
}