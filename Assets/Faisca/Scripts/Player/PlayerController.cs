using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Faisca
{
    /// <summary>
    /// Controle do personagem Faísca: andar, correr, pular (com pulo variável,
    /// coyote time e buffer de pulo), escalar escadas, atravessar plataformas
    /// one-way, ser carregado por plataformas móveis, levar dano e reaparecer.
    ///
    /// A física roda em FixedUpdate; a leitura de entrada, as animações e os
    /// efeitos visuais rodam em Update.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movimento")]
        public float walkSpeed = 5.5f;
        public float runSpeed = 8.5f;
        public float groundAcceleration = 70f;
        public float groundDeceleration = 80f;
        public float airAcceleration = 45f;

        [Header("Pulo")]
        public float jumpVelocity = 15.5f;
        public float gravityScale = 3.6f;
        public float fallMultiplier = 1.7f;
        public float lowJumpMultiplier = 2.4f;
        public float maxFallSpeed = 18f;
        public float coyoteTime = 0.1f;
        public float jumpBufferTime = 0.12f;
        public float stompBounce = 13f;

        [Header("Escada")]
        public float climbSpeed = 4.5f;

        [Header("Dano")]
        public float invulnerableTime = 1.6f;
        public float hurtControlLock = 0.35f;
        public Vector2 knockback = new Vector2(6f, 10f);

        [Header("Referências")]
        public Transform visual;
        public SpriteRenderer spriteRenderer;
        public Animator animator;

        // Componentes
        Rigidbody2D _rb;
        BoxCollider2D _col;

        // Estado
        float _moveX;           // velocidade horizontal "própria" (sem o arrasto da plataforma)
        bool _grounded, _wasGrounded;
        float _coyote, _jumpBuffer;
        bool _jumping;
        bool _climbing;
        int _facing = 1;
        float _hurtTimer, _invulTimer;
        bool _frozen;
        float _stepTimer;
        Collider2D _groundCollider;
        MovingPlatform _groundPlatform;
        Collider2D _ignoredOneWay;
        float _ignoreOneWayTimer;
        float _airTime;

        // Entrada (lida em Update, consumida em FixedUpdate)
        float _inputX, _inputY;
        bool _runHeld, _jumpHeld;

        static readonly Collider2D[] _hits = new Collider2D[8];
        static readonly int HashSpeed = Animator.StringToHash("Speed");
        static readonly int HashGrounded = Animator.StringToHash("Grounded");
        static readonly int HashVelY = Animator.StringToHash("VelY");
        static readonly int HashClimbing = Animator.StringToHash("Climbing");
        static readonly int HashHurt = Animator.StringToHash("Hurt");
        static readonly int HashRunMul = Animator.StringToHash("RunSpeedMul");
        static readonly int HashClimbMul = Animator.StringToHash("ClimbSpeedMul");

        public bool IsInvulnerable => _invulTimer > 0f || _frozen;
        public bool IsFrozen => _frozen;
        public Vector2 Velocity => _rb.GetVelocity();
        public float FeetY => _col.bounds.min.y;
        public int Facing => _facing;

        void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _col = GetComponent<BoxCollider2D>();
            _rb.gravityScale = gravityScale;
            _rb.freezeRotation = true;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            if (visual == null) visual = transform.childCount > 0 ? transform.GetChild(0) : transform;
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        // ================================================================ Update
        void Update()
        {
            if (Time.timeScale <= 0f) return;

            if (!_frozen)
            {
                _inputX = GameInput.Horizontal;
                _inputY = GameInput.Vertical;
                _runHeld = GameInput.RunHeld;
                _jumpHeld = GameInput.JumpHeld;
                if (GameInput.JumpPressed) _jumpBuffer = jumpBufferTime;
            }
            else
            {
                _inputX = _inputY = 0f;
                _runHeld = _jumpHeld = false;
            }

            if (_hurtTimer > 0f) _hurtTimer -= Time.deltaTime;
            if (_invulTimer > 0f) _invulTimer -= Time.deltaTime;
            if (_jumpBuffer > 0f) _jumpBuffer -= Time.deltaTime;

            UpdateVisuals();
        }

        // ================================================================ Física
        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (_frozen)
            {
                _rb.SetVelocity(Vector2.zero);
                return;
            }

            CheckGround();
            UpdateOneWayIgnore(dt);

            if (_climbing)
            {
                ClimbStep();
                return;
            }

            TryStartClimb();
            if (_climbing)
            {
                ClimbStep();
                return;
            }

            Vector2 v = _rb.GetVelocity();
            Vector2 carry = _groundPlatform != null ? _groundPlatform.Velocity : Vector2.zero;

            // ---- horizontal
            bool locked = _hurtTimer > 0f;
            float target = locked ? _moveX : _inputX * (_runHeld ? runSpeed : walkSpeed);
            float accel = _grounded
                ? (Mathf.Abs(target) > 0.01f ? groundAcceleration : groundDeceleration)
                : airAcceleration;
            if (!locked) _moveX = Mathf.MoveTowards(_moveX, target, accel * dt);
            if (Mathf.Abs(_inputX) > 0.01f && !locked) _facing = _inputX > 0 ? 1 : -1;

            // parede: zera a velocidade própria para não "grudar"
            if (Mathf.Abs(_moveX) > 0.01f)
            {
                var b = _col.bounds;
                Vector2 probe = new Vector2(b.center.x + Mathf.Sign(_moveX) * (b.extents.x + 0.04f), b.center.y + 0.05f);
                if (PhysicsCompat.SolidInBox(probe, new Vector2(0.04f, b.size.y * 0.7f), _col))
                    _moveX = 0f;
            }

            v.x = _moveX + carry.x;

            // ---- pulo
            if (_jumpBuffer > 0f)
            {
                if (_grounded && _inputY < -0.5f && IsOneWay(_groundCollider))
                {
                    DropThrough(_groundCollider);
                    _jumpBuffer = 0f;
                }
                else if (_coyote > 0f)
                {
                    Jump(ref v, Mathf.Max(0f, carry.y));
                }
            }

            // ---- gravidade variável
            if (_grounded && !_jumping)
            {
                // acompanha plataformas que descem
                if (_groundPlatform != null) v.y = carry.y;
                _rb.gravityScale = gravityScale;
            }
            else if (v.y < 0f)
                _rb.gravityScale = gravityScale * fallMultiplier;
            else if (v.y > 0f && !_jumpHeld)
                _rb.gravityScale = gravityScale * lowJumpMultiplier;
            else
                _rb.gravityScale = gravityScale;

            if (v.y < -maxFallSpeed) v.y = -maxFallSpeed;
            _rb.SetVelocity(v);

            // passos
            if (_grounded && Mathf.Abs(_moveX) > 1f)
            {
                _stepTimer -= dt * (Mathf.Abs(_moveX) / walkSpeed);
                if (_stepTimer <= 0f)
                {
                    _stepTimer = 0.26f;
                    AudioManager.Instance.PlaySfx("step", 0.35f, 0.15f);
                }
            }
        }

        void Jump(ref Vector2 v, float extraUp)
        {
            v.y = jumpVelocity + extraUp;
            _jumping = true;
            _grounded = false;
            _coyote = 0f;
            _jumpBuffer = 0f;
            _groundPlatform = null;
            AudioManager.Instance.PlaySfx("jump", 0.7f);
            Squash(new Vector3(0.75f, 1.3f, 1f));
            PixelBurst.Spawn(new Vector2(transform.position.x, FeetY + 0.05f), new Color(0.85f, 0.85f, 0.9f), 5, 2.2f, 0.25f, upward: false);
        }

        /// <summary>Pulo automático ao pisar em um inimigo.</summary>
        public void Bounce()
        {
            var v = _rb.GetVelocity();
            v.y = _jumpHeld ? stompBounce * 1.2f : stompBounce;
            _rb.SetVelocity(v);
            _jumping = true;
            _grounded = false;
            _climbing = false;
            _rb.gravityScale = gravityScale;
            Squash(new Vector3(0.8f, 1.25f, 1f));
        }

        void CheckGround()
        {
            _wasGrounded = _grounded;
            var b = _col.bounds;
            var center = new Vector2(b.center.x, b.min.y - 0.04f);
            var size = new Vector2(b.size.x * 0.92f, 0.08f);
            var filter = new ContactFilter2D();
            filter.useTriggers = false;
            int n = Physics2D.OverlapBox(center, size, 0f, filter, _hits);

            Collider2D found = null;
            for (int i = 0; i < n; i++)
            {
                var h = _hits[i];
                if (h == null || h == _col || h.isTrigger) continue;
                if (h == _ignoredOneWay) continue;
                if (h.GetComponentInParent<PlayerController>() != null) continue;
                found = h;
                if (h.GetComponentInParent<MovingPlatform>() != null) break;
            }

            float vy = _rb.GetVelocity().y;
            var platform = found != null ? found.GetComponentInParent<MovingPlatform>() : null;
            float relVy = vy - (platform != null ? platform.Velocity.y : 0f);
            _grounded = found != null && relVy <= 0.05f;

            // em plataformas one-way, só conta como chão se os pés estão acima da superfície
            if (_grounded && IsOneWay(found))
            {
                float top = found.bounds.max.y;
                if (b.min.y < top - 0.2f) _grounded = false;
            }

            _groundCollider = _grounded ? found : null;
            _groundPlatform = _grounded ? platform : null;

            if (_grounded)
            {
                _coyote = coyoteTime;
                if (!_wasGrounded && _airTime > 0.15f) Land();
                _jumping = false;
                _airTime = 0f;
            }
            else
            {
                _coyote -= Time.fixedDeltaTime;
                _airTime += Time.fixedDeltaTime;
            }
        }

        void Land()
        {
            AudioManager.Instance.PlaySfx("land", 0.6f);
            Squash(new Vector3(1.3f, 0.75f, 1f));
            PixelBurst.Spawn(new Vector2(transform.position.x, FeetY + 0.05f), new Color(0.85f, 0.85f, 0.9f), 6, 2.5f, 0.3f, upward: false);
        }

        static bool IsOneWay(Collider2D c)
        {
            if (c == null) return false;
            return c.usedByEffector && c.GetComponent<PlatformEffector2D>() != null;
        }

        void SetIgnoredOneWay(Collider2D c)
        {
            if (_ignoredOneWay != null && _ignoredOneWay != c)
                Physics2D.IgnoreCollision(_col, _ignoredOneWay, false);
            _ignoredOneWay = c;
            if (c != null) Physics2D.IgnoreCollision(_col, c, true);
        }

        void DropThrough(Collider2D c)
        {
            SetIgnoredOneWay(c);
            _ignoreOneWayTimer = 0.35f;
            _grounded = false;
            _coyote = 0f;
        }

        void UpdateOneWayIgnore(float dt)
        {
            if (_ignoredOneWay == null || _climbing) return;
            _ignoreOneWayTimer -= dt;
            if (_ignoreOneWayTimer <= 0f)
            {
                Physics2D.IgnoreCollision(_col, _ignoredOneWay, false);
                _ignoredOneWay = null;
            }
        }

        // ================================================================ Escada
        Tilemap Ladders => LevelManager.Instance != null ? LevelManager.Instance.ladderTilemap : null;

        bool LadderAt(Vector2 worldPos)
        {
            var map = Ladders;
            if (map == null) return false;
            return map.HasTile(map.WorldToCell(worldPos));
        }

        bool OnLadder()
        {
            var b = _col.bounds;
            return LadderAt(b.center) || LadderAt(new Vector2(b.center.x, b.min.y + 0.1f));
        }

        void TryStartClimb()
        {
            if (_hurtTimer > 0f || Ladders == null) return;
            var b = _col.bounds;
            bool up = _inputY > 0.5f;
            bool down = _inputY < -0.5f;
            if (up && OnLadder())
                StartClimb();
            else if (down && (LadderAt(new Vector2(b.center.x, b.min.y - 0.15f)) || (!_grounded && OnLadder())))
                StartClimb();
        }

        void StartClimb()
        {
            _climbing = true;
            _jumping = false;
            _moveX = 0f;
            _rb.gravityScale = 0f;
            _rb.SetVelocity(Vector2.zero);
            // atravessa a tampa da escada / plataformas one-way enquanto escala
            var oneWay = LevelManager.Instance != null ? LevelManager.Instance.oneWayCollider : null;
            if (oneWay != null) SetIgnoredOneWay(oneWay);
            // centraliza na coluna da escada
            var map = Ladders;
            var b = _col.bounds;
            var cell = map.WorldToCell(new Vector2(b.center.x, b.min.y - 0.15f));
            if (!map.HasTile(cell)) cell = map.WorldToCell(b.center);
            if (!map.HasTile(cell)) cell = map.WorldToCell(new Vector2(b.center.x, b.min.y + 0.1f));
            float cx = map.GetCellCenterWorld(cell).x;
            _rb.position = new Vector2(cx, _rb.position.y);
        }

        void StopClimb()
        {
            _climbing = false;
            _rb.gravityScale = gravityScale;
            if (_ignoredOneWay != null)
            {
                // reativa a colisão em seguida (se já estiver acima da plataforma, ela sustenta o jogador)
                _ignoreOneWayTimer = 0.12f;
            }
        }

        void ClimbStep()
        {
            var b = _col.bounds;
            // Pulo a partir da escada
            if (_jumpBuffer > 0f)
            {
                StopClimb();
                var v = new Vector2(_inputX * walkSpeed, 0f);
                _moveX = v.x;
                Jump(ref v, 0f);
                v.y = jumpVelocity * 0.85f;
                _rb.SetVelocity(v);
                _coyote = 0f;
                return;
            }

            // Saída lateral
            if (Mathf.Abs(_inputX) > 0.5f && Mathf.Abs(_inputY) < 0.3f)
            {
                StopClimb();
                _moveX = _inputX * walkSpeed * 0.6f;
                _facing = _inputX > 0 ? 1 : -1;
                return;
            }

            float vy = _inputY * climbSpeed;
            // chegou ao chão descendo
            if (vy < 0f && _grounded && _groundCollider != null && !IsOneWay(_groundCollider))
            {
                StopClimb();
                return;
            }
            // saiu da escada (topo ou base)
            bool centerOn = LadderAt(b.center);
            bool feetOn = LadderAt(new Vector2(b.center.x, b.min.y + 0.05f));
            if (!centerOn && !feetOn)
            {
                StopClimb();
                if (vy > 0f)
                {
                    // pequeno impulso para subir na borda
                    _rb.SetVelocity(new Vector2(0f, 4.5f));
                    _jumping = true;
                }
                return;
            }
            _rb.SetVelocity(new Vector2(0f, vy));
        }

        // ================================================================ Dano
        /// <summary>
        /// Recebe dano. respawn = true para quedas/lodo (volta ao checkpoint);
        /// false para inimigos/espinhos (empurrão + invencibilidade).
        /// </summary>
        public void TakeHit(Vector2 source, bool respawn)
        {
            if (_frozen) return;
            if (!respawn && _invulTimer > 0f) return;

            bool alive = GameManager.Instance.LoseLife();
            CameraFollow.Shake(0.25f, 0.25f);
            if (!alive)
            {
                AudioManager.Instance.PlaySfx("fall", 0.9f, 0f);
                StartCoroutine(DeathRoutine());
                return;
            }

            if (respawn)
            {
                AudioManager.Instance.PlaySfx("fall", 0.8f, 0f);
                StartCoroutine(RespawnRoutine());
            }
            else
            {
                AudioManager.Instance.PlaySfx("hurt", 0.9f);
                StopClimbIfNeeded();
                int dir = transform.position.x >= source.x ? 1 : -1;
                _moveX = dir * knockback.x;
                _rb.SetVelocity(new Vector2(_moveX, knockback.y));
                _hurtTimer = hurtControlLock;
                _invulTimer = invulnerableTime;
                _jumping = true;
                _grounded = false;
                PixelBurst.Spawn(_col.bounds.center, UIFactory.Red, 10, 4f, 0.4f);
            }
        }

        void StopClimbIfNeeded()
        {
            if (_climbing) StopClimb();
        }

        IEnumerator RespawnRoutine()
        {
            _frozen = true;
            StopClimbIfNeeded();
            _rb.SetVelocity(Vector2.zero);
            _rb.gravityScale = 0f;
            PixelBurst.Spawn(_col.bounds.center, UIFactory.Yellow, 14, 5f, 0.5f);
            spriteRenderer.enabled = false;
            yield return new WaitForSeconds(0.7f);
            ScreenFader.Instance.Flash(new Color(1f, 1f, 1f, 0.5f), 0.3f);
            Vector2 spawn = LevelManager.Instance != null ? LevelManager.Instance.RespawnPoint : (Vector2)transform.position;
            _rb.position = spawn;
            transform.position = spawn;
            _moveX = 0f;
            _rb.SetVelocity(Vector2.zero);
            _rb.gravityScale = gravityScale;
            CameraFollow.SnapToTarget();
            spriteRenderer.enabled = true;
            _frozen = false;
            _invulTimer = invulnerableTime;
            _hurtTimer = 0f;
        }

        IEnumerator DeathRoutine()
        {
            _frozen = true;
            StopClimbIfNeeded();
            _rb.SetVelocity(Vector2.zero);
            _rb.gravityScale = 0f;
            _hurtTimer = 10f;
            yield return new WaitForSeconds(0.6f);
            PixelBurst.Spawn(_col.bounds.center, UIFactory.Yellow, 20, 6f, 0.7f);
            spriteRenderer.enabled = false;
            yield return new WaitForSeconds(0.6f);
            if (LevelManager.Instance != null) LevelManager.Instance.GameOver();
        }

        /// <summary>Congela o jogador (fim da fase / vinhetas).</summary>
        public void Freeze(bool value)
        {
            _frozen = value;
            if (value)
            {
                _rb.SetVelocity(Vector2.zero);
                _rb.gravityScale = 0f;
            }
            else _rb.gravityScale = gravityScale;
        }

        // ================================================================ Visual
        Vector3 _squash = Vector3.one;

        void Squash(Vector3 s) => _squash = s;

        void UpdateVisuals()
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = _facing < 0;
                // pisca durante a invencibilidade
                if (_invulTimer > 0f && !_frozen)
                {
                    var c = spriteRenderer.color;
                    c.a = Mathf.Repeat(Time.time * 12f, 1f) > 0.5f ? 0.25f : 1f;
                    spriteRenderer.color = c;
                }
                else spriteRenderer.color = Color.white;
            }

            _squash = Vector3.Lerp(_squash, Vector3.one, Time.deltaTime * 14f);
            if (visual != null && visual != transform) visual.localScale = _squash;

            if (animator == null || animator.runtimeAnimatorController == null) return;
            var v = _rb.GetVelocity();
            animator.SetFloat(HashSpeed, Mathf.Abs(_moveX));
            animator.SetBool(HashGrounded, _grounded);
            animator.SetFloat(HashVelY, _grounded ? 0f : v.y);
            animator.SetBool(HashClimbing, _climbing);
            animator.SetBool(HashHurt, _hurtTimer > 0f);
            animator.SetFloat(HashRunMul, Mathf.Clamp(Mathf.Abs(_moveX) / walkSpeed, 0.6f, 1.7f));
            animator.SetFloat(HashClimbMul, _climbing && Mathf.Abs(v.y) > 0.1f ? 1f : 0f);
        }
    }
}
