using System.Collections;
using UnityEngine;

namespace Faisca
{
    /// <summary>
    /// Base dos inimigos. Trata o contato com o jogador: se ele cai por cima,
    /// o inimigo é derrotado (pisão) e o jogador quica; senão, o jogador leva dano.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public abstract class Enemy : MonoBehaviour
    {
        [Header("Visual")]
        public SpriteRenderer spriteRenderer;
        public Transform visual;

        [Tooltip("Altura (a partir do pivô) acima da qual os pés do jogador contam como pisão.")]
        public float stompHeight = 0.35f;
        public Color burstColor = new Color32(190, 104, 64, 255);
        public string defeatSfx = "stomp";

        protected Rigidbody2D rb;
        protected Collider2D col;
        protected bool dead;

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            col = GetComponent<Collider2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            col.isTrigger = true;
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (visual == null && spriteRenderer != null) visual = spriteRenderer.transform;
        }

        void OnTriggerEnter2D(Collider2D other) => Contact(other);
        void OnTriggerStay2D(Collider2D other) => Contact(other);

        void Contact(Collider2D other)
        {
            if (dead) return;
            var player = other.GetComponentInParent<PlayerController>();
            if (player == null || player.IsFrozen) return;

            bool fromAbove = player.Velocity.y <= 1f && player.FeetY >= transform.position.y + stompHeight;
            if (fromAbove)
            {
                player.Bounce();
                Defeat();
            }
            else if (!player.IsInvulnerable)
            {
                player.TakeHit(transform.position, false);
            }
        }

        public void Defeat()
        {
            if (dead) return;
            dead = true;
            col.enabled = false;
            AudioManager.Instance.PlaySfx(defeatSfx, 0.9f);
            PixelBurst.Spawn(col.bounds.center, burstColor, 14, 5f, 0.5f);
            CameraFollow.Shake(0.1f, 0.1f);
            if (LevelManager.Instance != null) LevelManager.Instance.OnEnemyDefeated();
            else GameManager.Instance.AddEnemyDefeated();
            StartCoroutine(DefeatRoutine());
        }

        IEnumerator DefeatRoutine()
        {
            var anim = GetComponentInChildren<Animator>();
            if (anim != null) anim.speed = 0f;
            float t = 0f;
            while (t < 0.35f)
            {
                t += Time.deltaTime;
                float k = t / 0.35f;
                if (visual != null) visual.localScale = new Vector3(1f + k * 0.5f, Mathf.Lerp(1f, 0.15f, k), 1f);
                if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 1f, 1f, 1f - k);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
