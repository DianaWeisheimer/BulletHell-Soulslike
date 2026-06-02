using UnityEngine;

public enum CharacterType
{
    Player,
    Enemy,
    Companion,
    NPC
}
/// <summary>
/// Agregador central de uma entidade do jogo.
/// 
/// RESPONSABILIDADES:
///   - Manter referências para todos os módulos da entidade
///   - Expor estado de alto nível (nome, tipo, vivo/morto)
///   - Inicializar os módulos na ordem correta
/// 
/// NÃO PERTENCE AQUI:
///   - Update / FixedUpdate  → CharacterCore (MonoBehaviour)
///   - Lógica de equipar     → CharacterEquipment
///   - Lógica de dano        → CharacterStats
///   - Lógica de animação    → CharacterAnimation
///   - Footstep / áudio      → MovementType ou AnimationEvents
/// </summary>
[System.Serializable]
public class Character
{
    // ── Identidade ────────────────────────────────────────────────────────────
    public string characterName { get; private set; }
    public CharacterType type { get; private set; }
    public bool isDead { get; private set; }

    // ── Módulos ───────────────────────────────────────────────────────────────
    // Todos [SerializeField] para serem visíveis/configuráveis no Inspector
    // quando Character for usado como campo de um MonoBehaviour.
    public CharacterCore core; // Referência de volta para o MonoBehaviour que controla a entidade
    [field: SerializeField] public CharacterStats stats { get; private set; }
    [field: SerializeField] public Inventory inventory { get; private set; }
    [field: SerializeField] public CharacterEquipment equipment { get; private set; }
    //[field: SerializeField] public CharacterStatusEffect statusEffects { get; private set; }
    //[field: SerializeField] public CharacterAnimation animation { get; private set; }
    [field: SerializeField] public AbilityHolder abilityHolder { get; private set; }
    //[field: SerializeField] public AggroTable aggroTable { get; private set; }

    // Referência ao modelo 3D — injetada pelo CharacterCore após instanciar o prefab
    public CharacterModel model { get; private set; }

    // ── Inicialização ─────────────────────────────────────────────────────────

    /// <summary>
    /// Inicializa todos os módulos na ordem correta.
    /// Chamado pelo CharacterCore após instanciar o modelo.
    /// 
    /// Ordem obrigatória:
    ///   1. Identidade (dados base do ScriptableObject)
    ///   2. Stats       (dependem dos dados base)
    ///   3. Equipment   (pode modificar stats via bônus de item)
    ///   4. Abilities   (podem depender de stats calculados)
    ///   5. Demais módulos (sem dependência de ordem entre si)
    /// </summary>
    public void Initialize(CharacterCore core, CharacterData data, CharacterModel characterModel)
    {
        // 1. Identidade
        this.core = core;
        characterName = data.characterName;
        type = data.characterType;
        isDead = false;
        model = characterModel;
        model.Initialize(this, core);
        // 2. Stats — base do sistema de combate
        stats.Initialize(core, data.baseStats);

        // 3. Equipment — pode adicionar bônus de stats
        equipment.Initialize(this);

        // 4. Abilities — podem escalar com stats
        abilityHolder.Initialize(this);

        // 5. Demais módulos
        //statusEffects.Initialize(this);
        //animation.Initialize(characterModel.animator);
        //aggroTable?.Initialize(this);
    }

    // ── Estado de vida ────────────────────────────────────────────────────────

    /// <summary>
    /// Marca o personagem como morto.
    /// Quem reage à morte (animação, ragdoll, drops) é o CharacterCore,
    /// que escuta o evento CharacterStats.Died.
    /// </summary>
    public void Die()
    {
        isDead = true;
    }

    /// <summary>
    /// Revive o personagem com uma porcentagem da vida máxima.
    /// </summary>
    public void Revive(float healthPercentage)
    {
        if (!isDead) return;

        isDead = false;
        stats.CalculateDerivedStats();

        float amount = stats.GetStat(StatType.Health).maxValue * Mathf.Clamp01(healthPercentage / 100f);
        stats.Heal(amount);
    }

    // ── Utilitários ───────────────────────────────────────────────────────────

    public bool IsPlayer => type == CharacterType.Player;
    public bool IsEnemy => type == CharacterType.Enemy;
    public bool IsCompanion => type == CharacterType.Companion;
    public bool IsNPC => type == CharacterType.NPC;

    public override string ToString() => $"{characterName} [{type}] — {(isDead ? "Dead" : "Alive")}";
}