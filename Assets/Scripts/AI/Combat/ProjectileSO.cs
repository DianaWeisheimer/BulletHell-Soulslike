using UnityEngine;

/// <summary>
/// Dados de um tipo de projétil.
/// Compartilhado entre múltiplos AttackDefinitions — um SlashProjectile pode ser
/// usado por inimigos diferentes com danos diferentes (o scaling é aplicado no spawn).
/// </summary>
[CreateAssetMenu(fileName = "Projectile", menuName = "Combat/Projectile")]
public class ProjectileSO : ScriptableObject
{
    [Header("Prefab")]
    [Tooltip("Prefab com o componente Projectile. Considere usar Object Pooling aqui no futuro.")]
    public Projectile prefab;

    [Header("Movimento")]
    public float speed    = 12f;
    public float lifetime = 4f;

    [Header("Dano base")]
    [Tooltip("Índices: 0=Physical, 1=TrueDamage. Scaling é somado pelo AttackDefinition no spawn.")]
    public float[] damages = { 10f, 0f };

    [Header("Efeitos")]
    public ParticleSystem hitParticle;
    // public List<StatusEffectSO> statusEffects;  // expanda conforme necessário
}
