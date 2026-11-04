using UnityEngine;

namespace Faisca
{
    /// <summary>
    /// Drone de vigilância: voa em um eixo (horizontal ou vertical) com
    /// movimento senoidal e uma leve oscilação no outro eixo.
    /// </summary>
    public class FlyingEnemy : Enemy
    {
        public bool vertical;
        public float amplitude = 2.5f;
        public float period = 3.2f;
        public float wobble = 0.15f;

        Vector2 _origin;
        float _phase;

        protected override void Awake()
        {
            base.Awake();
            stompHeight = 0.45f;
            burstColor = new Color32(65, 166, 246, 255);
            defeatSfx = "drone_hit";
        }

        void Start()
        {
            _origin = rb.position;
            _phase = Random.Range(0f, Mathf.PI * 2f);
        }

        void FixedUpdate()
        {
            if (dead) return;
            float t = Time.time * Mathf.PI * 2f / period + _phase;
            float main = Mathf.Sin(t) * amplitude;
            float wob = Mathf.Sin(t * 2.3f) * wobble;
            Vector2 p = vertical ? _origin + new Vector2(wob, main) : _origin + new Vector2(main, wob);
            if (spriteRenderer != null && !vertical) spriteRenderer.flipX = Mathf.Cos(t) < 0f;
            rb.MovePosition(p);
        }
    }
}
