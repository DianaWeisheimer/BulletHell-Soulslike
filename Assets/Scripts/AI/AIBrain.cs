using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

public class AIBrain : MonoBehaviour
{
    // ── Referências ───────────────────────────────────────────────────────────

    public CharacterCore core { get; private set; }
    public CharacterModel characterModel { get; private set; }
    public AISensor sensor { get; private set; }
    public NavMeshAgent agent { get; private set; }
    public AttackExecutor attackExecutor;

    [Header("States")]
    public AIState initialState;
    public AIState currentState;

    private bool _initialized;

    // ── Inicialização ─────────────────────────────────────────────────────────

    /// <summary>
    /// Ponto de entrada único — chamado pelo EnemyHandler após CharacterCore.Initialize().
    /// Recebe NavMeshAgent via parâmetro em vez de GetComponentInParent (mais seguro).
    /// </summary>
    public void Initialize(CharacterCore core, NavMeshAgent agent)
    {
        this.core = core;
        this.agent = agent;

        characterModel = core.character.model;
        sensor = core.character.model.sensor;

        attackExecutor.Initialize(core.character, characterModel.animationEvents);

        _initialized = true;

        OnInitialize();
        AssignEvents();
        GameEventsManager.instance.inputEvents.onJumpPressed += OnPlayerJumped;
    }

    /// <summary>Hook para subclasses fazerem setup adicional após Initialize.</summary>
    protected virtual void OnInitialize() { }

    /// <summary>
    /// Inscrição em eventos de animação e outros sistemas.
    /// Chamado uma única vez, dentro de Initialize.
    /// </summary>
    public virtual void AssignEvents() { }

    // ── Loop ──────────────────────────────────────────────────────────────────

    private void Update()
    {
        if (!_initialized) return;

        if (characterModel?.animator != null)
            characterModel.animator.SetFloat("Speed", agent.velocity.magnitude);

        currentState?.Tick();
        Tick();
    }

    /// <summary>Hook de Update para subclasses sem precisar fazer override do Update.</summary>
    public virtual void Tick() { }

    // ── Troca de estado ───────────────────────────────────────────────────────

    public void ChangeState(AIState newState)
    {
        if (currentState == newState) return;

        currentState?.OnStateExit();
        currentState = newState;
        currentState.OnStateEnter();
    }

    // ── Interface pública — sobrescrita nos brains específicos ────────────────

    public virtual void ResetBrain() { }
    public virtual void PlayerFound() { }
    public virtual void PlayerNotFound() { }
    public virtual void PlayerLost() { }
    public virtual void OnPlayerDied() { }
    public virtual void OnDeath() { }
    public virtual void OnRevive() { }
    public virtual void OnPlayerJumped()
    {
        if (currentState != null && currentState is EnemyStateCombat)
            OnCombatSignal(SubstateSignal.PlayerJumped);
    }

    public virtual void OnTakeHit(DamageStack stack) { }

    /// <summary>
    /// Recebe sinais do EnemyStateCombat.
    /// Subclasses devem processar via TransitionTable em vez de switch.
    /// </summary>
    public virtual void OnCombatSignal(SubstateSignal signal) { }

    public virtual GameObject AcquireTarget()
    {
        return sensor.ScanForPlayer().FirstOrDefault();
    }

    // ── Utilitários ───────────────────────────────────────────────────────────

    public void RunCoroutine(IEnumerator routine)
    {
        if (routine == null || !gameObject.activeSelf) return;
        StartCoroutine(routine);
    }

    // ── Cleanup ───────────────────────────────────────────────────────────────

    protected virtual void OnDisable()
    {
        GameEventsManager.instance.inputEvents.onJumpPressed -= OnPlayerJumped;
        // Subclasses desinscrevem eventos aqui
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying || currentState == null) return;

        GUIStyle style = new GUIStyle { normal = { textColor = Color.cyan } };
        Handles.Label(transform.position + Vector3.up * 2,
            $"State: {currentState.name}", style);
    }
#endif
}