using UnityEngine;

/// <summary>
/// Volume que representa o corpo de uma entidade para fins de receber dano.
/// Deve ter um Collider (não trigger) na layer "Hurtbox".
///
/// NÃO use trigger — o SphereCastAll detecta colliders normais.
/// Configure a layer como "Hurtbox" e garanta que ela não colide
/// com nada além das queries de código (Physics.LayerCollisionMatrix).
/// </summary>
public class HurtBox : MonoBehaviour
{
    public Character character { get; private set; }
    private CharacterCore _core;

    public void Initialize(Character character, CharacterCore core)
    {
        this.character = character;
        _core = core;
    }

    /// <summary>
    /// Chamado pelo WeaponObject após validar que não há obstáculo.
    /// </summary>
    public void ReceiveHit(AttackStack attackStack)
    {
        if (character == null || character.isDead) return;
        // Não acerta a si mesmo
        if (attackStack.attacker == character) return;
        character.stats.TakeDamage(attackStack);
    }
}