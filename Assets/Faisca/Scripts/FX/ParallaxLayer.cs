using UnityEngine;

namespace Faisca
{
    /// <summary>
    /// Camada de fundo com efeito parallax infinito na horizontal.
    /// follow = 1 acompanha a câmera totalmente (parece infinitamente distante);
    /// follow = 0 fica parada no mundo. Três cópias do sprite se revezam.
    /// </summary>
    public class ParallaxLayer : MonoBehaviour
    {
        [Range(0f, 1f)] public float follow = 0.8f;
        public float width = 30f;          // largura do sprite em unidades
        public float autoScroll = 0f;      // rolagem automática (menu)
        public float verticalOffset = 0f;  // deslocamento a partir da base da tela

        Camera _cam;
        float _scroll;

        void Start() => _cam = Camera.main;

        void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            _scroll += autoScroll * Time.unscaledDeltaTime;
            Vector3 c = _cam.transform.position;
            float baseX = c.x * follow - _scroll;
            float k = Mathf.Round((c.x - baseX) / width);
            float x = baseX + k * width;
            float y = c.y - _cam.orthographicSize + verticalOffset;
            transform.position = new Vector3(x, y, 0f);
        }
    }
}
