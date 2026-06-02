using UnityEngine;

/// <summary>
/// Brain do inimigo Dummy.
/// Toda lógica de transição entre substates é declarativa via TransitionTable —
/// sem switch, sem código por inimigo.
///
/// Para criar um novo brain:
///   1. Herde de AIBrain
///   2. Configure a TransitionTable no Inspector
///   3. Sobrescreva apenas os métodos de alto nível que precisar
/// </summary>
public class EnemyBrainDummy : AIBrain
{
    // ── Estados ───────────────────────────────────────────────────────────────

    [Header("States")]
    public EnemyStatePatrol stateScoutArea;
    public EnemyStateWander stateWander;
    public EnemyStateCombat combatState;
    public EnemyStateSearchPlayer stateSearchPlayer;
    public EnemyStateStunned stateStunned;

    // ── Tabela de transições ──────────────────────────────────────────────────

    [Header("Combat Transitions")]
    [Tooltip("Define quais substates este inimigo usa em resposta a cada sinal. " +
             "Configure no Inspector — sem codigo necessario.")]
    public TransitionTable transitionTable;

    // ── Posição inicial ───────────────────────────────────────────────────────

    private Vector3 _startingPosition;
    private Quaternion _startingRotation;

    // ── Inicialização ─────────────────────────────────────────────────────────

    protected override void OnInitialize()
    {
        _startingPosition = transform.position;
        _startingRotation = transform.rotation;

        EquipWeapon();

        ChangeState(initialState != null ? initialState : stateScoutArea);
    }

    public override void AssignEvents()
    {
        characterModel.animationEvents.Attack += OnAttackActive;
        characterModel.animationEvents.WeaponCollider += OnWeaponCollider;
    }

    // ── Fluxo de alto nível ───────────────────────────────────────────────────

    public override void PlayerFound()
    {
        ChangeState(combatState);
    }

    public override void PlayerLost()
    {
        stateSearchPlayer.startPosition = transform.position;
        ChangeState(stateSearchPlayer);
    }

    public override void PlayerNotFound()
    {
        ChangeState(stateScoutArea);
    }

    public override void OnPlayerDied()
    {
        ChangeState(stateScoutArea);
    }

    public override void OnTakeHit(DamageStack stack)
    {
        if (!stack.staggered) return;
        characterModel.animator.SetTrigger("Stagger");
        ChangeState(stateStunned);
    }

    public override void ResetBrain()
    {
        transform.SetPositionAndRotation(_startingPosition, _startingRotation);
        agent.isStopped = false;
        ChangeState(initialState != null ? initialState : stateScoutArea);
    }

    // ── Resolução de sinais via TransitionTable ───────────────────────────────

    public override void OnCombatSignal(SubstateSignal signal)
    {
        if (transitionTable == null)
        {
            Debug.LogWarning($"[{name}] TransitionTable nao configurada.");
            return;
        }

        var nextSubState = transitionTable.Resolve(signal);

        if (nextSubState != null)
            combatState.ChangeSubState(nextSubState);
        else
            Debug.Log($"[{name}] Nenhuma transicao configurada para o sinal '{signal}'.");
    }

    // ── Eventos de animação ───────────────────────────────────────────────────

    private void OnAttackActive(bool active)
    {
        agent.isStopped = !active;
        combatState.lookAtPlayer = active;
    }

    private void OnWeaponCollider(bool active, bool rightHand)
    {
        var slot = rightHand ? EquipSlots.RightHand : EquipSlots.LeftHand;
        var weapon = characterModel.GetWeapon(slot);
        if (weapon == null) return;

        if (active)
        {
            var stack = weapon.CalculateDamage();
            weapon.StartAttack(stack);
        }
        else
        {
            weapon.StopAttack();
        }
    }

    // ── Equipment ─────────────────────────────────────────────────────────────

    private void EquipWeapon()
    {
        var weapons = core.character.inventory.GetWeaponsByCategory(WeaponCategory.Axe);
        if (weapons != null && weapons.Count > 0)
            core.character.equipment.EquipItem(weapons[0], EquipSlots.RightHand);
    }

    // ── Unity callbacks ───────────────────────────────────────────────────────

    private void OnEnable()
    {
        if (stateScoutArea) stateScoutArea.NoScoutArea += () => ChangeState(stateWander);
        if (stateSearchPlayer) stateSearchPlayer.PlayerNotFound += PlayerNotFound;
        if (stateStunned) stateStunned.FinishedStun += OnFinishedStun;
    }

    protected override void OnDisable()
    {
        if (stateScoutArea) stateScoutArea.NoScoutArea -= () => ChangeState(stateWander);
        if (stateSearchPlayer) stateSearchPlayer.PlayerNotFound -= PlayerNotFound;
        if (stateStunned) stateStunned.FinishedStun -= OnFinishedStun;

        if (characterModel?.animationEvents != null)
        {
            characterModel.animationEvents.Attack -= OnAttackActive;
            characterModel.animationEvents.WeaponCollider -= OnWeaponCollider;
        }
    }

    private void OnFinishedStun()
    {
        stateSearchPlayer.startPosition = transform.position;
        ChangeState(stateSearchPlayer);
    }
}
