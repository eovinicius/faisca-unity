using UnityEngine;
using UnityEngine.UI;

namespace Faisca
{
    /// <summary>Menu principal: novo jogo, continuar, seleção de setor, controles, créditos e sair.</summary>
    public class MainMenu : MonoBehaviour
    {
        GameObject _main, _controls, _credits, _select;
        Image _hero;
        Sprite[] _heroFrames;
        RectTransform _logo;

        void Start()
        {
            Time.timeScale = 1f;
            AudioManager.Instance.PlayMusic("music_menu");
            var canvas = UIFactory.CreateCanvas("MenuCanvas", 10);
            Build(canvas.transform);
        }

        void Build(Transform root)
        {
            var gm = GameManager.Instance;

            // ---- tela principal
            _main = UIFactory.CreateRect("Main", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920, 1080)).gameObject;
            var logoSprite = UIFactory.LoadSprite("Logo");
            var logo = UIFactory.CreateImage(_main.transform, logoSprite, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -70), new Vector2(860, 298));
            _logo = logo.rectTransform;
            UIFactory.CreateText(_main.transform, "REACENDER A CIDADE DE VOLT", 34, UIFactory.Cyan, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -395));

            _heroFrames = new Sprite[4];
            for (int i = 0; i < 4; i++) _heroFrames[i] = UIFactory.LoadSprite("Player_idle_" + i);
            _hero = UIFactory.CreateImage(_main.transform, _heroFrames[0], new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-560, 180), new Vector2(192, 192));

            var menu = SimpleMenu.Create(_main.transform, new Vector2(0, 50), 44, 74);
            menu.Add("Novo jogo", () => gm.NewGame());
            if (gm.UnlockedLevel > 0)
            {
                menu.Add($"Continuar (Setor {gm.UnlockedLevel + 1})", () => gm.StartFromLevel(gm.UnlockedLevel));
                menu.Add("Selecionar setor", () => Show(_select));
            }
            menu.Add("Controles", () => Show(_controls))
                .Add("Créditos", () => Show(_credits))
                .Add("Sair", Quit);
            if (gm.UnlockedLevel > 0) menu.SetIndex(1);

            string hs = gm.HighScore > 0 ? $"RECORDE: {gm.HighScore:000000}" : "";
            UIFactory.CreateText(_main.transform, hs, 28, UIFactory.Yellow, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 90));
            UIFactory.CreateText(_main.transform, "SETAS/WASD: MOVER   ESPAÇO: PULAR   SHIFT: CORRER   ENTER: CONFIRMAR", 22,
                new Color(1, 1, 1, 0.45f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 36), TextAnchor.MiddleCenter, 1800, false);

            // ---- controles
            _controls = BuildSubPage(root, "CONTROLES",
                "MOVER .............. SETAS ou A / D\n" +
                "CORRER ............. SHIFT (segurar) ou X\n" +
                "PULAR .............. ESPAÇO ou Z\n" +
                "PULO MAIS ALTO ..... segure o botão de pulo\n" +
                "ESCALAR ............ CIMA / BAIXO na escada\n" +
                "DESCER PLATAFORMA .. BAIXO + PULAR\n" +
                "DERROTAR ROBÔS ..... pule em cima deles\n" +
                "PAUSA .............. ESC\n" +
                "MÚSICA ............. M     TELA CHEIA ..... F11\n" +
                "CAPTURA DE TELA .... F12\n\n" +
                "Controle (gamepad) também é suportado.");

            // ---- créditos
            _credits = BuildSubPage(root, "CRÉDITOS",
                "FAÍSCA - Reacender a Cidade\n\n" +
                "Design, programação, pixel art e áudio:\n" +
                "Vinicius\n\n" +
                "Trabalho da disciplina de Game Development\n" +
                "Desenvolvido na Unity com C#\n\n" +
                "Sprites, fonte pixelada, efeitos sonoros e trilhas\n" +
                "são originais, gerados proceduralmente para o projeto.");

            // ---- seleção de setor
            _select = UIFactory.CreateRect("Select", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920, 1080)).gameObject;
            var panel = UIFactory.CreatePanel(_select.transform, new Vector2(1100, 760));
            UIFactory.CreateText(panel.transform, "SELECIONAR SETOR", 60, UIFactory.Yellow, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -40));
            var sm = SimpleMenu.Create(panel.transform, new Vector2(0, 230), 40, 80);
            for (int i = 0; i <= gm.UnlockedLevel && i < GameManager.LevelScenes.Length; i++)
            {
                int idx = i;
                sm.Add($"Setor {i + 1} - {GameManager.LevelTitles[i]}", () => gm.StartFromLevel(idx));
            }
            sm.Add("Voltar", () => Show(_main));
            sm.onBack = () => Show(_main);

            Show(_main);
        }

        GameObject BuildSubPage(Transform root, string title, string body)
        {
            var page = UIFactory.CreateRect(title, root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920, 1080)).gameObject;
            var panel = UIFactory.CreatePanel(page.transform, new Vector2(1300, 860));
            UIFactory.CreateText(panel.transform, title, 64, UIFactory.Yellow, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -40));
            UIFactory.CreateParagraph(panel.transform, body, 32, UIFactory.White, new Vector2(0.5f, 1f), new Vector2(0, -150), new Vector2(1160, 560),
                TextAnchor.UpperCenter);
            var back = SimpleMenu.Create(panel.transform, new Vector2(0, -330), 40, 70);
            back.Add("Voltar", () => Show(_main));
            back.onBack = () => Show(_main);
            return page;
        }

        void Show(GameObject page)
        {
            _main.SetActive(page == _main);
            _controls.SetActive(page == _controls);
            _credits.SetActive(page == _credits);
            _select.SetActive(page == _select);
        }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Update()
        {
            if (_hero != null && _heroFrames[0] != null)
            {
                int f = Mathf.FloorToInt(Time.unscaledTime * 5f) % _heroFrames.Length;
                _hero.sprite = _heroFrames[f];
            }
            if (_logo != null)
                _logo.anchoredPosition = new Vector2(0, -70 + Mathf.Sin(Time.unscaledTime * 1.6f) * 8f);
        }
    }
}
