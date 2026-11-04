using UnityEngine;

namespace Faisca
{
    /// <summary>
    /// Câmera que segue o jogador com suavização, antecipação na direção do
    /// movimento, limites da fase e tremor de tela (screen shake).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public Vector2 offset = new Vector2(0f, 1.2f);
        public float smoothTime = 0.14f;
        public float lookAhead = 1.6f;
        public Rect bounds = new Rect(0, 0, 100, 20);

        static CameraFollow _instance;
        Camera _cam;
        Vector3 _velocity;
        float _look;
        float _shakeTime, _shakeMag;

        void Awake()
        {
            _instance = this;
            _cam = GetComponent<Camera>();
        }

        void Start()
        {
            if (target == null)
            {
                var p = FindPlayer();
                if (p != null) target = p.transform;
            }
            SnapToTarget();
        }

        static PlayerController FindPlayer()
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindFirstObjectByType<PlayerController>();
#else
            return Object.FindObjectOfType<PlayerController>();
#endif
        }

        public static void SnapToTarget()
        {
            if (_instance == null || _instance.target == null) return;
            var p = _instance.Desired(0f);
            _instance.transform.position = new Vector3(p.x, p.y, -10f);
            _instance._velocity = Vector3.zero;
        }

        public static void Shake(float duration, float magnitude)
        {
            if (_instance == null) return;
            _instance._shakeTime = Mathf.Max(_instance._shakeTime, duration);
            _instance._shakeMag = Mathf.Max(_instance._shakeMag, magnitude);
        }

        Vector2 Desired(float look)
        {
            Vector2 p = (Vector2)target.position + offset + new Vector2(look, 0f);
            float halfH = _cam.orthographicSize;
            float halfW = halfH * _cam.aspect;
            float minX = bounds.xMin + halfW, maxX = bounds.xMax - halfW;
            float minY = bounds.yMin + halfH, maxY = bounds.yMax - halfH;
            p.x = minX > maxX ? bounds.center.x : Mathf.Clamp(p.x, minX, maxX);
            p.y = minY > maxY ? minY : Mathf.Clamp(p.y, minY, maxY);
            return p;
        }

        void LateUpdate()
        {
            if (target == null) return;
            var pc = target.GetComponent<PlayerController>();
            float wanted = 0f;
            if (pc != null && Mathf.Abs(pc.Velocity.x) > 0.5f) wanted = pc.Facing * lookAhead;
            _look = Mathf.MoveTowards(_look, wanted, Time.deltaTime * 3f);

            Vector2 d = Desired(_look);
            Vector3 pos = Vector3.SmoothDamp(transform.position, new Vector3(d.x, d.y, -10f), ref _velocity, smoothTime);

            if (_shakeTime > 0f)
            {
                _shakeTime -= Time.unscaledDeltaTime;
                pos += (Vector3)(Random.insideUnitCircle * _shakeMag);
                if (_shakeTime <= 0f) _shakeMag = 0f;
            }
            transform.position = pos;
        }
    }
}
