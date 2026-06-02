using System.Collections.Generic;
using UnityEngine;

public enum JumpCounterMode
{
    /// <summary>Mira diretamente na posição atual do player no ar.</summary>
    AimAtTarget,

    /// <summary>Rajada de projéteis em leque vertical cobrindo a altura do player.</summary>
    VerticalSpread,

    /// <summary>Usa os dois — mira direta + leque vertical.</summary>
    Both,
}

/// <summary>
/// Substate ativado quando o player pula.
/// Pune o comportamento disparando projéteis que levam a posição Y em consideração.
/// </summary>
[CreateAssetMenu(menuName = "AI/Combat/JumpCounter")]
public class JumpCounterSubState : AICombatSubState
{
    [Header("Modo")]
    public JumpCounterMode mode = JumpCounterMode.VerticalSpread;

    [Header("Ataque")]
    [Tooltip("Qual AttackDefinition usar. Índice na lista de attacks do CharacterData.")]
    public int attackDefinitionIndex = 0;

    [Header("Vertical Spread")]
    [Tooltip("Quantos projéteis no leque vertical.")]
    public int spreadCount = 3;

    [Tooltip("Ângulo total do leque em graus. Ex: 60 = de -30 a +30.")]
    public float spreadAngleTotal = 60f;

    [Header("Timing")]
    [Tooltip("Tempo de espera antes de atacar — dá tempo da animação de reação tocar.")]
    public float reactionDelay = 0.2f;

    [Tooltip("Quanto tempo o substate dura antes de emitir timeout.")]
    public float duration = 1.5f;

    // ── Estado interno ────────────────────────────────────────────────────────

    private float _enterTime;
    private bool _hasAttacked;

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    public override void OnEnter()
    {
        _enterTime = Time.time;
        _hasAttacked = false;

        // Para o agente para ter uma reação mais legível visualmente
        brain.agent.isStopped = true;
    }

    public override void Tick()
    {
        // Reação com delay — parece mais natural que atacar instantaneamente
        if (!_hasAttacked && Time.time >= _enterTime + reactionDelay)
        {
            ExecuteCounter();
            _hasAttacked = true;
        }

        // Sai do substate após a duração
        if (Time.time >= _enterTime + duration)
        {
            brain.agent.isStopped = false;
            Emit(SubstateSignal.AttackTimeout);
        }
    }

    public override void OnExit()
    {
        brain.agent.isStopped = false;
    }

    // ── Execução ──────────────────────────────────────────────────────────────

    private void ExecuteCounter()
    {
        if (combatState.attackTarget == null) return;

        var attacks = brain.core.characterData.attacks;
        if (attacks == null || attackDefinitionIndex >= attacks.Count) return;

        var definition = attacks[attackDefinitionIndex];
        var targetPos = combatState.attackTarget.transform.position;

        switch (mode)
        {
            case JumpCounterMode.AimAtTarget:
                brain.attackExecutor.ExecuteAttack(
                    definition,
                    combatState.attackTarget,
                    ProjectileDirectionOverride.AtTargetWithHeight);
                break;

            case JumpCounterMode.VerticalSpread:
                brain.attackExecutor.ExecuteVerticalSpread(
                    definition,
                    combatState.attackTarget,
                    spreadCount,
                    spreadAngleTotal);
                break;

            case JumpCounterMode.Both:
                brain.attackExecutor.ExecuteAttack(
                    definition,
                    combatState.attackTarget,
                    ProjectileDirectionOverride.AtTargetWithHeight);

                brain.attackExecutor.ExecuteVerticalSpread(
                    definition,
                    combatState.attackTarget,
                    spreadCount,
                    spreadAngleTotal);
                break;
        }
    }
}