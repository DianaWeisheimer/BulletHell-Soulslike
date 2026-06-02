using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// MonoBehaviour central de qualquer entidade do jogo.
/// 
/// RESPONSABILIDADES:
///   - Ser o dono do loop Update/FixedUpdate
///   - Inicializar o Character e seus módulos via Initialize()
///   - Reagir a eventos críticos do Character (morte, revive)
///   - Conectar e desconectar eventos para evitar memory leaks
/// 
/// NÃO PERTENCE AQUI:
///   - Spawnar o modelo 3D              → quem instanciar o prefab (PartyManager, EnemySpawner)
///   - Decidir role (Player/Companion)  → PlayerHandler / CompanionHandler
///   - Lógica de movimento              → PlayerController / MovementType
///   - Lógica de combat                 → CombatHandler
/// </summary>
public class CharacterCore : MonoBehaviour
{
    // ── Referências ───────────────────────────────────────────────────────────
    public CharacterData characterData;
    [SerializeField] private Character _character;
    [SerializeField] private HealthBar _healthBar;

    /// <summary>Acesso somente-leitura ao Character para handlers externos.</summary>
    public Character character => _character;

    // ── Estado ────────────────────────────────────────────────────────────────

    private bool _initialized;

    // ── Inicialização ─────────────────────────────────────────────────────────

    /// <summary>
    /// Ponto de entrada único. Chamado por quem instancia o prefab
    /// (PartyManager, EnemySpawner, etc.) após ter o modelo pronto.
    ///
    /// Ordem obrigatória:
    ///   1. Character.Initialize  — dados base e módulos
    ///   2. Inscrição nos eventos — depois que os módulos existem
    /// </summary>
    /// 
    private void Start()
    {
        if (characterData == null)
        {
            return;
        }

        Initialize(characterData, characterData.characterModel);
    }

    public void Initialize(CharacterData data, CharacterModel model)
    {
        if (_initialized)
        {
            Debug.LogWarning($"[CharacterCore] {name} já foi inicializado.");
            return;
        }

        CharacterModel characterModel = Instantiate(model, transform);

        _character.Initialize(this, data, characterModel);
        if(_character.IsPlayer) GetComponent<PlayerController>().Initialize(this, characterModel.animator, characterModel.transform); // TODO: passar referências corretas
        if(_character.IsEnemy) InitializeEnemy(data);
        if (_healthBar != null) _healthBar.Initialize(character);
        SubscribeToEvents();

        _initialized = true;
    }

    private void InitializeEnemy(CharacterData data)
    {
        AIBrain brain = Instantiate(data.brain, transform);
        brain.Initialize(this, GetComponent<NavMeshAgent>());
    }
    // ── Loop principal ────────────────────────────────────────────────────────

    private void Update()
    {
        if (!_initialized || _character.isDead) return;

        //_character.statusEffects.Update();
        _character.abilityHolder.Tick();
    }

    private void FixedUpdate()
    {
        if (!_initialized || _character.isDead) return;

        _character.stats.Recharge();
    }

    // ── Eventos ───────────────────────────────────────────────────────────────

    private void SubscribeToEvents()
    {
        _character.stats.Died += OnDied;
        _character.stats.UpdatedStats += OnStatsUpdated;
    }

    private void UnsubscribeFromEvents()
    {
        if (!_initialized) return;

        _character.stats.Died -= OnDied;
        _character.stats.UpdatedStats -= OnStatsUpdated;
    }

    // ── Reações a eventos ─────────────────────────────────────────────────────

    /// <summary>
    /// Reage à morte disparada pelo CharacterStats quando HP chega a zero.
    /// Aqui ficam todas as consequências de morrer: animação, ragdoll,
    /// notificação de sistemas externos, drops, etc.
    /// </summary>
    private void OnDied()
    {
        _character.Die();

        if (character.IsEnemy)
        {
            if(characterData.xPCointainer != null)
            {
                XPContainer xpContainer = Instantiate(characterData.xPCointainer, transform.position, Quaternion.identity);
                xpContainer.Initialize(characterData.xpReward);
            }

            Destroy(gameObject); // destrói o inimigo após 5 segundos (tempo para animação de morte)
        }
        //_character.animation.TriggerDeath();

        // Notifica sistemas externos que precisam saber da morte
        // Ex: AggroTable, PartyManager, QuestSystem, SpawnManager
        //GameEventsManager.instance.characterEvents.CharacterDied(_character);

        Debug.Log($"[CharacterCore] {_character.characterName} morreu.");
    }

    /// <summary>
    /// Reage a qualquer mudança de stat (equipamento, level up, buff).
    /// Normalmente usado para notificar a UI.
    /// </summary>
    private void OnStatsUpdated()
    {
        // Ex: GameEventsManager.instance.uiEvents.UpdateStatsUI(_character);
    }

    /// <summary>
    /// Revive o personagem. Chamado externamente (item, habilidade de party, etc.)
    /// </summary>
    public void Revive(float healthPercentage = 50f)
    {
        if (!_character.isDead) return;

        _character.Revive(healthPercentage);
        //_character.animation.TriggerRevive();

        Debug.Log($"[CharacterCore] {_character.characterName} reviveu com {healthPercentage}% de vida.");
    }

    // ── Cleanup ───────────────────────────────────────────────────────────────

    private void OnDestroy()
    {
        UnsubscribeFromEvents();
    }
}