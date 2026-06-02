using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Enum que identifica cada modo de movimento.
/// Use isso em vez de índices de array para trocar de MovementType.
/// </summary>
public enum MovementMode
{
    Ground,
    Combat,
    Swim,
    Climb,
    Mount
}

/// <summary>
/// Classe base para todos os tipos de movimento.
/// Cada subclasse é responsável por:
///   - Seus próprios dados (speed, gravity, etc.)
///   - Inscrever/desinscrever nos eventos de input no Enter/Exit
///   - Implementar a lógica de movimento no Tick/TickUpdate
/// </summary>
public abstract class MovementType : MonoBehaviour
{
    // Modo que esta instância representa — configure no Inspector
    [field: SerializeField] public MovementMode Mode { get; private set; }

    // Referência ao controller (injetada pelo Enter)
    protected PlayerController Controller { get; private set; }

    // ?? Ciclo de vida ????????????????????????????????????????????????????????

    /// <summary>
    /// Chamado quando este MovementType se torna ativo.
    /// Inscreva-se nos eventos de input aqui.
    /// </summary>
    public void Enter(PlayerController controller)
    {
        Controller = controller;
        OnEnter();
    }

    /// <summary>
    /// Chamado quando este MovementType é desativado.
    /// Desincreva-se dos eventos de input aqui.
    /// </summary>
    public void Exit()
    {
        OnExit();
        Controller = null;
    }

    protected abstract void OnEnter();
    protected abstract void OnExit();

    // ?? Loop de atualização ??????????????????????????????????????????????????

    /// <summary>Update — lógica não-física (animações, rotação, lógica de estado)</summary>
    public virtual void TickUpdate() { }

    /// <summary>FixedUpdate — lógica física (movimento, gravidade)</summary>
    public virtual void Tick() { }

    // ?? Ações (override somente o que este modo suporta) ?????????????????????

    public virtual void HandleMove(Vector2 axis) { Controller.moveAxis = axis; }
    public virtual void HandleJump() { }
    public virtual void HandleSprint(bool sprinting) { }
    public virtual void HandleCrouch() { }
    public virtual void HandleEvade() { }
    public virtual void HandleAttack(InputAction.CallbackContext ctx) { }
    public virtual void HandleRightClick(InputAction.CallbackContext ctx) { }
    public virtual void HandleAbility(InputAction.CallbackContext ctx) { }
    public virtual void HandleLockOn() { }
    public virtual void HandleSwitchLockOn() { }
    public virtual void HandleConsume() { }
    public virtual void LockOnTarget() { }
}