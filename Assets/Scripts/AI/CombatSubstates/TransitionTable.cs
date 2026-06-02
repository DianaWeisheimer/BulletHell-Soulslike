using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Mapeia sinais de combate para substates de forma declarativa.
/// Configure no Inspector — sem switch, sem código por inimigo.
///
/// Exemplo de uso:
///   Signal: AttackTimeout  → SubState: EnemyCombatStrafe
///   Signal: TookDamage     → SubState: EnemyCombatCounter
///   Signal: PlayerBehind   → SubState: EnemyCombatBackstab
/// </summary>
[Serializable]
public class TransitionRule
{
    public SubstateSignal signal;
    public AICombatSubState targetSubState;

    [Tooltip("Chance (0-100) de essa transição ser escolhida quando o sinal chega. " +
             "Útil quando múltiplas regras respondem ao mesmo sinal.")]
    [Range(0, 100)]
    public float weight = 100f;
}

/// <summary>
/// Lista de regras de transição configurável no Inspector.
/// Adicione ao EnemyBrain como campo serializado.
/// </summary>
[Serializable]
public class TransitionTable
{
    [SerializeField] private List<TransitionRule> _rules = new();

    /// <summary>
    /// Retorna o substate para o sinal recebido, respeitando os pesos.
    /// Retorna null se nenhuma regra corresponder.
    /// </summary>
    public AICombatSubState Resolve(SubstateSignal signal)
    {
        // Filtra regras que correspondem ao sinal
        var candidates = new List<TransitionRule>();
        foreach (var rule in _rules)
        {
            if (rule.signal == signal && rule.targetSubState != null)
                candidates.Add(rule);
        }

        if (candidates.Count == 0) return null;

        // Seleção por peso — permite múltiplas regras pro mesmo sinal
        float totalWeight = 0f;
        foreach (var c in candidates) totalWeight += c.weight;

        float roll = UnityEngine.Random.Range(0f, totalWeight);
        float accumulated = 0f;

        foreach (var candidate in candidates)
        {
            accumulated += candidate.weight;
            if (roll <= accumulated)
                return candidate.targetSubState;
        }

        return candidates[candidates.Count - 1].targetSubState;
    }

    /// <summary>Retorna true se existe pelo menos uma regra para o sinal.</summary>
    public bool HasRule(SubstateSignal signal)
    {
        foreach (var rule in _rules)
            if (rule.signal == signal) return true;
        return false;
    }
}