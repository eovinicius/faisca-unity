using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Faisca
{
    /// <summary>Transição em fade preto entre cenas (persistente).</summary>
    public class ScreenFader : MonoBehaviour
    {
        static ScreenFader _instance;
        static bool _quitting;

        public static ScreenFader Instance
        {
            get
            {
                if (_instance == null && !_quitting)
                {
                    var go = new GameObject("[ScreenFader]");
                    _instance = go.AddComponent<ScreenFader>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        Image _image;
        bool _busy;

        public bool Busy => _busy;

        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            var canvas = UIFactory.CreateCanvas("FaderCanvas", 1000, transform);
            _image = UIFactory.CreateFullscreen(canvas.transform, new Color(0.04f, 0.04f, 0.08f, 0f));
            _image.raycastTarget = false;
        }

        void OnApplicationQuit() => _quitting = true;

        public void FadeToScene(string scene, float duration = 0.45f)
        {
            if (_busy) return;
            StartCoroutine(FadeRoutine(scene, duration));
        }

        IEnumerator FadeRoutine(string scene, float duration)
        {
            _busy = true;
            yield return Fade(0f, 1f, duration);
            Time.timeScale = 1f;
            var op = SceneManager.LoadSceneAsync(scene);
            while (!op.isDone) yield return null;
            yield return null;
            yield return Fade(1f, 0f, duration);
            _busy = false;
        }

        IEnumerator Fade(float from, float to, float duration)
        {
            float t = 0f;
            var c = _image.color;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                c.a = Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, t / duration));
                _image.color = c;
                yield return null;
            }
            c.a = to;
            _image.color = c;
        }

        /// <summary>Flash rápido (ex.: ao perder uma vida).</summary>
        public void Flash(Color color, float duration = 0.25f)
        {
            if (_busy) return;
            StartCoroutine(FlashRoutine(color, duration));
        }

        IEnumerator FlashRoutine(Color color, float duration)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                var c = color;
                c.a = color.a * (1f - t / duration);
                _image.color = c;
                yield return null;
            }
            _image.color = new Color(0, 0, 0, 0);
        }
    }
}
