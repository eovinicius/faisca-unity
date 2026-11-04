"""
Autoria das fases do jogo FAÍSCA.

As fases são descritas com funções auxiliares (coordenadas estilo Unity: x para a
direita, y para cima, y=0 é a linha de baixo) e exportadas como mapas ASCII
(.txt) que o script de Editor da Unity lê para montar as cenas.

Legenda dos mapas:
  .  vazio                    #  bloco de metal (sólido)
  X  caixa (sólido)           =  plataforma atravessável (one-way)
  H  escada                   ^  espinhos no chão
  v  espinhos no teto         ~  lodo tóxico (perigo)
  o  célula de energia        +  vida extra
  P  início do jogador        C  checkpoint
  E  porta de saída           e  robô Ferrugem (patrulha)
  r  Ferrugem Turbo (rápido)  f  drone (voo horizontal)
  d  drone (voo vertical)
  M  plataforma móvel horizontal (célula mais à esquerda); '-' marca o trilho
  V  plataforma móvel vertical (célula de cima, à esquerda); '|' marca o trilho
"""
import os
import sys


class Level:
    def __init__(self, name, title, w, h, music):
        self.name, self.title, self.w, self.h, self.music = name, title, w, h, music
        self.g = [["." for _ in range(w)] for _ in range(h)]

    # y para cima -> linha do array
    def set(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.g[self.h - 1 - y][x] = c

    def get(self, x, y):
        if 0 <= x < self.w and 0 <= y < self.h:
            return self.g[self.h - 1 - y][x]
        return "#" if y < 0 else "."

    def fill(self, x0, x1, y0, y1, c="#"):
        for x in range(x0, x1 + 1):
            for y in range(y0, y1 + 1):
                self.set(x, y, c)

    def ground(self, x0, x1, top=2, c="#"):
        """Chão sólido do y=0 até top-1 (o jogador pisa em y=top)."""
        self.fill(x0, x1, 0, top - 1, c)

    def row(self, x0, x1, y, c):
        self.fill(x0, x1, y, y, c)

    def cells(self, pts):
        for x, y in pts:
            self.set(x, y, "o")

    def ladder(self, x, y0, y1):
        self.fill(x, x, y0, y1, "H")

    def mplat(self, x, y, length):
        """Plataforma móvel horizontal: ocupa 3 células e percorre `length` células no total."""
        self.set(x, y, "M")
        for i in range(1, length):
            self.set(x + i, y, "-")

    def vplat(self, x, ytop, travel):
        """Plataforma móvel vertical: topo em ytop, desce `travel` células."""
        self.set(x, ytop, "V")
        for i in range(1, travel + 1):
            self.set(x, ytop - i, "|")

    def text(self):
        return "\n".join("".join(r) for r in self.g)


# ---------------------------------------------------------------------------
# FASE 1 — Pátio de Sucata (tutorial: andar, pular, correr, coletar)
# ---------------------------------------------------------------------------
def level1():
    L = Level("Level01", "Setor 1 - Pátio de Sucata", 124, 16, "level")
    L.ground(0, 16)
    L.set(3, 2, "P")
    L.cells([(6, 2), (8, 2), (10, 2), (12, 2)])
    # primeiro buraco (2 de largura) — ensina o pulo
    L.cells([(17, 5)])
    L.ground(19, 42)
    # caixas para subir
    L.set(24, 2, "X")
    L.cells([(24, 3)])
    L.fill(28, 29, 2, 3, "X")
    L.cells([(28, 4), (29, 4)])
    L.fill(30, 30, 2, 2, "X")
    # espinhos para pular
    L.row(34, 35, 2, "^")
    L.cells([(34, 5), (35, 5)])
    # primeiro inimigo
    L.set(39, 2, "e")
    # buraco de 3
    L.ground(46, 74)
    L.cells([(44, 5)])
    L.set(48, 2, "C")
    # degraus flutuantes
    L.row(52, 55, 4, "#")
    L.cells([(53, 5), (54, 5)])
    L.row(58, 61, 7, "#")
    L.cells([(59, 8), (60, 8)])
    L.set(66, 2, "e")
    L.cells([(64, 2), (68, 2), (70, 2)])
    # buraco longo (5) — exige correr
    L.cells([(76, 5), (77, 6), (78, 6), (79, 5)])
    L.ground(80, 100)
    L.row(85, 87, 2, "^")
    L.cells([(86, 6)])
    L.row(91, 93, 4, "#")
    L.set(92, 5, "+")
    L.set(97, 2, "e")
    # buraco final (3)
    L.ground(104, 123)
    L.cells([(102, 5)])
    L.cells([(107, 2), (109, 2), (111, 2), (113, 2)])
    L.set(118, 2, "E")
    return L


# ---------------------------------------------------------------------------
# FASE 2 — Esteiras e Escadas (escadas, plataformas atravessáveis, verticalidade)
# ---------------------------------------------------------------------------
def level2():
    L = Level("Level02", "Setor 2 - Esteiras e Escadas", 136, 22, "level")
    L.ground(0, 22)
    L.set(2, 2, "P")
    L.cells([(5, 2), (7, 2)])
    # Torre 1: escada até uma laje alta
    L.ladder(10, 2, 7)               # topo da escada no nível da laje (pisa em y=8)
    L.row(11, 20, 7, "#")            # laje (pisa em y=8)
    L.cells([(13, 8), (15, 8), (17, 8)])
    L.set(18, 8, "e")
    # plataformas atravessáveis em escada descendo
    L.row(23, 26, 6, "=")
    L.cells([(24, 7), (25, 7)])
    L.row(29, 32, 9, "=")
    L.cells([(30, 10), (31, 10)])
    L.row(18, 21, 11, "=")           # bônus no alto
    L.set(19, 12, "+")
    L.cells([(20, 12)])
    # chão com espinhos sob as plataformas
    L.row(23, 34, 2, "^")
    L.ground(35, 60)
    L.set(37, 2, "C")
    L.set(44, 2, "e")
    # Torre 2: escada atravessando duas plataformas one-way
    L.ladder(50, 2, 12)
    L.row(46, 49, 6, "=")
    L.row(51, 55, 6, "=")
    L.cells([(47, 7), (53, 7)])
    L.row(46, 49, 12, "=")
    L.row(51, 58, 12, "=")
    L.cells([(47, 13), (48, 13), (54, 13), (56, 13)])
    L.set(57, 13, "e")
    # passarela alta até a próxima área
    L.row(62, 65, 12, "#")
    L.cells([(63, 13), (64, 13)])
    L.row(69, 72, 11, "#")
    L.cells([(70, 12)])
    # buraco embaixo (cai -> perde vida)
    L.ground(76, 104)
    L.ladder(74, 2, 10)              # escada de volta, ao lado da plataforma
    L.row(75, 77, 10, "#")
    L.set(80, 2, "C")
    L.set(86, 2, "e")
    L.set(95, 2, "e")
    L.row(84, 86, 2, "^")
    L.cells([(85, 5)])
    L.row(90, 92, 6, "=")
    L.cells([(91, 7)])
    L.row(96, 99, 9, "=")
    L.cells([(97, 10), (98, 10)])
    # Torre 3: escada alta com bônus
    L.ladder(103, 2, 15)
    L.row(104, 110, 15, "#")
    L.cells([(105, 16), (107, 16), (109, 16)])
    L.set(110, 16, "+")
    L.row(100, 102, 9, "=")
    # descida para a saída
    L.row(113, 116, 12, "=")
    L.cells([(114, 13)])
    L.row(119, 122, 9, "=")
    L.cells([(120, 10)])
    L.ground(108, 135)
    L.set(124, 2, "e")
    L.cells([(127, 2), (129, 2)])
    L.set(131, 2, "E")
    return L


# ---------------------------------------------------------------------------
# FASE 3 — Torres de Resfriamento (plataformas móveis, drones, lodo tóxico)
# ---------------------------------------------------------------------------
def level3():
    L = Level("Level03", "Setor 3 - Torres de Resfriamento", 150, 26, "level")
    L.row(0, 149, 0, "~")             # lodo cobre o fundo da fase
    L.ground(0, 14, top=4)
    L.set(2, 4, "P")
    L.cells([(6, 4), (8, 4), (10, 4)])
    # primeira plataforma móvel horizontal sobre o lodo
    L.mplat(16, 4, 10)               # x16..25
    L.cells([(19, 6), (22, 6)])
    L.ground(27, 36, top=4)
    L.set(29, 4, "C")
    L.set(33, 4, "e")
    # drone patrulhando sobre um buraco
    L.ground(41, 52, top=4)
    L.cells([(38, 7), (39, 7)])
    L.set(46, 8, "f")
    L.cells([(44, 4), (48, 4)])
    # torre: plataforma vertical
    L.vplat(54, 13, 9)               # sobe/desce entre y=4 e y=13
    L.cells([(55, 9)])
    L.row(58, 66, 13, "#")           # laje alta (pisa em y=14)
    L.cells([(60, 14), (62, 14), (64, 14)])
    L.set(65, 14, "e")
    L.ladder(67, 4, 13)              # escada para descer/subir
    L.ground(67, 80, top=4)
    L.set(70, 4, "C")
    L.row(74, 76, 4, "^")
    L.cells([(75, 7)])
    L.set(78, 8, "d")
    # sequência de plataformas móveis
    L.mplat(82, 5, 9)                # x82..90
    L.cells([(86, 7)])
    L.row(92, 94, 7, "#")
    L.cells([(93, 8)])
    L.vplat(96, 12, 5)
    L.row(100, 103, 12, "#")
    L.cells([(101, 13), (102, 13)])
    L.set(102, 16, "+")
    L.row(101, 103, 15, "=")
    L.set(108, 14, "f")
    L.mplat(105, 10, 10)             # x105..114
    L.cells([(109, 12)])
    L.ground(116, 149, top=4)
    L.set(118, 4, "C")
    L.set(124, 4, "e")
    L.row(128, 129, 4, "^")
    L.cells([(128, 7)])
    L.set(133, 8, "d")
    L.set(138, 4, "e")
    L.cells([(132, 4), (135, 4), (140, 4)])
    L.set(145, 4, "E")
    return L


# ---------------------------------------------------------------------------
# FASE 4 — Núcleo do Gerador (tudo combinado, inimigos rápidos, precisão)
# ---------------------------------------------------------------------------
def level4():
    L = Level("Level04", "Setor 4 - Núcleo do Gerador", 168, 24, "final")
    L.row(0, 167, 0, "~")
    L.row(0, 167, 23, "#")           # teto
    L.ground(0, 12, top=4)
    L.set(2, 4, "P")
    L.cells([(5, 4), (7, 4), (9, 4)])
    # corredor com espinhos no teto e inimigo rápido
    L.ground(13, 34, top=4)
    L.row(14, 33, 9, "#")            # teto baixo
    L.row(16, 31, 8, "v")
    L.set(22, 4, "r")
    L.row(26, 27, 4, "^")
    L.cells([(18, 4), (26, 6), (30, 4)])
    # salto de corrida sobre o lodo (5)
    L.cells([(36, 6), (37, 7), (38, 6)])
    L.ground(40, 52, top=4)
    L.set(42, 4, "C")
    L.set(48, 4, "e")
    # escalada vertical com drones
    L.ladder(53, 4, 16)
    L.row(54, 58, 10, "=")
    L.cells([(56, 11)])
    L.row(54, 62, 16, "#")
    L.cells([(57, 17), (59, 17), (61, 17)])
    L.set(58, 13, "f")
    # plataformas móveis alternadas no alto
    L.mplat(64, 15, 9)               # x64..72
    L.cells([(68, 17)])
    L.vplat(74, 16, 6)
    L.row(78, 82, 10, "#")
    L.set(80, 11, "r")
    L.cells([(79, 11), (81, 11)])
    L.ground(78, 82, top=4)
    L.ladder(83, 4, 10)
    L.set(80, 4, "+")
    # área do checkpoint central
    L.ground(84, 104, top=4)
    L.set(86, 4, "C")
    L.row(90, 92, 4, "^")
    L.row(96, 98, 4, "^")
    L.cells([(91, 7), (97, 7)])
    L.set(94, 4, "r")
    L.set(101, 8, "d")
    # ponte de plataformas móveis sobre o lodo com drones
    L.mplat(106, 5, 8)               # x106..113
    L.set(116, 9, "f")
    L.row(115, 117, 5, "#")
    L.cells([(116, 6)])
    L.mplat(119, 6, 8)               # x119..126
    L.cells([(122, 8)])
    L.vplat(128, 12, 7)
    L.row(132, 136, 12, "#")
    L.cells([(133, 13), (135, 13)])
    L.row(137, 138, 15, "=")
    L.row(132, 136, 18, "=")
    L.cells([(134, 19)])
    L.set(136, 19, "+")
    # reta final
    L.ground(139, 167, top=4)
    L.set(141, 4, "C")
    L.set(147, 4, "r")
    L.row(151, 152, 4, "^")
    L.cells([(151, 7)])
    L.set(155, 8, "f")
    L.set(158, 4, "e")
    L.cells([(145, 4), (149, 4), (156, 4), (160, 4)])
    L.set(163, 4, "E")
    return L


LEVELS = [level1, level2, level3, level4]


def build_all():
    return [f() for f in LEVELS]


if __name__ == "__main__":
    out = sys.argv[1] if len(sys.argv) > 1 else "."
    os.makedirs(out, exist_ok=True)
    for L in build_all():
        with open(os.path.join(out, L.name + ".txt"), "w", encoding="utf-8") as f:
            f.write(L.text() + "\n")
        print(L.name, L.title, f"{L.w}x{L.h}")
        print(L.text())
        print()
