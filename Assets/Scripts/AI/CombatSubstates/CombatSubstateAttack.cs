using UnityEngine;

[CreateAssetMenu(menuName = "AI/Combat/Attack")]
public class EnemyCombatAttack : AICombatSubState
{
    [Header("Combat")]
    public Vector2 attackDuration = new Vector2(2, 10);
    public float meleeAttackRange = 2f;
    public float meleeMoveRange = 2f;
    public Vector2 attackDelay;
    public int maxAttackCombo = 1;
    public bool randomAttacks = false;

    [Header("Heavy Attack")]
    public bool canHeavyAttack;
    public float heavyAttackChance;

    [Header("Movement")]
    public float attackMoveSpeed = 6f;
    public float attackAcceleration = 50f;
    public float disengageRange = 15f;

    [Header("Orbital Movement")]
    [Tooltip("Raio de órbita ao redor do player. Geralmente igual ou ligeiramente maior que meleeAttackRange.")]
    public float orbitRadius = 2.5f;

    [Tooltip("Velocidade de rotação em graus por segundo. Negativo = sentido horário.")]
    public float orbitSpeed = 40f;

    [Tooltip("Randomiza a direção de órbita (horário ou anti-horário) ao entrar no estado.")]
    public bool randomizeOrbitDirection = true;

    [Header("Separation")]
    public float separationStrength = 2f;

    // ── Estado interno ────────────────────────────────────────────────────────

    private float _nextAttackTime;
    private float _exitTime;
    private int _attackCombo;
    private float _currentOrbitAngle;   // ângulo atual em graus
    private float _orbitDirection;      // +1 ou -1

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    public override void OnEnter()
    {
        combatState.lookAtPlayer = true;
        _exitTime = Time.time + Random.Range(attackDuration.x, attackDuration.y);
        ScheduleAttack();

        brain.agent.speed = attackMoveSpeed;
        brain.agent.acceleration = attackAcceleration;

        // Ângulo inicial baseado na posição atual relativa ao player
        // assim cada inimigo começa no seu próprio ângulo e não convergem
        Vector3 toEnemy = brain.transform.position - combatState.attackTarget.transform.position;
        _currentOrbitAngle = Mathf.Atan2(toEnemy.x, toEnemy.z) * Mathf.Rad2Deg;

        _orbitDirection = randomizeOrbitDirection
            ? (Random.value > 0.5f ? 1f : -1f)
            : Mathf.Sign(orbitSpeed);
    }

    public override void Tick()
    {
        if (combatState.attackTarget == null) return;

        UpdateOrbitAngle();
        MoveAndRotate();

        if (Time.time >= _nextAttackTime && InRange())
        {
            Attack();
            ScheduleAttack();
        }

        if (Time.time >= _exitTime)
            Emit(SubstateSignal.AttackTimeout);

        float dist = Vector3.Distance(
            brain.transform.position,
            combatState.attackTarget.transform.position);

        if (dist > disengageRange)
            Emit(SubstateSignal.PlayerDisengage);
    }

    public override void OnExit() { }

    // ── Órbita ────────────────────────────────────────────────────────────────

    private void UpdateOrbitAngle()
    {
        _currentOrbitAngle += orbitSpeed * _orbitDirection * Time.deltaTime;

        // Mantém o ângulo entre 0-360 para não acumular valores grandes
        if (_currentOrbitAngle > 360f) _currentOrbitAngle -= 360f;
        if (_currentOrbitAngle < 0f) _currentOrbitAngle += 360f;
    }

    private void MoveAndRotate()
    {
        Vector3 targetPos = combatState.attackTarget.transform.position;

        // Ponto orbital: posição ao redor do player no ângulo atual
        float rad = _currentOrbitAngle * Mathf.Deg2Rad;
        Vector3 orbitOffset = new Vector3(
            Mathf.Sin(rad) * orbitRadius,
            0f,
            Mathf.Cos(rad) * orbitRadius);

        Vector3 orbitPoint = targetPos + orbitOffset;

        // Separação entre inimigos vizinhos
        Vector3 separation = GetSeparationOffset();

        brain.agent.SetDestination(orbitPoint + separation);
    }

    private bool InRange()
    {
        return Vector3.Distance(
            brain.transform.position,
            combatState.attackTarget.transform.position) <= meleeAttackRange;
    }

    // ── Separação ─────────────────────────────────────────────────────────────

    private Vector3 GetSeparationOffset()
    {
        float detectionRadius = orbitRadius * 1.5f;

        Collider[] hits = Physics.OverlapSphere(
            brain.transform.position,
            detectionRadius,
            LayerMask.GetMask("Enemy"));

        Vector3 separation = Vector3.zero;

        foreach (var hit in hits)
        {
            if (hit.transform == brain.transform) continue;

            Vector3 diff = brain.transform.position - hit.transform.position;
            float distance = diff.magnitude;

            if (distance > 0f)
                separation += diff.normalized / distance;
        }

        return separation * separationStrength;
    }

    // ── Ataque ────────────────────────────────────────────────────────────────

    public void Attack()
    {
        var attacks = brain.core.characterData.attacks;
        if (attacks == null || attacks.Count == 0) return;

        brain.attackExecutor.ExecuteAttack(attacks[0], combatState.attackTarget, ProjectileDirectionOverride.AtTargetWithHeight);
    }

    private void ScheduleAttack()
    {
        _nextAttackTime = Time.time + Random.Range(attackDelay.x, attackDelay.y);
    }
}