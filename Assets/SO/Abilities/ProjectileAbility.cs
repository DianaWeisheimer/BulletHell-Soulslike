using UnityEngine;

[CreateAssetMenu(menuName = "Abilities/Projectile")]
public class ProjectileAbilitySO : AbilitySO
{
    [Header("Projétil")]
    public ProjectileSO projectileData;

    [Tooltip("Multiplicador sobre o stat de Intelligence do owner.")]
    public float damageMultiplier = 0.8f;

    public override Ability CreateAbility() => new ProjectileAbility();
}

public class ProjectileAbility : Ability
{
    // Acesso tipado ao SO — sem cast genérico espalhado pelo código
    private ProjectileAbilitySO _config => data as ProjectileAbilitySO;

    protected override void OnUse()
    {
        if (_config.projectileData == null)
        {
            Debug.LogWarning($"[ProjectileAbility] Prefab ou ProjectileData não configurado em '{data.abilityName}'.");
            return;
        }

        // Dano escalado com Intelligence
        //float intelligence = owner.stats.GetStat(StatType.Intelligence)?.maxValue ?? 0f;
        float damage = _config.projectileData.damages[0] * _config.damageMultiplier;
        float[] damages = { damage, 0f };

        var stack = new AttackStack();
        stack.SetValues(owner, DamageType.Physical, damages, bypassIFrames: false,
            hitParticle: _config.projectileData.hitParticle);

        // Spawn na altura do peito, na direção do modelo
        Vector3 spawnPos = owner.model.transform.position + Vector3.up * 1.2f;
        Quaternion rot = Quaternion.LookRotation(owner.model.transform.forward);

        var projectile = Object.Instantiate(_config.projectileData.prefab, spawnPos, rot);
        projectile.Initialize(stack, _config.projectileData);
    }
}
