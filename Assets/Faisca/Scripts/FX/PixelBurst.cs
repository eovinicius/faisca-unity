using UnityEngine;

namespace Faisca
{
    /// <summary>
    /// Explosão de partículas em pixel art (feedback visual de coleta, pulo,
    /// dano, inimigo derrotado). Cada partícula é um quadradinho com velocidade,
    /// gravidade e fade. Usa um sprite de 2x2 px carregado de Resources.
    /// </summary>
    public class PixelBurst : MonoBehaviour
    {
        static Sprite _pixel;

        Vector2 _velocity;
        float _life, _maxLife, _gravity;
        SpriteRenderer _sr;
        Color _color;

        public static void Spawn(Vector2 position, Color color, int count, float speed, float life, bool upward = true, float gravity = 14f)
        {
            if (_pixel == null) _pixel = Resources.Load<Sprite>("UI/FX_pixel");
            if (_pixel == null) return;
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("px");
                go.transform.position = position + Random.insideUnitCircle * 0.1f;
                var p = go.AddComponent<PixelBurst>();
                p._sr = go.AddComponent<SpriteRenderer>();
                p._sr.sprite = _pixel;
                p._sr.sortingOrder = 30;
                var c = color;
                // pequenas variações de brilho
                float k = Random.Range(0.8f, 1.15f);
                c = new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), 1f);
                p._color = c;
                p._sr.color = c;
                float angle = upward ? Random.Range(20f, 160f) : (Random.value < 0.5f ? Random.Range(150f, 180f) : Random.Range(0f, 30f));
                if (count > 8 && upward) angle = Random.Range(0f, 360f);
                float sp = speed * Random.Range(0.5f, 1.1f);
                p._velocity = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * sp;
                p._maxLife = p._life = life * Random.Range(0.7f, 1.2f);
                p._gravity = gravity;
                float s = Random.value < 0.3f ? 1.5f : 1f;
                go.transform.localScale = new Vector3(s, s, 1f);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _velocity.y -= _gravity * dt;
            _velocity *= 1f - 2f * dt;
            transform.position += (Vector3)(_velocity * dt);
            _life -= dt;
            var c = _color;
            c.a = Mathf.Clamp01(_life / _maxLife * 1.5f);
            _sr.color = c;
            if (_life <= 0f) Destroy(gameObject);
        }
    }
}
