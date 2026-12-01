using UnityEngine;

namespace Faisca
{
    /// <summary>
    /// Movimento da Faísca: andar, correr, pular (com coyote time, buffer e pulo variável)
    /// e escalar (cipós/escadas com o componente Climbable). Também alimenta o Animator.
    ///
    /// Parâmetros esperados no Animator:
    ///   Speed (float), IsRunning (bool), IsGrounded (bool), VerticalSpeed (float),
    ///   IsClimbing (bool), ClimbSpeed (float), Hurt (trigger), IsDead (bool)
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Andar e correr")]
        [SerializeField] private float walkSpeed = 5f;
        [SerializeField] private float runSpeed = 8.5f;
        [SerializeField] private float acceleration = 60f;
        [SerializeField] private float deceleration = 70f;
        [Tooltip("Quanto do controle horizontal sobra no ar (1 = igual ao chão).")]
        [SerializeField, Range(0f, 1f)] private float airControl = 0.8f;

        [Header("Pulo")]
        [SerializeField] private float jumpForce = 13f;
        [Tooltip("Tempo em que ainda dá para pular depois de sair da beirada.")]
        [SerializeField] private float coyoteTime = 0.1f;
        [Tooltip("Se apertar pulo um pouco antes de tocar o chão, o pulo acontece mesmo assim.")]
        [SerializeField] private float jumpBufferTime = 0.1f;
        [Tooltip("Soltar o botão no meio do pulo corta a subida (pulo curto x pulo alto).")]
        [SerializeField, Range(0f, 1f)] private float jumpCutMultiplier = 0.5f;
        [SerializeField] private float fallGravityMultiplier = 1.8f;
        [SerializeField] private float maxFallSpeed = 18f;

        [Header("Escalada")]
        [SerializeField] private float climbSpeed = 4f;
        [SerializeField, Range(0f, 1f)] private float climbHorizontalFactor = 0.5f;

        [Header("Detecção de chão")]
        [SerializeField] private Transform groundCheck;
        [SerializeField] private Vector2 groundCheckSize = new Vector2(0.5f, 0.1f);
        [SerializeField] private LayerMask groundLayer;

        // Componentes
        private Rigidbody2D rb;
        private Animator anim;
        private SpriteRenderer sprite;

        // Entrada
        private float inputX;
        private float inputY;
        private bool runHeld;
        private bool jumpReleased;

        // Estado
        private float baseGravity;
        private float coyoteCounter;
        private float jumpBufferCounter;
        private float knockbackTimer;
        private int climbableContacts;
        private bool wasGrounded;

        public bool IsGrounded { get; private set; }
        public bool IsClimbing { get; private set; }
        public bool ControlsEnabled { get; private set; } = true;
        public bool FacingRight { get; private set; } = true;

        // Hashes do Animator (mais rápido do que passar string toda hora)
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int RunningHash = Animator.StringToHash("IsRunning");
        private static readonly int GroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int VerticalHash = Animator.StringToHash("VerticalSpeed");
        private static readonly int ClimbingHash = Animator.StringToHash("IsClimbing");
        private static readonly int ClimbSpeedHash = Animator.StringToHash("ClimbSpeed");

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            anim = GetComponentInChildren<Animator>();
            sprite = GetComponentInChildren<SpriteRenderer>();
            baseGravity = rb.gravityScale;
            rb.freezeRotation = true;
        }

        private void Update()
        {
            ReadInput();
            TryStartClimb();
            UpdateFacing();
            UpdateAnimator();
        }

        private void FixedUpdate()
        {
            CheckGround();

            if (knockbackTimer > 0f)
            {
                knockbackTimer -= Time.fixedDeltaTime;
                ApplyGravityTweaks();
                return;
            }

            if (IsClimbing)
            {
                HandleClimb();
            }
            else
            {
                HandleHorizontal();
                HandleJump();
                ApplyGravityTweaks();
            }

            jumpReleased = false;
        }

        // ---------------- Entrada ----------------

        private void ReadInput()
        {
            if (!ControlsEnabled)
            {
                inputX = inputY = 0f;
                runHeld = false;
                return;
            }

            // Controles definidos em Input/GameInput.cs (Input System da Unity 6).
            Vector2 move = GameInput.Move;
            inputX = move.x;
            inputY = move.y;
            runHeld = GameInput.RunHeld;

            if (GameInput.JumpPressed) jumpBufferCounter = jumpBufferTime;
            else jumpBufferCounter -= Time.deltaTime;

            if (GameInput.JumpReleased) jumpReleased = true;
        }

        // ---------------- Chão ----------------

        private void CheckGround()
        {
            wasGrounded = IsGrounded;
            IsGrounded = groundCheck != null &&
                         Physics2D.OverlapBox(groundCheck.position, groundCheckSize, 0f, groundLayer);

            if (IsGrounded) coyoteCounter = coyoteTime;
            else coyoteCounter -= Time.fixedDeltaTime;

            if (IsGrounded && !wasGrounded && rb.linearVelocity.y <= 0.1f)
            {
                AudioManager.Play(Sfx.Land);
            }
        }

        // ---------------- Andar / correr ----------------

        private void HandleHorizontal()
        {
            float targetSpeed = inputX * (runHeld ? runSpeed : walkSpeed);
            float rate = Mathf.Abs(targetSpeed) > 0.01f ? acceleration : deceleration;
            if (!IsGrounded) rate *= airControl;

            float newX = Mathf.MoveTowards(rb.linearVelocity.x, targetSpeed, rate * Time.fixedDeltaTime);
            rb.linearVelocity = new Vector2(newX, rb.linearVelocity.y);
        }

        // ---------------- Pulo ----------------

        private void HandleJump()
        {
            if (jumpBufferCounter > 0f && coyoteCounter > 0f)
            {
                Jump(jumpForce);
            }

            // Pulo variável: soltou o botão subindo -> corta a subida.
            if (jumpReleased && rb.linearVelocity.y > 0f)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCutMultiplier);
            }
        }

        private void Jump(float force)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, force);
            jumpBufferCounter = 0f;
            coyoteCounter = 0f;
            AudioManager.Play(Sfx.Jump);
        }

        private void ApplyGravityTweaks()
        {
            // Cai mais rápido do que sobe: o pulo fica com sensação mais "firme".
            rb.gravityScale = rb.linearVelocity.y < 0f ? baseGravity * fallGravityMultiplier : baseGravity;

            if (rb.linearVelocity.y < -maxFallSpeed)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, -maxFallSpeed);
            }
        }

        // ---------------- Escalada ----------------

        private void TryStartClimb()
        {
            if (IsClimbing || climbableContacts <= 0 || !ControlsEnabled) return;

            // Começa a escalar ao apertar cima (ou baixo, se estiver no ar).
            bool wantsUp = inputY > 0.1f;
            bool wantsDown = inputY < -0.1f && !IsGrounded;
            if (wantsUp || wantsDown) StartClimb();
        }

        private void StartClimb()
        {
            IsClimbing = true;
            rb.gravityScale = 0f;
            rb.linearVelocity = Vector2.zero;
        }

        private void StopClimb()
        {
            IsClimbing = false;
            rb.gravityScale = baseGravity;
        }

        private void HandleClimb()
        {
            if (climbableContacts <= 0)
            {
                StopClimb();
                return;
            }

            // Pular solta da parede/cipó.
            if (jumpBufferCounter > 0f)
            {
                StopClimb();
                Jump(jumpForce * 0.85f);
                return;
            }

            // Chegou no chão descendo -> volta a andar.
            if (IsGrounded && inputY < 0f)
            {
                StopClimb();
                return;
            }

            rb.linearVelocity = new Vector2(inputX * climbSpeed * climbHorizontalFactor, inputY * climbSpeed);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<Climbable>() != null) climbableContacts++;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponent<Climbable>() == null) return;

            climbableContacts = Mathf.Max(0, climbableContacts - 1);
            if (climbableContacts == 0 && IsClimbing) StopClimb();
        }

        // ---------------- Visual ----------------

        private void UpdateFacing()
        {
            if (inputX > 0.01f) FacingRight = true;
            else if (inputX < -0.01f) FacingRight = false;

            if (sprite != null) sprite.flipX = !FacingRight;
        }

        private void UpdateAnimator()
        {
            if (anim == null) return;

            anim.SetFloat(SpeedHash, Mathf.Abs(rb.linearVelocity.x));
            anim.SetBool(RunningHash, runHeld && Mathf.Abs(inputX) > 0.01f);
            anim.SetBool(GroundedHash, IsGrounded);
            anim.SetFloat(VerticalHash, rb.linearVelocity.y);
            anim.SetBool(ClimbingHash, IsClimbing);
            // Usado como "Multiplier" do estado de escalada: animação para quando o jogador para.
            anim.SetFloat(ClimbSpeedHash, IsClimbing ? Mathf.Clamp01(Mathf.Abs(inputY) + Mathf.Abs(inputX)) : 1f);
        }

        // ---------------- API usada por outros scripts ----------------

        public void SetControlsEnabled(bool value)
        {
            ControlsEnabled = value;
            if (!value) jumpBufferCounter = 0f;
        }

        /// <summary>Empurrão ao levar dano. Tira o controle por "duration" segundos.</summary>
        public void ApplyKnockback(Vector2 velocity, float duration)
        {
            if (IsClimbing) StopClimb();
            rb.linearVelocity = velocity;
            knockbackTimer = duration;
        }

        /// <summary>Quique ao pisar num inimigo.</summary>
        public void Bounce(float force)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, force);
            coyoteCounter = 0f;
        }

        public void TeleportTo(Vector3 position)
        {
            if (IsClimbing) StopClimb();
            rb.linearVelocity = Vector2.zero;
            knockbackTimer = 0f;
            transform.SetParent(null); // caso estivesse em cima de uma plataforma móvel
            transform.position = position;
        }

        private void OnDrawGizmosSelected()
        {
            if (groundCheck == null) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(groundCheck.position, groundCheckSize);
        }
    }
}
