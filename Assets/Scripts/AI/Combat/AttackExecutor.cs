using UnityEngine;

/// <summary>
/// Override de direção passado por quem chama ExecuteAttack.
/// Permite que substates específicos (ex: JumpCounter) sobrescrevam
/// o directionMode do ProjectileSpawn sem modificar o SO.
/// </summary>
public enum ProjectileDirectionOverride
{
    None,               // usa o directionMode do ProjectileSpawn normalmente
    AtTargetWithHeight, // mira diretamente no player incluindo posição Y
}

public class AttackExecutor : MonoBehaviour
{
    // ── Referências ───────────────────────────────────────────────────────────

    private Character _character;
    private AnimationEvents _animationEvents;

    // ── Estado ────────────────────────────────────────────────────────────────

    private AttackDefinition _currentAttack;
    private GameObject _currentTarget;
    private ProjectileDirectionOverride _directionOverride;

    // ── Inicialização ─────────────────────────────────────────────────────────

    public void Initialize(Character character, AnimationEvents animationEvents)
    {
        _character = character;
        _animationEvents = animationEvents;

        _animationEvents.SpawnProjectile += OnSpawnProjectile;
    }

    // ── Interface pública ─────────────────────────────────────────────────────

    /// <summary>
    /// Executa um ataque normal via Animation Event.
    /// O override de direção permite que substates mudem como o projétil mira.
    /// </summary>
    public void ExecuteAttack(
        AttackDefinition attack,
        GameObject target,
        ProjectileDirectionOverride directionOverride = ProjectileDirectionOverride.None)
    {
        if (attack == null) return;

        _currentAttack = attack;
        _currentTarget = target;
        _directionOverride = directionOverride;

        if (!string.IsNullOrEmpty(attack.animationTrigger))
            _character.model.animator.SetTrigger(attack.animationTrigger);
    }

    public void ExecuteHorizontalSpread(
        AttackDefinition attack,
        int count,
        float totalAngle,
        GameObject target = null)
    {
        Debug.Log($"[AttackExecutor] HSpread — target: {target?.name ?? "NULL"}, pos: {transform.position}");
        Debug.Log($"[AttackExecutor] transform: {transform.name} pos: {transform.position}");
        Debug.Log($"[AttackExecutor] target pos: {target?.transform.position}");

        if (attack == null) return;
        if (attack.projectileSpawns == null || attack.projectileSpawns.Count == 0) return;

        var spawnData = attack.projectileSpawns[0];
        if (spawnData?.projectileData == null) return;

        float[] damages = attack.CalculateDamages(spawnData, _character);

        // Rotação base: em direção ao alvo (Y zerado) ou forward do inimigo
        Quaternion baseRotation = ResolveHorizontalBase(target);

        // 360° — distribui uniformemente sem centralizar
        // < 360° — centraliza no alvo: de -totalAngle/2 a +totalAngle/2
        bool isFullCircle = Mathf.Approximately(totalAngle, 360f);
        float angleStep = count > 1 ? totalAngle / (isFullCircle ? count : count - 1) : 0f;
        float startAngle = isFullCircle ? 0f : -totalAngle / 2f;

        for (int i = 0; i < count; i++)
        {
            float angle = startAngle + angleStep * i;
            Quaternion rot = baseRotation * Quaternion.Euler(0f, angle, 0f);
            SpawnProjectile(spawnData, damages, rot);
        }
    }

    private Quaternion ResolveHorizontalBase(GameObject target)
    {
        if (target == null) return transform.rotation;

        Vector3 toTarget = target.transform.position - transform.position;
        toTarget.y = 0f;

        if (toTarget.sqrMagnitude < 0.001f) return transform.rotation;

        return Quaternion.LookRotation(toTarget.normalized);
    }

    /// <summary>
    /// Spawna uma rajada de projéteis em leque vertical imediatamente,
    /// sem depender de Animation Event — o JumpCounter controla o timing.
    /// </summary>
    public void ExecuteVerticalSpread(
        AttackDefinition attack,
        GameObject target,
        int count,
        float totalAngle)
    {
        if (attack == null || target == null) return;
        if (attack.projectileSpawns == null || attack.projectileSpawns.Count == 0) return;

        var spawnData = attack.projectileSpawns[0];
        if (spawnData?.projectileData == null) return;

        float[] damages = attack.CalculateDamages(spawnData, _character);

        float angleStep = count > 1 ? totalAngle / (count - 1) : 0f;
        float startAngle = -totalAngle / 2f;

        for (int i = 0; i < count; i++)
        {
            float verticalAngle = startAngle + angleStep * i;
            Quaternion spawnRot = ResolveVerticalSpread(target, verticalAngle);

            SpawnProjectile(spawnData, damages, spawnRot);
        }
    }

    public void CancelAttack()
    {
        _currentAttack = null;
        _currentTarget = null;
    }

    // ── Spawn via Animation Event ─────────────────────────────────────────────

    private void OnSpawnProjectile(int index)
    {
        if (_currentAttack == null) return;

        var spawnData = _currentAttack.GetSpawn(index);
        if (spawnData?.projectileData == null) return;

        float[] damages = _currentAttack.CalculateDamages(spawnData, _character);
        Quaternion spawnRot = _directionOverride == ProjectileDirectionOverride.AtTargetWithHeight
            ? ResolveAtTargetWithHeight(_currentTarget)
            : ResolveDirection(spawnData);

        SpawnProjectile(spawnData, damages, spawnRot);
    }

    private void SpawnProjectile(ProjectileSpawn spawnData, float[] damages, Quaternion rotation)
    {
        var data = spawnData.projectileData;

        var stack = new AttackStack();
        stack.SetValues(
            _character,
            DamageType.Physical,
            damages,
            bypassIFrames: false,
            hitParticle: data.hitParticle);

        Vector3 spawnPos = transform.position
            + transform.TransformDirection(spawnData.spawnOffset);

        var projectile = Instantiate(data.prefab, spawnPos, rotation);
        projectile.Initialize(stack, data);
    }

    // ── Resolução de direção ──────────────────────────────────────────────────

    private Quaternion ResolveDirection(ProjectileSpawn spawnData)
    {
        Vector3 forward = transform.forward;

        switch (spawnData.directionMode)
        {
            case ProjectileDirection.AtTarget:
                if (_currentTarget != null)
                {
                    // Y zerado — projétil plano, ignora altura
                    Vector3 toTarget = _currentTarget.transform.position - transform.position;
                    toTarget.y = 0f;
                    if (toTarget.sqrMagnitude > 0.001f)
                        forward = toTarget.normalized;
                }
                break;

            case ProjectileDirection.Spread:
                forward = Quaternion.Euler(0f, spawnData.spreadAngle, 0f) * transform.forward;
                break;

            case ProjectileDirection.SpreadNegative:
                forward = Quaternion.Euler(0f, -spawnData.spreadAngle, 0f) * transform.forward;
                break;

            case ProjectileDirection.Random:
                float randomAngle = Random.Range(-spawnData.spreadAngle, spawnData.spreadAngle);
                forward = Quaternion.Euler(0f, randomAngle, 0f) * transform.forward;
                break;

            case ProjectileDirection.Forward:
            default:
                break;
        }

        return Quaternion.LookRotation(forward);
    }

    /// <summary>
    /// Mira diretamente no player incluindo a posição Y — para o JumpCounter.
    /// </summary>
    private Quaternion ResolveAtTargetWithHeight(GameObject target)
    {
        if (target == null) return transform.rotation;

        Vector3 toTarget = target.transform.position - transform.position;

        if (toTarget.sqrMagnitude < 0.001f) return transform.rotation;

        return Quaternion.LookRotation(toTarget.normalized);
    }

    /// <summary>
    /// Leque vertical: mira no player com desvio de ângulo no eixo X (pitch).
    /// </summary>
    private Quaternion ResolveVerticalSpread(GameObject target, float verticalAngle)
    {
        if (target == null) return transform.rotation;

        Vector3 toTarget = target.transform.position - transform.position;
        if (toTarget.sqrMagnitude < 0.001f) return transform.rotation;

        // Ângulo horizontal em direção ao player
        Quaternion horizontalRot = Quaternion.LookRotation(
            new Vector3(toTarget.x, 0f, toTarget.z).normalized);

        // Aplica desvio vertical (pitch) por cima da rotação horizontal
        return horizontalRot * Quaternion.Euler(-verticalAngle, 0f, 0f);
    }

    // ── Cleanup ───────────────────────────────────────────────────────────────

    private void OnDestroy()
    {
        if (_animationEvents != null)
            _animationEvents.SpawnProjectile -= OnSpawnProjectile;
    }
}