"""
Validador de fases: simula a física do jogador (mesmas constantes do
PlayerController.cs) sobre o mapa ASCII e faz uma busca em largura pelos
estados alcançáveis. Confirma que a saída é alcançável a partir do início e
que todas as células de energia podem ser coletadas.

Inimigos são ignorados (podem ser pisados ou evitados); plataformas móveis
são aproximadas como plataformas atravessáveis ao longo de todo o trilho.
"""
import math
import sys
from collections import deque

from levels import build_all

WALK, RUN = 5.5, 8.5
G = 9.81 * 3.6
JUMP_V = 15.5
FALL_MULT, LOW_JUMP_MULT = 1.7, 2.4
MAX_FALL = 18.0
CLIMB = 4.5
LADDER_POP = 7.0
PW, PH = 0.70, 0.90
DT = 1 / 60

SOLID = set("#X")


class Map:
    def __init__(self, L):
        self.L = L
        self.w, self.h = L.w, L.h
        self.solid, self.oneway, self.ladder, self.hazard = set(), set(), set(), []
        self.cells, self.exit, self.start = [], None, None
        for y in range(L.h):
            for x in range(L.w):
                c = L.get(x, y)
                if c in SOLID:
                    self.solid.add((x, y))
                elif c == "=":
                    self.oneway.add((x, y))
                elif c == "H":
                    self.ladder.add((x, y))
                elif c == "^":
                    self.hazard.append((x + 0.1, y, x + 0.9, y + 0.45))
                elif c == "v":
                    self.hazard.append((x + 0.1, y + 0.55, x + 0.9, y + 1))
                elif c == "~":
                    self.hazard.append((x, y, x + 1, y + 0.75))
                elif c == "o":
                    self.cells.append((x + 0.5, y + 0.5))
                elif c == "E":
                    self.exit = (x, y, x + 1, y + 2)
                elif c == "P":
                    self.start = (x + 0.5, float(y))
                elif c == "M":
                    n = 1
                    while L.get(x + n, y) == "-":
                        n += 1
                    for i in range(n):
                        self.oneway.add((x + i, y))
                elif c == "V":
                    n = 0
                    while L.get(x, y - n - 1) == "|":
                        n += 1
                    for yy in range(y - n, y + 1):
                        for i in range(3):
                            self.oneway.add((x + i, yy))

    def is_solid(self, x, y):
        if x < 0 or x >= self.w:
            return True  # paredes invisíveis nas bordas
        return (x, y) in self.solid

    def box_hits_solid(self, x0, y0, x1, y1):
        for tx in range(math.floor(x0), math.floor(x1 - 1e-6) + 1):
            for ty in range(math.floor(y0), math.floor(y1 - 1e-6) + 1):
                if self.is_solid(tx, ty):
                    return True
        return False

    def hits_hazard(self, x0, y0, x1, y1):
        s = 0.05
        for hx0, hy0, hx1, hy1 in self.hazard:
            if x0 + s < hx1 and x1 - s > hx0 and y0 + s < hy1 and y1 - s > hy0:
                return True
        return y1 < -1

    def on_ladder(self, cx, fy):
        x0, x1 = cx - 0.15, cx + 0.15
        for tx in range(math.floor(x0), math.floor(x1) + 1):
            for ty in range(math.floor(fy), math.floor(fy + PH - 1e-6) + 1):
                if (tx, ty) in self.ladder:
                    return tx
        return None

    def grounded(self, cx, fy):
        x0, x1 = cx - PW / 2, cx + PW / 2
        ty = round(fy) - 1
        if abs(fy - round(fy)) > 0.02:
            return False
        for tx in range(math.floor(x0 + 0.02), math.floor(x1 - 0.02) + 1):
            if self.is_solid(tx, ty) or (tx, ty) in self.oneway:
                return True
        return False


def simulate(m, cx, fy, vx, vy, hold, air_switch=None, max_t=2.6, grab_ladder=True):
    """Simula um salto/queda. Retorna (lista de pontos visitados, evento, estado final)."""
    t = 0.0
    pts = []
    while t < max_t:
        t += DT
        if air_switch and t >= air_switch[0]:
            vx = air_switch[1]
        # gravidade com multiplicadores (pulo variável e queda mais rápida)
        gm = 1.0
        if vy < 0:
            gm = FALL_MULT
        elif vy > 0 and t > hold:
            gm = LOW_JUMP_MULT
        vy = max(vy - G * gm * DT, -MAX_FALL)
        # eixo X
        nx = cx + vx * DT
        if m.box_hits_solid(nx - PW / 2, fy + 0.01, nx + PW / 2, fy + PH):
            vx = 0
        else:
            cx = nx
        # eixo Y
        ny = fy + vy * DT
        if vy > 0:
            if m.box_hits_solid(cx - PW / 2, fy, cx + PW / 2, ny + PH):
                ny = math.floor(ny + PH) - PH
                vy = 0
            fy = ny
        else:
            landed = False
            if m.box_hits_solid(cx - PW / 2, ny, cx + PW / 2, fy + PH - 0.01):
                landed = True
            else:
                # plataformas atravessáveis: só colidem caindo de cima
                top = math.floor(fy + 1e-6)
                if ny < top <= fy + 1e-6:
                    for tx in range(math.floor(cx - PW / 2 + 0.02), math.floor(cx + PW / 2 - 0.02) + 1):
                        if (tx, top - 1) in m.oneway:
                            landed = True
            if landed:
                fy = float(math.floor(fy + 1e-6))
                if not m.grounded(cx, fy):
                    # bateu de lado numa quina; deixa escorregar
                    fy = ny
                else:
                    pts.append((cx, fy))
                    return pts, "land", (cx, fy)
            else:
                fy = ny
        pts.append((cx, fy))
        box = (cx - PW / 2, fy, cx + PW / 2, fy + PH)
        if m.hits_hazard(*box):
            return pts, "dead", None
        if grab_ladder and t > 0.12:
            lx = m.on_ladder(cx, fy)
            if lx is not None:
                return pts, "ladder", (lx + 0.5, round(fy * 2) / 2)
    return pts, "timeout", None


def analyze(L, verbose=False):
    m = Map(L)
    assert m.start and m.exit, "fase sem início ou saída"
    q = deque()
    seen = set()
    collected = set()
    reached_exit = False
    visited_pts = []

    def key(kind, cx, fy):
        return (kind, round(cx * 4) / 4, round(fy * 2) / 2)

    def push(kind, cx, fy):
        k = key(kind, cx, fy)
        if k not in seen:
            seen.add(k)
            q.append(k)

    def touch(pts):
        nonlocal reached_exit
        for cx, fy in pts:
            for i, (ox, oy) in enumerate(m.cells):
                if i in collected:
                    continue
                nx = min(max(ox, cx - PW / 2), cx + PW / 2)
                ny = min(max(oy, fy), fy + PH)
                if (nx - ox) ** 2 + (ny - oy) ** 2 <= 0.40 ** 2:
                    collected.add(i)
            ex0, ey0, ex1, ey1 = m.exit
            if cx - PW / 2 < ex1 - 0.2 and cx + PW / 2 > ex0 + 0.2 and fy < ey1 and fy + PH > ey0:
                reached_exit = True

    def result(ev, st):
        if ev == "land":
            push("g", *st)
        elif ev == "ladder":
            push("l", *st)

    push("g", *m.start)
    while q:
        kind, cx, fy = q.popleft()
        touch([(cx, fy)])
        visited_pts.append((kind, cx, fy))
        if kind == "g":
            if not m.grounded(cx, fy):
                pts, ev, st = simulate(m, cx, fy, 0, 0, 0)
                touch(pts)
                result(ev, st)
                continue
            for d in (-0.25, 0.25):
                nx = cx + d
                if m.box_hits_solid(nx - PW / 2, fy + 0.01, nx + PW / 2, fy + PH):
                    continue
                if m.hits_hazard(nx - PW / 2, fy, nx + PW / 2, fy + PH):
                    continue
                if m.grounded(nx, fy):
                    push("g", nx, fy)
                else:
                    for sp in (WALK, RUN):
                        pts, ev, st = simulate(m, nx, fy, math.copysign(sp, d), 0, 0)
                        touch(pts)
                        result(ev, st)
            for dr in (-1, 0, 1):
                for sp in ((WALK, RUN) if dr else (0,)):
                    for hold in (99, 0.12):
                        for sw in (None, (0.30, 0), (0.22, -dr * WALK) if dr else (0.25, WALK), (0.25, -WALK) if not dr else None):
                            pts, ev, st = simulate(m, cx, fy, dr * sp, JUMP_V, hold, sw)
                            touch(pts)
                            result(ev, st)
            lx = m.on_ladder(cx, fy) or m.on_ladder(cx, fy - 0.5)
            if lx is not None:
                push("l", lx + 0.5, fy if m.on_ladder(cx, fy) is not None else fy - 0.5)
        else:  # na escada
            for d in (-0.5, 0.5):
                nf = fy + d
                if m.box_hits_solid(cx - PW / 2, nf, cx + PW / 2, nf + PH):
                    if d < 0:
                        push("g", cx, float(math.ceil(nf)))
                    continue
                if m.on_ladder(cx, nf) is not None:
                    push("l", cx, nf)
                elif d > 0:
                    # saiu pelo topo: impulso para cima e passo lateral
                    for dr in (-1, 0, 1):
                        pts, ev, st = simulate(m, cx, nf, dr * WALK, LADDER_POP, 0, grab_ladder=False)
                        touch(pts)
                        result(ev, st)
            for dr in (-1, 1):
                for sp in (WALK, RUN):
                    pts, ev, st = simulate(m, cx, fy, dr * sp, JUMP_V, 99, grab_ladder=False)
                    touch(pts)
                    result(ev, st)
                    pts, ev, st = simulate(m, cx, fy, dr * sp, 0, 0, grab_ladder=False)
                    touch(pts)
                    result(ev, st)
    missing = [m.cells[i] for i in range(len(m.cells)) if i not in collected]
    return {
        "exit": reached_exit,
        "cells": len(m.cells),
        "collected": len(collected),
        "missing": missing,
        "states": len(seen),
        "visited": visited_pts,
    }


if __name__ == "__main__":
    ok = True
    for L in build_all():
        r = analyze(L)
        status = "OK" if r["exit"] and not r["missing"] else "FALHA"
        if status != "OK":
            ok = False
        print(f"{L.name}: saída={'sim' if r['exit'] else 'NÃO'} células={r['collected']}/{r['cells']} estados={r['states']} -> {status}")
        if r["missing"]:
            print("   células inalcançáveis:", r["missing"])
    sys.exit(0 if ok else 1)
