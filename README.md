# ⚡ Faísca: Reacender a Cidade

Jogo de plataforma 2D original desenvolvido na **Unity** com **C#** para a disciplina de Game Development.

A Cidade de Volt apagou. **Faísca**, um pequeno robô de manutenção, precisa atravessar os quatro setores da usina abandonada, recolhendo **Células de Energia** e desviando de robôs defeituosos, espinhos e lodo tóxico, até alcançar o Núcleo e religar o Gerador Central.

![Setor 2 – Esteiras e Escadas](Docs/levels/Level02_camera.png)

---

## 🎮 Destaques

- **Movimento com "game feel"**: aceleração/desaceleração, corrida, pulo de altura variável, *coyote time*, *buffer* de pulo, queda acelerada e velocidade terminal.
- **Escalada** de escadas, **plataformas atravessáveis** (one-way, com descida por Baixo + Pulo) e **plataformas móveis** que carregam o jogador.
- **4 setores** com dificuldade crescente, cada um introduzindo uma mecânica nova.
- **3 tipos de inimigo** (Ferrugem, Ferrugem Turbo e Drone) – derrote-os pulando em cima.
- **HUD** com vidas, células coletadas, pontuação e tempo; **pausa**, **fim de jogo**, **resumo da fase** com bônus e **recorde salvo**.
- **Feedback visual e sonoro** em todas as ações: partículas em pixel, *squash & stretch*, tremor de tela, flash e efeitos sonoros.
- **Arte, fonte, sons e músicas 100% originais**, gerados por scripts incluídos no repositório (`Tools/`).
- **Animações pelo Animator da Unity** (AnimationClips + Animator Controllers com parâmetros e transições).
- Fases descritas em **mapas de texto** e montadas automaticamente em **Tilemaps** por um script de Editor; um **validador automático** garante que todas as fases são completáveis e que 100% das células são alcançáveis.

## 🕹️ Controles

| Ação | Teclado | Controle |
|---|---|---|
| Mover | Setas ou A / D | Analógico / D-pad |
| Correr | Shift (segurar) ou X | Botão Oeste / RT |
| Pular (segure para pular mais alto) | Espaço ou Z | Botão Sul |
| Escalar | Cima / Baixo na escada | Analógico / D-pad |
| Descer de plataforma | Baixo + Pular | — |
| Pausa | Esc | Start |
| Música liga/desliga | M | — |
| Tela cheia | F11 | — |
| Captura de tela | F12 | — |

## 🗺️ Fases

| Setor | Novidade | Desafios |
|---|---|---|
| 1 – Pátio de Sucata | Andar, pular, correr, coletar | Vãos, caixas, espinhos, robôs lentos |
| 2 – Esteiras e Escadas | Escadas e plataformas one-way | Torres verticais, buracos sem chão |
| 3 – Torres de Resfriamento | Plataformas móveis, drones, lodo | Travessias sobre lodo, elevador vertical |
| 4 – Núcleo do Gerador | Robôs Turbo, espinhos no teto | Tudo combinado, precisão |

Mapas completos (renderizados a partir dos arquivos de fase com os sprites do jogo):

![Setor 1](Docs/levels/Level01.png)
![Setor 2](Docs/levels/Level02.png)
![Setor 3](Docs/levels/Level03.png)
![Setor 4](Docs/levels/Level04.png)

### Capturas de tela

| Menu principal | Setor 1 com o HUD | Pausa |
|---|---|---|
| ![Menu principal](Docs/screenshots/01_menu.png) | ![Setor 1](Docs/screenshots/02_setor1.png) | ![Pausa](Docs/screenshots/03_pausa.png) |

## ▶️ Como executar

### Jogar a versão exportada
1. Baixe o `Faisca_Windows.zip` (enviado junto com a entrega do trabalho ou, se houver, na página de [Releases](../../releases)).
2. Extraia e execute `Faisca.exe` (Windows).

### Abrir o projeto na Unity
Requisitos: **Unity 2022.3 LTS ou Unity 6** com o módulo *Windows Build Support* (instalado pelo Unity Hub).
O build da versão publicada foi gerado e testado na **Unity 6.6 (6000.6.11f1)**, com o template *2D (Built-In Render Pipeline)*.

1. Clone o repositório e abra a pasta no **Unity Hub** (*Add → Add project from disk*).
2. Ao abrir pela primeira vez, a Unity pergunta se deseja **gerar o projeto** – clique em **Gerar agora**.
   (Ou use o menu **Faísca → 1. Gerar projeto completo**.) O gerador cria tiles, animações, Animator Controllers, prefabs, as 6 cenas e configura o Build Settings.
3. Abra `Assets/Faisca/Scenes/MainMenu.unity` e aperte **Play**.
4. Para exportar: **Faísca → 2. Exportar jogo (Windows)**. O executável é gerado em `Builds/Windows/`.

## 🧱 Estrutura

```
Assets/Faisca/
├── Scripts/
│   ├── Core/       GameManager, AudioManager, GameInput, PhysicsCompat
│   ├── Player/     PlayerController
│   ├── Enemies/    Enemy, PatrolEnemy, FlyingEnemy
│   ├── Level/      LevelManager, Collectible, Checkpoint, ExitDoor, Hazard, MovingPlatform
│   ├── UI/         HUD, MainMenu, EndingScreen, SimpleMenu, ScreenFader, UIFactory
│   └── FX/         CameraFollow, ParallaxLayer, PixelBurst
├── Editor/         FaiscaProjectBuilder (gera cenas, prefabs, animações e o build)
├── Levels/         Level01..04.txt (mapas das fases)
├── Art/Sprites/    Player, Enemies, Items, Tiles, Background, FX
├── Resources/      Audio (sons e músicas), Fonts (fonte pixel), UI (ícones e logo)
├── Scenes/         (geradas) MainMenu, Level01..04, Ending
└── Generated/      (gerados) Tiles, Animations, Prefabs
Tools/              Geradores em Python: sprites, fonte, áudio, fases e validador
Docs/               Relatório teórico, mapas das fases e capturas de tela
```

### Legenda dos mapas de fase

```
#  bloco sólido     X  caixa            =  plataforma atravessável   H  escada
^  espinhos (chão)  v  espinhos (teto)  ~  lodo tóxico               o  célula de energia
+  vida extra       P  início           C  checkpoint                E  portal de saída
e  robô Ferrugem    r  Ferrugem Turbo   f  drone horizontal          d  drone vertical
M  plataforma móvel horizontal ('-' marca o trilho)   V  plataforma móvel vertical ('|' marca o trilho)
```

## 🏗️ Arquitetura

- **GameManager** (persistente): vidas, pontuação, células, progresso salvo, fluxo entre cenas.
- **AudioManager** (persistente): trilhas com *crossfade*, efeitos com variação de tom.
- **LevelManager** (por fase): checkpoint, contagem de células, cronômetro, pausa, fim de jogo e conclusão.
- **PlayerController**: física em `FixedUpdate`, entrada e animação em `Update`; escada consultando o Tilemap; carregamento por plataformas móveis.
- **HUD**: interface criada por código, atualizada por evento (`OnStatsChanged`).
- **GameInput**: abstração de entrada compatível com o Input Manager antigo e o novo Input System.

## 🔧 Ferramentas (`Tools/`)

| Script | Função |
|---|---|
| `sprites.py` | Desenha toda a pixel art (personagem, inimigos, itens, tiles, fundos, logo) |
| `pixelfont.py` | Gera a fonte TTF pixelada "Faisca Pixel" com acentos do português |
| `audio.py` | Sintetizador chiptune: 15 efeitos sonoros e 3 trilhas |
| `levels.py` | Autoria das fases e exportação dos mapas `.txt` |
| `sim.py` | Validador: simula a física do jogador e confirma que cada fase é completável |
| `render_levels.py` | Renderiza os mapas das fases para a documentação |

```bash
pip install pillow numpy fonttools
python Tools/levels.py Assets/Faisca/Levels
python Tools/sim.py          # valida as 4 fases
```

## 📜 Créditos

Design, programação, pixel art, fonte, efeitos sonoros e músicas: **Vinicius**.
Todos os assets são originais e foram produzidos para este projeto.

Projeto acadêmico – UniFECAF, Análise e Desenvolvimento de Sistemas, disciplina de Game Development.
