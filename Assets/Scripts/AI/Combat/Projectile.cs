using UnityEngine;

/// <summary>
/// Projétil genérico — move-se para frente e aplica dano ao acertar um HurtBox.
/// É intencionalmente burro: toda lógica de dano já vem calculada no AttackStack.
///
/// Para projéteis com comportamento especial (homing, bounce, AoE),
/// herde desta classe e sobrescreva os métodos virtuais.
/// </summary>
[RequireComponent(typeof(Collider))]
public class Projectile : MonoBehaviour
{
    // ── Estado (injetado pelo AttackExecutor) ─────────────────────────────────

    private AttackStack _stack;
    private float _speed;
    private bool _initialized;

    // ── Inicialização ─────────────────────────────────────────────────────────

    public void Initialize(AttackStack stack, ProjectileSO data)
    {
        _stack       = stack;
        _speed       = data.speed;
        _initialized = true;

        Destroy(gameObject, data.lifetime);
    }

    // ── Movimento ─────────────────────────────────────────────────────────────

    protected virtual void Update()
    {
        if (!_initialized) return;
        transform.Translate(Vector3.forward * _speed * Time.deltaTime);
    }

    // ── Impacto ───────────────────────────────────────────────────────────────

    private void OnTriggerEnter(Collider other)
    {
        if (!_initialized) return;

        var hurtBox = other.GetComponent<HurtBox>();
        if (hurtBox == null) return;
        if (_stack.attacker == hurtBox.character) return; // não acerta a si mesmo

        CharacterType attackerType = _stack.attacker.type;
        if(attackerType == hurtBox.character.type) return; // não acerta aliados do mesmo tipo

        OnHit(hurtBox);
    }

    /// <summary>
    /// Ponto de extensão para subclasses.
    /// Base: aplica dano e destrói o projétil.
    /// </summary>
    protected virtual void OnHit(HurtBox hurtBox)
    {
        hurtBox.ReceiveHit(_stack);
        SpawnHitParticle();
        Destroy(gameObject);
    }

    private void SpawnHitParticle()
    {
        if (_stack?.hitParticle == null) return;
        Instantiate(_stack.hitParticle, transform.position, transform.rotation);
    }
}
