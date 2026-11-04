using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Faisca
{
    /// <summary>
    /// HUD da fase (vidas, células, pontuação, tempo) e painéis de pausa,
    /// fim de jogo e fase concluída. Construído por código ao iniciar a fase.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        LevelManager _level;
        Text _lives, _cells, _score, _time, _levelName;
        Image _cellIcon, _lifeIcon;
        RectTransform _cellGroup;
        GameObject _pausePanel, _gameOverPanel, _completePanel, _banner;
        Text _bannerTitle, _bannerSub;
        Sprite[] _lifeFrames, _cellFrames;
        int _lastLives = -1;
        float _cellPulse, _lifePulse;

        public static HUD Create(LevelManager level)
        {
            var canvas = UIFactory.CreateCanvas("HUD", 10);
            var hud = canvas.gameObject.AddComponent<HUD>();
            hud._level = level;
            hud.Build(canvas.transform);
            return hud;
        }

        void Build(Transform root)
        {
            _lifeFrames = new[] { UIFactory.LoadSprite("Life_pulse_0"), UIFactory.LoadSprite("Life_pulse_1") };
            _cellFrames = new Sprite[6];
            for (int i = 0; i < 6; i++) _cellFrames[i] = UIFactory.LoadSprite("Cell_spin_" + i);

            // barra superior translúcida
            var bar = UIFactory.CreateImage(root, null, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1920, 110), new Color(0.06f, 0.06f, 0.12f, 0.55f));
            bar.rectTransform.anchorMin = new Vector2(0f, 1f);
            bar.rectTransform.anchorMax = new Vector2(1f, 1f);
            bar.rectTransform.sizeDelta = new Vector2(0f, 110f);

            // vidas
            _lifeIcon = UIFactory.CreateImage(root, _lifeFrames[0], new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(40, -55), new Vector2(64, 64));
            _lives = UIFactory.CreateText(root, "x5", 40, UIFactory.White, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(116, -55), TextAnchor.MiddleLeft, 200);

            // células
            _cellGroup = UIFactory.CreateRect("Cells", root, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(300, -55), new Vector2(320, 70));
            _cellIcon = UIFactory.CreateImage(_cellGroup, _cellFrames[0], new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(64, 64));
            _cells = UIFactory.CreateText(_cellGroup, "0/0", 40, UIFactory.Cyan, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(76, 0), TextAnchor.MiddleLeft, 260);

            // nome da fase + tempo
            _levelName = UIFactory.CreateText(root, "", 26, UIFactory.Dim, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, -36), TextAnchor.MiddleCenter, 900);
            _time = UIFactory.CreateText(root, "00:00", 34, UIFactory.White, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, -78), TextAnchor.MiddleCenter, 400);

            // pontuação
            UIFactory.CreateText(root, "PONTOS", 24, UIFactory.Dim, new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-40, -32), TextAnchor.MiddleRight, 400);
            _score = UIFactory.CreateText(root, "000000", 44, UIFactory.Yellow, new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-40, -74), TextAnchor.MiddleRight, 400);

            // dica de controles (rodapé)
            UIFactory.CreateText(root, "ESC: PAUSA   M: MÚSICA   F12: CAPTURA", 20, new Color(1, 1, 1, 0.35f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-30, 20), TextAnchor.LowerRight, 900, false);

            BuildBanner(root);
            BuildPause(root);
            BuildGameOver(root);
            _levelName.text = $"SETOR {_level.levelIndex + 1} - {_level.levelTitle.ToUpper()}";
            Refresh();
            GameManager.Instance.OnStatsChanged += Refresh;
        }

        void OnDestroy()
        {
            if (GameManager.Instance != null) GameManager.Instance.OnStatsChanged -= Refresh;
        }

        void BuildBanner(Transform root)
        {
            var rt = UIFactory.CreateRect("Banner", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 160), new Vector2(1920, 220));
            _banner = rt.gameObject;
            var bg = UIFactory.CreateImage(rt, null, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2200, 200), new Color(0.06f, 0.06f, 0.12f, 0.75f));
            bg.gameObject.name = "BannerBG";
            _bannerTitle = UIFactory.CreateText(rt, "", 80, UIFactory.Yellow, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 30));
            _bannerSub = UIFactory.CreateText(rt, "", 40, UIFactory.White, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -50));
            _banner.SetActive(false);
        }

        public void ShowBanner(string title, string subtitle)
        {
            _bannerTitle.text = title;
            _bannerSub.text = subtitle.ToUpper();
            StartCoroutine(BannerRoutine());
        }

        IEnumerator BannerRoutine()
        {
            _banner.SetActive(true);
            var groups = _banner.GetComponentsInChildren<Graphic>();
            float t = 0f;
            const float dur = 2.8f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float a = t < 0.3f ? t / 0.3f : (t > dur - 0.6f ? (dur - t) / 0.6f : 1f);
                foreach (var g in groups)
                {
                    var c = g.color;
                    c.a = g.gameObject.name == "BannerBG" ? 0.75f * a : a;
                    g.color = c;
                }
                yield return null;
            }
            _banner.SetActive(false);
        }

        void BuildPause(Transform root)
        {
            var dim = UIFactory.CreateFullscreen(root, new Color(0, 0, 0, 0.6f));
            _pausePanel = dim.gameObject;
            var panel = UIFactory.CreatePanel(dim.transform, new Vector2(760, 520));
            UIFactory.CreateText(panel.transform, "PAUSA", 72, UIFactory.Yellow, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -40));
            var menu = SimpleMenu.Create(panel.transform, new Vector2(0, 60), 40, 72);
            menu.Add("Continuar", () => _level.SetPaused(false))
                .Add("Reiniciar setor", () => { Time.timeScale = 1f; GameManager.Instance.RestartLevelFromPause(); })
                .Add("Menu principal", () => { Time.timeScale = 1f; GameManager.Instance.GoToMenu(); });
            _pausePanel.SetActive(false);
        }

        public void ShowPause(bool show) => _pausePanel.SetActive(show);

        void BuildGameOver(Transform root)
        {
            var dim = UIFactory.CreateFullscreen(root, new Color(0.1f, 0f, 0.05f, 0.75f));
            _gameOverPanel = dim.gameObject;
            UIFactory.CreateText(dim.transform, "FIM DE JOGO", 110, UIFactory.Red, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 230));
            UIFactory.CreateText(dim.transform, "As baterias do Faísca acabaram...", 36, UIFactory.White, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 120));
            var menu = SimpleMenu.Create(dim.transform, new Vector2(0, 20), 44, 80);
            menu.Add("Tentar de novo", () => GameManager.Instance.RetryLevelAfterGameOver())
                .Add("Menu principal", () => GameManager.Instance.GoToMenu());
            _gameOverPanel.SetActive(false);
        }

        public void ShowGameOver() => _gameOverPanel.SetActive(true);

        public void ShowLevelComplete(int cells, int total, int enemies, float time, int timeBonus, int lifeBonus, int cellBonus)
        {
            var dim = UIFactory.CreateFullscreen(transform, new Color(0, 0, 0, 0.55f));
            _completePanel = dim.gameObject;
            var panel = UIFactory.CreatePanel(dim.transform, new Vector2(1000, 700));
            UIFactory.CreateText(panel.transform, "SETOR CONCLUÍDO!", 70, UIFactory.Green, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -40));
            string[] labels =
            {
                "Células de energia", "Inimigos desligados", "Tempo",
                "Bônus de tempo", "Bônus de vidas", cellBonus > 0 ? "Bônus 100% células" : "Bônus 100% células"
            };
            string[] values =
            {
                $"{cells}/{total}", enemies.ToString(), FormatTime(time),
                $"+{timeBonus}", $"+{lifeBonus}", cellBonus > 0 ? $"+{cellBonus}" : "---"
            };
            for (int i = 0; i < labels.Length; i++)
            {
                float y = -170 - i * 70;
                UIFactory.CreateText(panel.transform, labels[i], 36, UIFactory.Dim, new Vector2(0.5f, 1f), new Vector2(0f, 0.5f), new Vector2(-420, y), TextAnchor.MiddleLeft, 600);
                UIFactory.CreateText(panel.transform, values[i], 36, i >= 3 ? UIFactory.Yellow : UIFactory.White, new Vector2(0.5f, 1f), new Vector2(1f, 0.5f), new Vector2(420, y), TextAnchor.MiddleRight, 400);
            }
            UIFactory.CreateText(panel.transform, "ENTER para continuar", 30, UIFactory.Cyan, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 36));
        }

        public void PulseCells() => _cellPulse = 1f;

        static string FormatTime(float t)
        {
            int m = Mathf.FloorToInt(t / 60f);
            int s = Mathf.FloorToInt(t % 60f);
            return $"{m:00}:{s:00}";
        }

        void Refresh()
        {
            var gm = GameManager.Instance;
            if (_lives == null) return;
            _lives.text = "x" + gm.Lives;
            _score.text = gm.Score.ToString("000000");
            if (_lastLives >= 0 && gm.Lives != _lastLives) _lifePulse = 1f;
            _lastLives = gm.Lives;
            _lives.color = gm.Lives <= 1 ? UIFactory.Red : UIFactory.White;
        }

        void Update()
        {
            if (_level == null) return;
            _cells.text = $"{_level.CellsCollected}/{_level.CellsTotal}";
            _time.text = FormatTime(_level.Timer);

            int frame = Mathf.FloorToInt(Time.unscaledTime * 8f) % _cellFrames.Length;
            if (_cellFrames[frame] != null) _cellIcon.sprite = _cellFrames[frame];
            int lf = Mathf.FloorToInt(Time.unscaledTime * 2f) % 2;
            if (_lifeFrames[lf] != null) _lifeIcon.sprite = _lifeFrames[lf];

            _cellPulse = Mathf.MoveTowards(_cellPulse, 0f, Time.unscaledDeltaTime * 4f);
            float s = 1f + _cellPulse * 0.35f;
            _cellGroup.localScale = new Vector3(s, s, 1f);
            _cells.color = Color.Lerp(UIFactory.Cyan, Color.white, _cellPulse);

            _lifePulse = Mathf.MoveTowards(_lifePulse, 0f, Time.unscaledDeltaTime * 3f);
            float ls = 1f + _lifePulse * 0.5f;
            _lifeIcon.rectTransform.localScale = new Vector3(ls, ls, 1f);
        }
    }
}
