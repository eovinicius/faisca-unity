"""
Renderiza os mapas das fases (a partir dos .txt) com os mesmos sprites do jogo.
Gera imagens de documentação: Docs/levels/LevelXX.png e uma prévia "em jogo"
(recorte de 24x13,5 tiles, o tamanho da câmera) para cada fase.
"""
import os
import sys

from PIL import Image

T = 16


def load(spr, sub, name):
    return Image.open(os.path.join(spr, sub, name + ".png")).convert("RGBA")


def render(level_txt, spr, out_full, out_view=None, view_x=None, scale=2):
    rows = [l.rstrip("\n") for l in open(level_txt, encoding="utf-8") if l.strip()]
    H, W = len(rows), max(len(r) for r in rows)

    def at(x, y):
        if y < 0 or y >= H or x < 0 or x >= W:
            return "\0"
        r = rows[H - 1 - y]
        return r[x] if x < len(r) else "."

    def solid(x, y):
        c = at(x, y)
        return c == "\0" or c in "#X"

    img = Image.new("RGBA", (W * T, max(H, 14) * T))
    IH = img.height
    # fundo
    sky = load(spr, "Background", "BG_sky").resize((8, IH))
    img.paste(sky.resize((img.width, IH)), (0, 0))
    for layer in ("BG_stars", "BG_city", "BG_factory"):
        L = load(spr, "Background", layer)
        for x in range(0, img.width, L.width):
            img.alpha_composite(L, (x, IH - L.height))

    def put(im, x, y, anchor="cell"):
        # x,y em tiles (coordenadas Unity, y para cima)
        if anchor == "cell":
            px, py = int(x * T), IH - int((y + 1) * T)
        else:  # bottom-center em (x, y)
            px, py = int(x * T - im.width / 2), IH - int(y * T) - im.height
        img.alpha_composite(im, (px, py))

    later = []
    for y in range(H):
        for x in range(W):
            c = at(x, y)
            if c == "#":
                t = 0 if solid(x, y + 1) else 1
                l = 0 if solid(x - 1, y) else 1
                r = 0 if solid(x + 1, y) else 1
                put(load(spr, "Tiles", f"Tile_metal_{t}{l}{r}"), x, y)
            elif c == "X":
                put(load(spr, "Tiles", "Tile_crate"), x, y)
            elif c == "=":
                lw = at(x - 1, y) in "=H"
                rw = at(x + 1, y) in "=H"
                k = "mid" if lw == rw else ("right" if lw else "left")
                put(load(spr, "Tiles", f"Tile_girder_{k}"), x, y)
            elif c == "H":
                top = at(x, y + 1) != "H"
                bridge = at(x - 1, y) == "=" or at(x + 1, y) == "="
                put(load(spr, "Tiles", "Tile_ladder_top" if (top or bridge) else "Tile_ladder"), x, y)
            elif c == "^":
                put(load(spr, "Tiles", "Tile_spikes_up"), x, y)
            elif c == "v":
                put(load(spr, "Tiles", "Tile_spikes_down"), x, y)
            elif c == "~":
                later.append((load(spr, "Tiles", "Tile_sludge_fill" if at(x, y + 1) == "~" else "Tile_sludge_top"), x, y, "cell"))
            elif c == "o":
                put(load(spr, "Items", "Cell_spin_0"), x, y)
            elif c == "+":
                put(load(spr, "Items", "Life_pulse_0"), x, y)
            elif c == "C":
                put(load(spr, "Items", "Checkpoint_off_0"), x + 0.5, y, "bc")
            elif c == "E":
                put(load(spr, "Items", "Door_idle_0"), x + 0.5, y, "bc")
            elif c == "P":
                later.append((load(spr, "Player", "Player_idle_0"), x + 0.5, y, "bc"))
            elif c == "e":
                put(load(spr, "Enemies", "Ferrugem_walk_0"), x + 0.5, y, "bc")
            elif c == "r":
                put(load(spr, "Enemies", "Turbo_walk_0"), x + 0.5, y, "bc")
            elif c in "fd":
                put(load(spr, "Enemies", "Drone_fly_0"), x + 0.5, y, "bc")
            elif c == "M":
                put(load(spr, "Tiles", "MovingPlatform"), x, y)
            elif c == "V":
                put(load(spr, "Tiles", "MovingPlatform"), x, y)
    for im, x, y, a in later:
        put(im, x, y, a)

    full = img.resize((img.width * scale, img.height * scale), Image.NEAREST)
    full.save(out_full)
    if out_view:
        vw, vh = 24 * T, int(13.5 * T)
        x0 = int(view_x * T)
        crop = img.crop((x0, IH - vh, x0 + vw, IH))
        crop.resize((vw * 4, vh * 4), Image.NEAREST).save(out_view)
    return W, H


if __name__ == "__main__":
    levels_dir, spr, out = sys.argv[1], sys.argv[2], sys.argv[3]
    os.makedirs(out, exist_ok=True)
    views = {"Level01": 0, "Level02": 40, "Level03": 50, "Level04": 50}
    for f in sorted(os.listdir(levels_dir)):
        if f.endswith(".txt"):
            n = f[:-4]
            W, H = render(os.path.join(levels_dir, f), spr, os.path.join(out, n + ".png"),
                          os.path.join(out, n + "_camera.png"), views.get(n, 0))
            print(n, W, H)
