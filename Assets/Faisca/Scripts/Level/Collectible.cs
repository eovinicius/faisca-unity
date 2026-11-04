using UnityEngine;

namespace Faisca
{
    /// <summary>Item coletável: Célula de Energia (pontos) ou Bateria de Vida (+1 vida).</summary>
    [RequireComponent(typeof(Collider2D))]
    public class Collectible : MonoBehaviour
    {
        public enum Kind { EnergyCell, ExtraLife }

        public Kind type = Kind.EnergyCell;
        public float bobAmplitude = 0.08f;
        public float bobSpeed = 3f;

        public Transform visual;
        Vector3 _origin;
        float _phase;
        bool _taken;

        void Start()
        {
            if (visual == null) visual = transform.childCount > 0 ? transform.GetChild(0) : null;
            _origin = visual != null ? visual.localPosition : Vector3.zero;
            _phase = transform.position.x * 0.7f;
            GetComponent<Collider2D>().isTrigger = true;
        }

        void Update()
        {
            if (visual != null)
                visual.localPosition = _origin + Vector3.up * Mathf.Sin(Time.time * bobSpeed + _phase) * bobAmplitude;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (_taken) return;
            var player = other.GetComponentInParent<PlayerController>();
            if (player == null || player.IsFrozen) return;
            _taken = true;

            if (type == Kind.EnergyCell)
            {
                AudioManager.Instance.PlaySfx("collect", 0.8f, 0.02f);
                PixelBurst.Spawn(transform.position, UIFactory.Cyan, 10, 4f, 0.45f);
                if (LevelManager.Instance != null) LevelManager.Instance.OnCellCollected();
                else GameManager.Instance.AddCell();
            }
            else
            {
                AudioManager.Instance.PlaySfx("extra_life", 0.9f, 0f);
                PixelBurst.Spawn(transform.position, UIFactory.Red, 16, 5f, 0.6f);
                GameManager.Instance.AddLife();
            }
            Destroy(gameObject);
        }
    }
}
