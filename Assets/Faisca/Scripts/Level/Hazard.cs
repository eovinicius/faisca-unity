using UnityEngine;

namespace Faisca
{
    /// <summary>
    /// Perigo do cenário (colisor trigger). Espinhos causam dano com empurrão;
    /// lodo tóxico faz o jogador reaparecer no último checkpoint.
    /// </summary>
    public class Hazard : MonoBehaviour
    {
        public bool respawnPlayer;

        void OnTriggerEnter2D(Collider2D other) => Hit(other);
        void OnTriggerStay2D(Collider2D other) => Hit(other);

        void Hit(Collider2D other)
        {
            var player = other.GetComponentInParent<PlayerController>();
            if (player == null) return;
            if (!respawnPlayer && player.IsInvulnerable) return;
            Vector2 source = other.bounds.center;
            source.x += player.Facing * 0.5f; // empurra para trás
            player.TakeHit(source, respawnPlayer);
        }
    }
}
