using UnityEngine;

namespace Faisca
{
    /// <summary>
    /// Robô Ferrugem: anda de um lado para o outro e vira ao encontrar parede,
    /// perigo ou a beira de uma plataforma (não cai dos buracos).
    /// </summary>
    public class PatrolEnemy : Enemy
    {
        public float speed = 1.6f;
        public int startDirection = -1;
        public float halfWidth = 0.42f;

        int _dir;
        float _turnCooldown;

        protected override void Awake()
        {
            base.Awake();
            _dir = startDirection >= 0 ? 1 : -1;
        }

        void FixedUpdate()
        {
            if (dead) return;
            float dt = Time.fixedDeltaTime;
            Vector2 pos = rb.position;
            if (_turnCooldown > 0f) _turnCooldown -= dt;

            float front = pos.x + _dir * (halfWidth + 0.06f);
            bool wall = PhysicsCompat.SolidInBox(new Vector2(front, pos.y + 0.35f), new Vector2(0.08f, 0.4f), col, true, true);
            bool ground = PhysicsCompat.SolidInBox(new Vector2(front, pos.y - 0.12f), new Vector2(0.08f, 0.16f), col, true, false, true);
            if ((wall || !ground) && _turnCooldown <= 0f)
            {
                _dir = -_dir;
                _turnCooldown = 0.15f;
            }
            else if (!wall && ground)
            {
                rb.MovePosition(pos + Vector2.right * _dir * speed * dt);
            }

            if (spriteRenderer != null) spriteRenderer.flipX = _dir < 0;
        }
    }
}
