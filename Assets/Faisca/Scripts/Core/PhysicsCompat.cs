using UnityEngine;

namespace Faisca
{
    /// <summary>
    /// Pequenas extensões que escondem diferenças de API entre Unity 2022 LTS e Unity 6
    /// (ex.: Rigidbody2D.velocity foi renomeado para linearVelocity).
    /// </summary>
    public static class PhysicsCompat
    {
        public static Vector2 GetVelocity(this Rigidbody2D rb)
        {
#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity;
#else
            return rb.velocity;
#endif
        }

        public static void SetVelocity(this Rigidbody2D rb, Vector2 v)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = v;
#else
            rb.velocity = v;
#endif
        }

        static readonly Collider2D[] _buffer = new Collider2D[16];

        /// <summary>
        /// Verifica se existe colisor sólido na caixa, ignorando o próprio objeto e (opcionalmente) o jogador.
        /// Perigos (triggers com Hazard) e plataformas one-way podem ou não contar como sólidos.
        /// </summary>
        public static bool SolidInBox(Vector2 center, Vector2 size, Collider2D ignore = null, bool ignorePlayer = true,
            bool hazardsCountAsSolid = false, bool oneWayCountsAsSolid = false)
        {
            var filter = new ContactFilter2D();
            filter.useTriggers = true;
            filter.useLayerMask = false;
            int n = Physics2D.OverlapBox(center, size, 0f, filter, _buffer);
            for (int i = 0; i < n; i++)
            {
                var c = _buffer[i];
                if (c == null || c == ignore) continue;
                if (ignorePlayer && c.GetComponentInParent<PlayerController>() != null) continue;
                if (c.isTrigger)
                {
                    if (hazardsCountAsSolid && c.GetComponent<Hazard>() != null) return true;
                    continue;
                }
                // plataformas one-way (com PlatformEffector2D) não são paredes
                if (!oneWayCountsAsSolid && c.usedByEffector) continue;
                return true;
            }
            return false;
        }
    }
}
