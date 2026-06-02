using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// MovementType para movimento padrão no chão.
/// Contém seus próprios dados e se inscreve/desinscreve nos eventos de input via Enter/Exit.
/// </summary>
public class MovementTypeGround : MovementType
{
    // ── Dados próprios deste modo ─────────────────────────────────────────────
    [Header("Movement")]
    [SerializeField] private float baseSpeed = 5f;
    [SerializeField] private float sprintSpeed = 9f;
    [SerializeField] private float turnSpeed = 0.1f;
    public CinemachineCamera lockonCamera;
    public float lockonRange;
    [SerializeField] private LayerMask lockonMask;

    [Header("Jump")]
    [SerializeField] private float jumpHeight = 2f;
    [SerializeField] private float jumpChargeTime = 0.15f;
    [SerializeField] private bool canDoubleJump = true;
    [SerializeField, Range(0f, 100f)]
    private float doubleJumpHeightPercent = 50f;

    [Header("Evade / Roll")]
    [SerializeField] private float rollSpeed = 8f;
    [SerializeField] private float rollDuration = 0.4f;
    [SerializeField] private float rollCooldown = 0.8f;

    [Header("Crouch")]
    [SerializeField] private float crouchHeight = 1.25f;
    [SerializeField] private float crouchCenterY = 0.6f;
    [SerializeField] private float normalHeight = 2f;
    [SerializeField] private float normalCenterY = 1f;
    [SerializeField] private GameObject crouchCamera;

    [Header("Gravity / Ground Check")]
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float groundDistance = 0.3f;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private Transform slopeCheck;
    [SerializeField] private LayerMask groundMask;

    // ── Estado interno ────────────────────────────────────────────────────────
    private GravityHandler _gravity;
    [SerializeField]private CombatHandler _combatHandler;
    public LockonHandler _lockonHandler;
    private MouseTracker _mouseTracker;
    private float _currentSpeed;
    private float _turnVelocity;
    private bool _sprinting;
    private bool _crouching;
    private bool _rolling;
    private float _lastRollTime = -99f;
    private int _jumpsUsed;
    private bool _wasGrounded;

    private const float SpeedChangeRate = 6f;
    private const float FOVChangeRate = 12f;

    // ── Ciclo de vida ─────────────────────────────────────────────────────────

    protected override void OnEnter()
    {
        _gravity = new GravityHandler(
            gravity,
            Controller.characterController,
            groundCheck,
            groundDistance,
            slopeCheck,
            groundMask,
            Controller.animator);

        _combatHandler = new CombatHandler(Controller);
        _lockonHandler = new LockonHandler(Controller, Controller.transform, lockonCamera, lockonRange, lockonMask);
        _mouseTracker = new MouseTracker(Mouse.current.position.ReadValue());

        _currentSpeed = baseSpeed;

        // Inscrição nos eventos de input
        var input = GameEventsManager.instance.inputEvents;
        input.onMovePressed += HandleMove;
        input.onJumpPressed += HandleJump;
        input.onSprintPressed += HandleSprint;
        input.onCrouchPressed += HandleCrouch;
        input.onEvadePressed += HandleEvade;
        input.onAttackPressed += HandleAttack;
        input.onRightClickPressed += HandleRightClick;
        input.onAbilityPressed += HandleAbility;
        input.onLockOnPressed += HandleLockOn;
        input.onSwitchLockOnPressed += HandleSwitchLockOn;
        input.onConsumePressed += HandleConsume;

        Controller.core.character.model.animationEvents.WeaponCollider += _combatHandler.SetWeaponCollider;
    }

    protected override void OnExit()
    {
        // Garante desincrição limpa — sem leaks
        var input = GameEventsManager.instance.inputEvents;
        input.onMovePressed -= HandleMove;
        input.onJumpPressed -= HandleJump;
        input.onSprintPressed -= HandleSprint;
        input.onCrouchPressed -= HandleCrouch;
        input.onEvadePressed -= HandleEvade;
        input.onAttackPressed -= HandleAttack;
        input.onRightClickPressed -= HandleRightClick;
        input.onAbilityPressed -= HandleAbility;
        input.onLockOnPressed -= HandleLockOn;
        input.onSwitchLockOnPressed -= HandleSwitchLockOn;
        input.onConsumePressed -= HandleConsume;

        // Reseta estado visual ao sair do modo
        if (_crouching) ResetCrouch();
        StopSprint();
    }

    // ── Loop ──────────────────────────────────────────────────────────────────

    public override void TickUpdate()
    {
        // Detecta quando o player toca o chão para resetar pulos
        bool grounded = _gravity.grounded;
        if (grounded && !_wasGrounded)
            _jumpsUsed = 0;
        _wasGrounded = grounded;

        // Interpola speed para evitar mudanças abruptas
        float targetSpeed = _sprinting ? sprintSpeed : baseSpeed;
        //float targetFOV = _sprinting ? 75 : 70;
        _currentSpeed = Mathf.MoveTowards(_currentSpeed, targetSpeed, SpeedChangeRate * Time.deltaTime);
        //Controller.cinemachineCam.Lens.FieldOfView = Mathf.MoveTowards(Controller.cinemachineCam.Lens.FieldOfView, targetFOV, FOVChangeRate * Time.deltaTime);

        if (_lockonHandler.lockedTarget) { HandleLockonMovement(); }
        else if (!_lockonHandler.lockedTarget) { HandleMovement(); }

        _gravity.Tick(Controller.freezeGravity);
        _mouseTracker.Tick();
        _lockonHandler.Tick();

    }

    public override void Tick()
    {
        Vector2 mouseDir = new Vector2(_mouseTracker.speedX, 0);
        if (mouseDir.sqrMagnitude > .02f)
        {
            _lockonHandler.SwitchTargetByMouse(mouseDir.normalized);
        }
    }

    // ── Movimento ─────────────────────────────────────────────────────────────

    private void HandleMovement()
    {
        Vector3 direction = new Vector3(Controller.moveAxis.x, 0f, Controller.moveAxis.y);

        if (direction.sqrMagnitude < 0.0001f || Controller.freezeMovement)
        {
            UpdateSpeedAnimator(Controller.characterController.velocity.magnitude);
            return;
        }

        direction.Normalize();

        // Calcula ângulo em relação à câmera
        float targetAngle = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg
                          + Controller.cam.eulerAngles.y;

        float angle = Mathf.SmoothDampAngle(
            Controller.playerModel.eulerAngles.y,
            targetAngle,
            ref _turnVelocity,
            turnSpeed);

        Controller.playerModel.rotation = Quaternion.Euler(0f, angle, 0f);

        Vector3 moveDir = Quaternion.Euler(0f, targetAngle, 0f) * Vector3.forward;
        Controller.characterController.Move(
            moveDir * Controller.moveAxis.magnitude * _currentSpeed * Time.deltaTime);

        Controller.moveDir = moveDir;
        UpdateSpeedAnimator(Controller.characterController.velocity.magnitude);
    }

    public void HandleLockonMovement()
    {
        if (_lockonHandler.lockOnTarget == null)
        {
            bool foundTarget = _lockonHandler.FindLockOnTarget();

            if (foundTarget == false)
            {
                _lockonHandler.UnlockTarget();
                return;
            }
        }

        if (Vector3.Distance(transform.position, _lockonHandler.lockOnTarget.position) >= _lockonHandler.lockOnRange * 3)
        {
            _lockonHandler.UnlockTarget();
            return;
        }

        Vector3 direction = new Vector3(Controller.moveAxis.x, 0, Controller.moveAxis.y);
        direction = direction.x * Controller.cam.right.normalized + direction.z * Controller.cam.forward.normalized;
        direction.y = 0;

        Vector3 lookDirection = _lockonHandler.lockOnTarget.position - Controller.transform.position;
        lookDirection = new Vector3(lookDirection.x, 0, lookDirection.z);
        lookDirection.Normalize();

        Controller.playerModel.transform.rotation = Quaternion.Slerp(Controller.playerModel.transform.rotation, Quaternion.LookRotation(lookDirection), 20 * Time.deltaTime);
        Controller.transform.rotation = Quaternion.Slerp(Controller.transform.rotation, Quaternion.LookRotation(lookDirection), 5 * Time.deltaTime);

        Controller.animator.SetFloat("Speed", direction.magnitude);

        if (Controller.moveAxis.magnitude == 0 || Controller.freezeMovement)
        {
            return;
        }

        Controller.characterController.Move(direction.normalized * Controller.moveAxis.magnitude * _currentSpeed * Time.deltaTime);
        Controller.moveDir = direction;
    }

    private void UpdateSpeedAnimator(float speed)
    {
        if (Controller.animator)
            Controller.animator.SetFloat(PlayerController.HashSpeed, speed);
    }

    // ── Ações ─────────────────────────────────────────────────────────────────

    public override void HandleJump()
    {
        if (Controller.freezeJump) return;

        // Pulo do chão
        if (_gravity.grounded && _jumpsUsed == 0)
        {
            StartCoroutine(JumpRoutine(jumpHeight));
            return;
        }

        // Double jump — só no ar, com limite de 1 uso entre aterrizagens
        if (canDoubleJump && !_gravity.grounded && _jumpsUsed == 1)
        {
            float doubleHeight = jumpHeight * (doubleJumpHeightPercent / 100f);
            StartCoroutine(JumpRoutine(doubleHeight));
        }
    }

    private IEnumerator JumpRoutine(float height)
    {
        _jumpsUsed++;
        Controller.animator?.SetTrigger(PlayerController.HashJump);
        yield return new WaitForSeconds(jumpChargeTime);
        _gravity.ApplyJumpVelocity(height);
    }

    public override void HandleSprint(bool sprinting)
    {
        if (sprinting && _gravity.grounded)
        {
            _sprinting = true;
            Controller.animator?.SetBool(PlayerController.HashSprint, true);
        }
        else if (!sprinting)
        {
            StopSprint();
        }
    }

    private void StopSprint()
    {
        _sprinting = false;
        Controller.animator?.SetBool(PlayerController.HashSprint, false);
    }

    public override void HandleCrouch()
    {
        if (!_gravity.grounded) return;

        if (!_crouching)
        {
            _crouching = true;
            crouchCamera?.SetActive(true);
            Controller.animator?.SetBool(PlayerController.HashCrouch, true);
            Controller.characterController.height = crouchHeight;
            Controller.characterController.center = new Vector3(0f, crouchCenterY, 0f);
        }
        else
        {
            ResetCrouch();
        }
    }

    private void ResetCrouch()
    {
        _crouching = false;
        crouchCamera?.SetActive(false);
        Controller.animator?.SetBool(PlayerController.HashCrouch, false);
        Controller.characterController.height = normalHeight;
        Controller.characterController.center = new Vector3(0f, normalCenterY, 0f);
    }

    public override void HandleEvade()
    {
        if (_rolling) return;
        if (Time.time < _lastRollTime + rollCooldown) return;

        StartCoroutine(RollRoutine());
    }

    private IEnumerator RollRoutine()
    {
        _rolling = true;
        _lastRollTime = Time.time;
        bool wasSprinting = _sprinting;

        Controller.animator?.SetBool(PlayerController.HashEvade, true);

        Vector3 rollDir;

        if (_lockonHandler.lockedTarget)
        {
            // Em lockon: roll na direção do input relativo à câmera
            // igual ao HandleLockonMovement, mas normalizado para o roll
            Vector3 input = new Vector3(Controller.moveAxis.x, 0f, Controller.moveAxis.y);

            if (input.sqrMagnitude > 0.01f)
            {
                rollDir = input.x * Controller.cam.right.normalized
                        + input.z * Controller.cam.forward.normalized;
                rollDir.y = 0f;
                rollDir.Normalize();
            }
            else
            {
                // Sem input em lockon: roll para trás (afasta do inimigo)
                rollDir = -Controller.playerModel.forward;
            }
        }
        else
        {
            // Fora de lockon: comportamento original
            rollDir = Controller.moveDir.sqrMagnitude > 0.01f
                ? Controller.moveDir
                : Controller.playerModel.forward;
        }

        float elapsed = 0f;
        while (elapsed < rollDuration)
        {
            Controller.characterController.Move(rollDir * rollSpeed * Time.deltaTime);
            elapsed += Time.deltaTime;
            yield return null;
        }

        _rolling = false;
        Controller.animator?.SetBool(PlayerController.HashEvade, false);

        if (wasSprinting)
        {
            _sprinting = true;
            Controller.animator?.SetBool(PlayerController.HashSprint, true);
        }
    }

    // ── Stubs para extensão ───────────────────────────────────────────────────
    // Ataques, lock-on e consume devem ser delegados para seus respectivos handlers.
    // Esses métodos existem aqui como pontos de entrada — implemente conforme o sistema crescer.

    public override void HandleAttack(InputAction.CallbackContext ctx)
    {
        if (ctx.performed) _combatHandler.Attack(false);
    }

    public override void HandleRightClick(InputAction.CallbackContext ctx)
    {
        
    }

    public override void HandleAbility(InputAction.CallbackContext ctx)
    {
        Controller.core.character.abilityHolder.UseAbility(0);
    }

    public override void HandleLockOn()
    {
        _lockonHandler.LockOnTarget();
    }

    public override void HandleSwitchLockOn()
    {
        // Ex: lockOnHandler.SwitchTarget();
    }

    public override void HandleConsume()
    {
        // Ex: inventoryHandler.UseConsumable();
    }
}