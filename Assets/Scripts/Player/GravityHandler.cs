using UnityEngine;

/// <summary>
/// Classe auxiliar pura (não MonoBehaviour) responsável por gravidade e ground check.
/// Reutilizável em qualquer MovementType que precise de gravidade.
/// </summary>
public class GravityHandler
{
    public Vector3 velocity;
    public bool grounded;

    private readonly float _gravity;
    private readonly float _groundDistance;
    private readonly LayerMask _groundMask;
    private readonly CharacterController _controller;
    private readonly Transform _groundCheck;
    private readonly Transform _slopeCheck;
    private readonly Animator _animator;

    // Pequeno valor negativo para manter o player "grudado" no chão
    private const float GroundedVelocityY = -2f;

    public GravityHandler(
        float gravity,
        CharacterController controller,
        Transform groundCheck,
        float groundDistance,
        Transform slopeCheck,
        LayerMask groundMask,
        Animator animator)
    {
        _gravity = gravity;
        _controller = controller;
        _groundCheck = groundCheck;
        _groundDistance = groundDistance;
        _slopeCheck = slopeCheck;
        _groundMask = groundMask;
        _animator = animator;
    }

    /// <summary>Deve ser chamado no FixedUpdate do MovementType.</summary>
    public void Tick(bool freezeGravity)
    {
        CheckGround();

        if (freezeGravity) return;

        if (grounded && velocity.y < 0f)
            velocity.y = GroundedVelocityY;

        velocity.y += _gravity * Time.deltaTime;
        _controller.Move(velocity * Time.deltaTime);
    }

    private void CheckGround()
    {
        grounded = Physics.CheckSphere(_groundCheck.position, _groundDistance, _groundMask);
        _animator?.SetBool(PlayerController.HashGrounded, grounded);
    }

    /// <summary>Aplica impulso de pulo. Calcule a velocidade Y fora e passe aqui.</summary>
    public void ApplyJumpVelocity(float jumpHeight)
    {
        // v = sqrt(h * -2 * g)
        velocity.y = Mathf.Sqrt(jumpHeight * -2f * _gravity);
    }

    /// <summary>Verifica se está numa slope e retorna a normal, útil para ajuste de movimento.</summary>
    public bool OnSlope(out Vector3 slopeNormal)
    {
        slopeNormal = Vector3.up;
        if (_slopeCheck == null) return false;

        if (Physics.Raycast(_slopeCheck.position, Vector3.down, out RaycastHit hit, 0.5f, _groundMask))
        {
            if (hit.normal != Vector3.up)
            {
                slopeNormal = hit.normal;
                return true;
            }
        }
        return false;
    }
}