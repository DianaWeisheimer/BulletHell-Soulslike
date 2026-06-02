using System;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Orquestrador central do movimento do player.
/// Responsabilidades: manter referências compartilhadas, gerenciar qual MovementType está ativo,
/// e expor estado de movimento (não lógica).
/// Lógica de movimento fica nos MovementType.
/// </summary>
public class PlayerController : MonoBehaviour
{
    public CharacterCore core;
    // ?? Referências compartilhadas ??????????????????????????????????????????
    [Header("Components")]
    public CharacterController characterController;
    public Animator animator;
    public Transform playerModel;
    public Transform cam;
    public CinemachineCamera cinemachineCam;

    // ?? MovementTypes ???????????????????????????????????????????????????????
    [Header("Movement Types")]
    [SerializeField] private MovementMode startingMode = MovementMode.Ground;
    private Dictionary<MovementMode, MovementType> _movementMap;
    private MovementType _activeMovement;

    // ?? Estado compartilhado (lido pelos MovementTypes) ?????????????????????
    [Header("Shared State")]
    public Vector2 moveAxis;
    public Vector3 moveDir;
    public bool freezeMovement;
    public bool freezeGravity;
    public bool freezeJump;

    // ?? Animator hashes (static para evitar alocações por string) ???????????
    public static readonly int HashDirection = Animator.StringToHash("Direction");
    //public static readonly int HashDirY = Animator.StringToHash("DirectionY");
    public static readonly int HashGrounded = Animator.StringToHash("Grounded");
    public static readonly int HashSpeed = Animator.StringToHash("Speed");
    public static readonly int HashSprint = Animator.StringToHash("Sprint");
    public static readonly int HashCrouch = Animator.StringToHash("Crouch");
    public static readonly int HashJump = Animator.StringToHash("Jump");
    public static readonly int HashEvade = Animator.StringToHash("Evade");

    // ?? Inicialização ????????????????????????????????????????????????????????

    /// <summary>
    /// Chamado pelo CharacterCore/PlayerHandler após montar todas as referências.
    /// </summary>

    public void Initialize(CharacterCore core, Animator anim, Transform model)
    {
        this.core = core;
        animator = anim;
        playerModel = model;
        cam = Camera.main.transform;

        BuildMovementMap();
        ChangeMovementType(startingMode);
    }

    private void BuildMovementMap()
    {
        _movementMap = new Dictionary<MovementMode, MovementType>();

        // Todos os MovementTypes devem já estar no mesmo GameObject (configurados no prefab)
        var types = GetComponents<MovementType>();
        foreach (var mt in types)
        {
            if (!_movementMap.ContainsKey(mt.Mode))
                _movementMap[mt.Mode] = mt;
            else
                Debug.LogWarning($"[PlayerController] Dois MovementTypes com o mesmo mode: {mt.Mode}");
        }
    }

    // ?? Loop principal ???????????????????????????????????????????????????????

    private void Update()
    {
        _activeMovement?.TickUpdate();

        // Animator de direção fica aqui pois é agnóstico ao MovementType
        if (animator)
        {
            //animator.SetFloat(HashDirX, moveAxis.x, 0.1f, Time.deltaTime);
            float directionMagnitude = moveAxis.magnitude;
            if (directionMagnitude < 0.01f) directionMagnitude = 0f;
            animator.SetFloat(HashDirection, directionMagnitude, 0.1f, Time.deltaTime);
        }
    }

    private void FixedUpdate()
    {
        _activeMovement?.Tick();
    }

    // ?? Troca de MovementType ????????????????????????????????????????????????

    public void ChangeMovementType(MovementMode mode)
    {
        if (!_movementMap.TryGetValue(mode, out var next))
        {
            Debug.LogWarning($"[PlayerController] MovementType não encontrado para o modo: {mode}");
            return;
        }

        _activeMovement?.Exit();
        _activeMovement = next;
        _activeMovement.Enter(this);
    }

    public MovementMode ActiveMode => _activeMovement?.Mode ?? MovementMode.Ground;

    // ?? Utilitários de estado ????????????????????????????????????????????????

    public void FreezeAll(bool freeze)
    {
        freezeMovement = freeze;
        freezeGravity = freeze;
        freezeJump = freeze;
    }

    public void FreezeForAttack(bool freeze)
    {
        freezeMovement = freeze;
        freezeJump = freeze;
    }
}