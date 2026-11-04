using UnityEngine;

namespace Faisca
{
    /// <summary>
    /// Plataforma móvel (corpo cinemático) que vai e volta entre dois pontos
    /// com aceleração suave nas pontas. Expõe a velocidade para o jogador ser
    /// carregado por ela.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class MovingPlatform : MonoBehaviour
    {
        public Vector2 pointA;
        public Vector2 pointB;
        public float speed = 2.2f;
        public float waitAtEnds = 0.35f;

        Rigidbody2D _rb;
        float _t;
        int _dir = 1;
        float _wait;
        Vector2 _last;

        public Vector2 Velocity { get; private set; }

        void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Kinematic;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        void Start()
        {
            _rb.position = pointA;
            _last = pointA;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            float dist = Vector2.Distance(pointA, pointB);
            if (dist < 0.01f) return;

            if (_wait > 0f)
            {
                _wait -= dt;
            }
            else
            {
                _t += _dir * speed * dt / dist;
                if (_t >= 1f) { _t = 1f; _dir = -1; _wait = waitAtEnds; }
                if (_t <= 0f) { _t = 0f; _dir = 1; _wait = waitAtEnds; }
            }

            Vector2 p = Vector2.Lerp(pointA, pointB, Mathf.SmoothStep(0f, 1f, _t));
            Velocity = (p - _last) / dt;
            _last = p;
            _rb.MovePosition(p);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(pointA, pointB);
            Gizmos.DrawWireCube(pointA, new Vector3(3f, 0.5f));
            Gizmos.DrawWireCube(pointB, new Vector3(3f, 0.5f));
        }
    }
}
