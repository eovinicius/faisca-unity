using UnityEngine;

namespace Faisca
{
    /// <summary>Poste de checkpoint: ao ser tocado, acende e vira o ponto de reaparecimento.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class Checkpoint : MonoBehaviour
    {
        public Animator animator;
        bool _active;
        static readonly int HashActive = Animator.StringToHash("Active");

        void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            GetComponent<Collider2D>().isTrigger = true;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (_active) return;
            var player = other.GetComponentInParent<PlayerController>();
            if (player == null || player.IsFrozen) return;
            _active = true;
            if (animator != null) animator.SetBool(HashActive, true);
            AudioManager.Instance.PlaySfx("checkpoint", 0.8f, 0f);
            PixelBurst.Spawn((Vector2)transform.position + Vector2.up * 1.6f, UIFactory.Green, 14, 4.5f, 0.6f);
            if (LevelManager.Instance != null)
                LevelManager.Instance.SetCheckpoint((Vector2)transform.position + Vector2.up * 0.05f);
        }
    }
}
