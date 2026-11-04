using UnityEngine;
using UnityEngine.UI;

namespace Faisca
{
    /// <summary>Tela final: encerramento da história, estatísticas da partida e volta ao menu.</summary>
    public class EndingScreen : MonoBehaviour
    {
        Text _prompt;
        RectTransform _scroll;
        float _t;

        void Start()
        {
            Time.timeScale = 1f;
            AudioManager.Instance.StopMusic(0.2f);
            AudioManager.Instance.PlaySfx("victory", 1f, 0f);
            Invoke(nameof(StartMusic), 2.6f);

            var gm = GameManager.Instance;
            var canvas = UIFactory.CreateCanvas("EndingCanvas", 10);
            var root = canvas.transform;
            _scroll = UIFactory.CreateRect("Content", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920, 1080));

            UIFactory.CreateText(_scroll, "A CIDADE DE VOLT BRILHA DE NOVO!", 64, UIFactory.Yellow, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -70));
            UIFactory.CreateParagraph(_scroll,
                "Com as células de energia recuperadas, Faísca chegou ao Núcleo\n" +
                "e reacendeu o Gerador Central. Uma a uma, as luzes da cidade\n" +
                "voltaram a piscar - e o pequeno robô de manutenção virou lenda.",
                32, UIFactory.White, new Vector2(0.5f, 1f), new Vector2(0, -190), new Vector2(1500, 200));

            float pct = gm.TotalCellsAvailable > 0 ? 100f * gm.TotalCells / gm.TotalCellsAvailable : 0f;
            string[] labels = { "Pontuação final", "Células de energia", "Robôs desligados", "Vidas restantes", "Tempo total", "Recorde" };
            string[] values =
            {
                gm.Score.ToString("000000"),
                $"{gm.TotalCells}/{gm.TotalCellsAvailable} ({pct:0}%)",
                gm.EnemiesDefeated.ToString(),
                gm.Lives.ToString(),
                $"{Mathf.FloorToInt(gm.PlayTime / 60f):00}:{Mathf.FloorToInt(gm.PlayTime % 60f):00}",
                gm.HighScore.ToString("000000")
            };
            for (int i = 0; i < labels.Length; i++)
            {
                float y = -440 - i * 64;
                UIFactory.CreateText(_scroll, labels[i], 38, UIFactory.Dim, new Vector2(0.5f, 1f), new Vector2(0f, 0.5f), new Vector2(-460, y), TextAnchor.MiddleLeft, 600);
                UIFactory.CreateText(_scroll, values[i], 38, i == 0 ? UIFactory.Yellow : UIFactory.White, new Vector2(0.5f, 1f), new Vector2(1f, 0.5f), new Vector2(460, y), TextAnchor.MiddleRight, 600);
            }

            string rank = pct >= 100f ? "CLASSIFICAÇÃO: S - ENGENHEIRO-CHEFE" : pct >= 80f ? "CLASSIFICAÇÃO: A - TÉCNICO SÊNIOR" : pct >= 50f ? "CLASSIFICAÇÃO: B - TÉCNICO" : "CLASSIFICAÇÃO: C - APRENDIZ";
            UIFactory.CreateText(_scroll, rank, 40, UIFactory.Green, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 170));
            _prompt = UIFactory.CreateText(_scroll, "OBRIGADO POR JOGAR!   ENTER: MENU PRINCIPAL", 32, UIFactory.Cyan, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 70));
        }

        void StartMusic() => AudioManager.Instance.PlayMusic("music_menu");

        void Update()
        {
            _t += Time.deltaTime;
            if (_prompt != null)
            {
                var c = _prompt.color;
                c.a = 0.55f + Mathf.Sin(_t * 4f) * 0.45f;
                _prompt.color = c;
            }
            if (_t > 1.5f && (GameInput.ConfirmPressed || GameInput.BackPressed || GameInput.MouseClicked))
            {
                AudioManager.Instance.PlaySfx("menu_select", 0.8f, 0f);
                GameManager.Instance.GoToMenu();
                _t = -100f;
            }
            // confete de pixels
            if (Random.value < 0.25f && Camera.main != null)
            {
                var cam = Camera.main;
                float hw = cam.orthographicSize * cam.aspect;
                Vector2 p = (Vector2)cam.transform.position + new Vector2(Random.Range(-hw, hw), cam.orthographicSize + 0.5f);
                Color[] cols = { UIFactory.Yellow, UIFactory.Cyan, UIFactory.Green, UIFactory.Amber };
                PixelBurst.Spawn(p, cols[Random.Range(0, cols.Length)], 1, 1f, 4f, true, 1.5f);
            }
        }
    }
}
