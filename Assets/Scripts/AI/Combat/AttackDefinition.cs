using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Define um ataque completo de uma entidade.
/// Configurado no CharacterData como lista de ataques disponíveis.
/// O timing de spawn dos projéteis é controlado por Animation Events — sem delays por código.
/// </summary>
[CreateAssetMenu(fileName = "AttackDefinition", menuName = "Combat/Attack Definition")]
public class AttackDefinition : ScriptableObject
{
    [Header("Animation")]
    [Tooltip("Trigger exato no Animator Controller.")]
    public string animationTrigger;

    [Header("Damage Scaling")]
    public StatType scalingStat = StatType.Strength;

    [Tooltip("Multiplicador de scaling. 1.0 = 100% do stat é adicionado ao dano base.")]
    [Range(0f, 2f)]
    public float scalingMultiplier = 0.5f;

    [Header("Projectile Spawns")]
    [Tooltip("Cada entrada corresponde a um índice chamado pelo Animation Event SpawnProjectile(index).")]
    public List<ProjectileSpawn> projectileSpawns = new();

    // ── Consulta ──────────────────────────────────────────────────────────────

    public ProjectileSpawn GetSpawn(int index)
    {
        if (index < 0 || index >= projectileSpawns.Count)
        {
            Debug.LogWarning($"[AttackDefinition] Índice {index} fora do range em '{name}'.");
            return null;
        }

        return projectileSpawns[index];
    }

    /// <summary>
    /// Calcula o dano final do projétil aplicando scaling dos stats do atacante.
    /// Chamado pelo AttackExecutor no momento do spawn.
    /// </summary>
    public float[] CalculateDamages(ProjectileSpawn spawn, Character attacker)
    {
        float[] damages = new float[spawn.projectileData.damages.Length];
        spawn.projectileData.damages.CopyTo(damages, 0);

        float statValue  = attacker.stats.GetStat(scalingStat)?.maxValue ?? 0f;
        float scalingAdd = statValue * scalingMultiplier;

        // Scaling se aplica somente ao dano físico (índice 0) por padrão
        // Expanda conforme necessário para outros tipos
        if (damages.Length > 0)
            damages[0] += scalingAdd;

        return damages;
    }
}

/// <summary>
/// Dados de um único spawn de projétil dentro de um AttackDefinition.
/// O índice nesta lista deve corresponder ao índice passado pelo Animation Event.
/// </summary>
[Serializable]
public class ProjectileSpawn
{
    public ProjectileSO projectileData;

    [Header("Posicionamento")]
    [Tooltip("Offset em espaço local do atacante. (0,1,0.5) = 1 unidade acima, 0.5 à frente.")]
    public Vector3 spawnOffset = new(0f, 1f, 0.5f);

    [Header("Direção")]
    public ProjectileDirection directionMode = ProjectileDirection.Forward;

    [Tooltip("Ângulo de desvio em graus. Usado em Spread e Random.")]
    public float spreadAngle = 15f;
}

public enum ProjectileDirection
{
    Forward,          // direto para frente do atacante
    AtTarget,         // em direção ao alvo atual
    Spread,           // forward + spreadAngle no eixo Y
    SpreadNegative,   // forward - spreadAngle no eixo Y
    Random,           // direção aleatória dentro de spreadAngle
}
