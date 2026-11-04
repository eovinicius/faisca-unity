using UnityEngine;

namespace Faisca
{
    /// <summary>Portal de saída: encerra a fase quando o jogador entra.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class ExitDoor : MonoBehaviour
    {
        bool _used;

        void Awake() => GetComponent<Collider2D>().isTrigger = true;

        void OnTriggerEnter2D(Collider2D other)
        {
            if (_used) return;
            var player = other.GetComponentInParent<PlayerController>();
            if (player == null || player.IsFrozen) return;
            _used = true;
            PixelBurst.Spawn((Vector2)transform.position + Vector2.up, UIFactory.Cyan, 24, 6f, 0.8f);
            if (LevelManager.Instance != null) LevelManager.Instance.CompleteLevel();
        }
    }
}
