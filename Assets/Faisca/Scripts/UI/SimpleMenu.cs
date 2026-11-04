using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Faisca
{
    /// <summary>
    /// Menu vertical navegável por teclado/controle (cima, baixo, confirmar) e mouse.
    /// Não depende de EventSystem, então funciona com qualquer backend de entrada.
    /// Usa tempo não-escalado: funciona com o jogo pausado.
    /// </summary>
    public class SimpleMenu : MonoBehaviour
    {
        class Item
        {
            public string label;
            public Action action;
            public Text text;
        }

        readonly List<Item> _items = new List<Item>();
        int _index;
        float _pulse;
        public int fontSize = 40;
        public float spacing = 70f;
        public Action onBack;
        public bool Interactable = true;

        public static SimpleMenu Create(Transform parent, Vector2 anchoredPos, int fontSize = 40, float spacing = 70f)
        {
            var rt = UIFactory.CreateRect("Menu", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), anchoredPos, new Vector2(900, 400));
            var m = rt.gameObject.AddComponent<SimpleMenu>();
            m.fontSize = fontSize;
            m.spacing = spacing;
            return m;
        }

        public SimpleMenu Add(string label, Action action)
        {
            var t = UIFactory.CreateText(transform, label, fontSize, UIFactory.Dim, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -_items.Count * spacing), TextAnchor.MiddleCenter, 900f);
            _items.Add(new Item { label = label, action = action, text = t });
            Refresh();
            return this;
        }

        public void SetIndex(int i)
        {
            _index = Mathf.Clamp(i, 0, _items.Count - 1);
            Refresh();
        }

        void Refresh()
        {
            for (int i = 0; i < _items.Count; i++)
            {
                bool sel = i == _index;
                _items[i].text.text = sel ? $"> {_items[i].label} <" : _items[i].label;
                _items[i].text.color = sel ? UIFactory.Yellow : UIFactory.Dim;
                _items[i].text.rectTransform.localScale = Vector3.one;
            }
        }

        float _enabledAt;

        void OnEnable() => _enabledAt = Time.unscaledTime;

        void Update()
        {
            if (!Interactable || _items.Count == 0) return;
            if (Time.unscaledTime - _enabledAt < 0.25f) return;
            if (ScreenFader.Instance.Busy) return;

            if (GameInput.MenuDownPressed) Move(1);
            else if (GameInput.MenuUpPressed) Move(-1);

            // mouse: passar por cima seleciona, clicar confirma
            Vector2 mouse = GameInput.MousePosition;
            bool moved = GameInput.MouseMoved;
            for (int i = 0; i < _items.Count; i++)
            {
                var rt = _items[i].text.rectTransform;
                if (RectTransformUtility.RectangleContainsScreenPoint(rt, mouse, null))
                {
                    if (moved && i != _index)
                    {
                        _index = i;
                        Refresh();
                        AudioManager.Instance.PlaySfx("menu_move", 0.6f, 0f);
                    }
                    if (GameInput.MouseClicked)
                    {
                        _index = i;
                        Confirm();
                        return;
                    }
                }
            }

            if (GameInput.ConfirmPressed)
            {
                Confirm();
                return;
            }
            if (onBack != null && GameInput.BackPressed)
            {
                AudioManager.Instance.PlaySfx("menu_move", 0.6f, 0f);
                onBack();
                return;
            }

            _pulse += Time.unscaledDeltaTime * 6f;
            float s = 1f + Mathf.Sin(_pulse) * 0.04f;
            _items[_index].text.rectTransform.localScale = new Vector3(s, s, 1f);
        }

        void Move(int dir)
        {
            _index = (_index + dir + _items.Count) % _items.Count;
            Refresh();
            AudioManager.Instance.PlaySfx("menu_move", 0.6f, 0f);
        }

        void Confirm()
        {
            AudioManager.Instance.PlaySfx("menu_select", 0.8f, 0f);
            _items[_index].action?.Invoke();
        }
    }
}
