using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class EnemyStateCombat : AIState
{
    // ── Substates ─────────────────────────────────────────────────────────────

    [Header("Combat SubStates")]
    public List<CombatSubStateGroup> subStateGroups;
    public AICombatSubState currentSubState;

    // ── Alvo ──────────────────────────────────────────────────────────────────

    public GameObject attackTarget;
    public bool lookAtPlayer;

    // ── Detecção de perda do player ───────────────────────────────────────────

    [Header("Player Search")]
    public float losePlayerTime = 3f;
    private float _lostPlayerTime;

    // ── Mapa interno de substates ─────────────────────────────────────────────

    private Dictionary<CombatSubStateGroupID, List<AICombatSubState>> _subStateMap;

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    public override void OnStateEnter()
    {
        InitializeSubStateMap();

        var attacks = GetSubStates(CombatSubStateGroupID.Attack);
        if (attacks != null && attacks.Count > 0)
            ChangeSubState(attacks[0]);
    }

    public override void Tick()
    {
        if (attackTarget == null)
            attackTarget = brain.AcquireTarget();

        currentSubState?.Tick();
        HandleRotation();
        CheckPlayerVisibility();
    }

    public override void OnStateExit()
    {
        if (currentSubState != null)
        {
            currentSubState.Signal -= EmitCombatSignal;
            currentSubState.OnExit();
            Destroy(currentSubState);
            currentSubState = null;
        }
    }

    // ── Troca de substate ─────────────────────────────────────────────────────

    public void ChangeSubState(AICombatSubState newState)
    {
        if (newState == null)
        {
            Debug.LogWarning("[EnemyStateCombat] Tentativa de trocar para substate nulo.");
            return;
        }

        // Cleanup do substate anterior
        if (currentSubState != null)
        {
            currentSubState.Signal -= EmitCombatSignal;
            currentSubState.OnExit();
            Destroy(currentSubState);
        }

        // Instancia para ter estado local por inimigo
        currentSubState = Instantiate(newState);
        currentSubState.Initialize(this);
        currentSubState.Signal += EmitCombatSignal;
        currentSubState.OnEnter();
    }

    // ── Sinais ────────────────────────────────────────────────────────────────

    /// <summary>
    /// Repassa o sinal para o AIBrain, que resolve a transição via TransitionTable.
    /// </summary>
    public void EmitCombatSignal(SubstateSignal signal)
    {
        brain.OnCombatSignal(signal);
    }

    // ── Consulta de substates ─────────────────────────────────────────────────

    public List<AICombatSubState> GetSubStates(CombatSubStateGroupID id)
    {
        if (_subStateMap == null)
            InitializeSubStateMap();

        if (_subStateMap.TryGetValue(id, out var states))
            return states;

        Debug.LogWarning($"[EnemyStateCombat] Nenhum substate encontrado para o grupo '{id}'.");
        return null;
    }

    private void InitializeSubStateMap()
    {
        if (subStateGroups == null)
        {
            Debug.LogError("[EnemyStateCombat] subStateGroups é nulo.");
            return;
        }

        _subStateMap = subStateGroups.ToDictionary(
            g => g.id,
            g => g.states);
    }

    // ── Utilitários ───────────────────────────────────────────────────────────

    private void CheckPlayerVisibility()
    {
        var players = brain.sensor.ScanForPlayer();

        if (players.Count > 0)
            _lostPlayerTime = Time.time;
        else if (Time.time - _lostPlayerTime > losePlayerTime)
            brain.PlayerLost();
    }

    private void HandleRotation()
    {
        if (!attackTarget || !lookAtPlayer) return;

        Vector3 direction = attackTarget.transform.position - brain.agent.transform.position;
        direction.y = 0;

        Vector3 newDir = Vector3.RotateTowards(
            brain.agent.transform.forward, direction, 16f * Time.deltaTime, 0f);

        brain.agent.transform.rotation = Quaternion.LookRotation(newDir);
    }
}