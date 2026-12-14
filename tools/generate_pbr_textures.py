import os
import numpy as np
from PIL import Image

OUT_DIR = r"e:\GameNew\EmberIsle_Unity\Assets\_Project\Art\Textures\PBR"


def tileable_noise(period_x: int, period_y: int, seed: int, size: int) -> np.ndarray:
    """Generates smooth, perfectly tileable 2D value noise on a periodic lattice."""
    rng = np.random.default_rng(seed)
    grid = rng.random((period_y, period_x), dtype=np.float32)

    y_coords = (np.arange(size, dtype=np.float32) / size) * period_y
    x_coords = (np.arange(size, dtype=np.float32) / size) * period_x

    y0 = np.floor(y_coords).astype(np.int32) % period_y
    x0 = np.floor(x_coords).astype(np.int32) % period_x
    y1 = (y0 + 1) % period_y
    x1 = (x0 + 1) % period_x

    ty = y_coords - np.floor(y_coords)
    tx = x_coords - np.floor(x_coords)
    sy = ty * ty * ty * (ty * (ty * 6.0 - 15.0) + 10.0)
    sx = tx * tx * tx * (tx * (tx * 6.0 - 15.0) + 10.0)

    c00 = grid[np.ix_(y0, x0)]
    c10 = grid[np.ix_(y0, x1)]
    c01 = grid[np.ix_(y1, x0)]
    c11 = grid[np.ix_(y1, x1)]

    top = c00 * (1.0 - sx[None, :]) + c10 * sx[None, :]
    bot = c01 * (1.0 - sx[None, :]) + c11 * sx[None, :]
    return top * (1.0 - sy[:, None]) + bot * sy[:, None]


def fbm(base_px: int, base_py: int, octaves: int, seed: int, size: int, lacunarity: int = 2, gain: float = 0.5) -> np.ndarray:
    acc = np.zeros((size, size), dtype=np.float32)
    amp = 1.0
    norm = 0.0
    px, py = base_px, base_py
    for i in range(octaves):
        acc += tileable_noise(px, py, seed + i * 37, size) * amp
        norm += amp
        amp *= gain
        px *= lacunarity
        py *= lacunarity
    return acc / norm


def ridge_fbm(base_px: int, base_py: int, octaves: int, seed: int, size: int) -> np.ndarray:
    acc = np.zeros((size, size), dtype=np.float32)
    amp = 1.0
    norm = 0.0
    px, py = base_px, base_py
    for i in range(octaves):
        n = tileable_noise(px, py, seed + i * 53, size)
        r = 1.0 - np.abs(n * 2.0 - 1.0)
        acc += (r * r) * amp
        norm += amp
        amp *= 0.5
        px *= 2
        py *= 2
    return acc / norm


def height_to_normal(height: np.ndarray, strength: float) -> np.ndarray:
    """Computes seamless tangent-space normal map from tileable heightfield."""
    dx = (np.roll(height, -1, axis=1) - np.roll(height, 1, axis=1)) * 0.5 * strength
    dy = (np.roll(height, -1, axis=0) - np.roll(height, 1, axis=0)) * 0.5 * strength
    nx = -dx
    ny = dy
    nz = np.ones_like(height)
    inv_len = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz + 1e-8)
    rgb = np.stack([
        (nx * inv_len) * 0.5 + 0.5,
        (ny * inv_len) * 0.5 + 0.5,
        (nz * inv_len) * 0.5 + 0.5,
    ], axis=-1)
    return np.clip(rgb * 255.0, 0, 255).astype(np.uint8)


def blend_color(t: np.ndarray, col_a, col_b) -> np.ndarray:
    t = np.clip(t, 0.0, 1.0)[..., None]
    a = np.asarray(col_a, dtype=np.float32)
    b = np.asarray(col_b, dtype=np.float32)
    if a.ndim == 1:
        a = a[None, None, :]
    if b.ndim == 1:
        b = b[None, None, :]
    return a * (1.0 - t) + b * t


def save_triplet(name: str, albedo_f: np.ndarray, height_f: np.ndarray, metallic_f: np.ndarray, smoothness_f: np.ndarray, normal_strength: float):
    size = height_f.shape[0]
    albedo_u8 = np.clip(albedo_f * 255.0, 0, 255).astype(np.uint8)
    normal_u8 = height_to_normal(height_f, normal_strength)

    mask = np.zeros((size, size, 4), dtype=np.uint8)
    mask[..., 0] = np.clip(metallic_f * 255.0, 0, 255).astype(np.uint8)
    mask[..., 3] = np.clip(smoothness_f * 255.0, 0, 255).astype(np.uint8)

    Image.fromarray(albedo_u8, mode="RGB").save(os.path.join(OUT_DIR, f"{name}_Albedo.png"))
    Image.fromarray(normal_u8, mode="RGB").save(os.path.join(OUT_DIR, f"{name}_Normal.png"))
    Image.fromarray(mask, mode="RGBA").save(os.path.join(OUT_DIR, f"{name}_Mask.png"))


def draw_segment(canvas_rgb: np.ndarray, canvas_a: np.ndarray, canvas_h: np.ndarray,
                 x0: float, y0: float, x1: float, y1: float, r0: float, r1: float,
                 col0, col1, height_val: float):
    """Rasterizes a smooth anti-aliased tapered organic needle/blade/twig into RGBA + height."""
    size = canvas_a.shape[0]
    pad = max(r0, r1) + 2.0
    min_x = max(0, int(np.floor(min(x0, x1) - pad)))
    max_x = min(size - 1, int(np.ceil(max(x0, x1) + pad)))
    min_y = max(0, int(np.floor(min(y0, y1) - pad)))
    max_y = min(size - 1, int(np.ceil(max(y0, y1) + pad)))
    if min_x > max_x or min_y > max_y:
        return

    yy, xx = np.mgrid[min_y:max_y + 1, min_x:max_x + 1].astype(np.float32)
    vx = x1 - x0
    vy = y1 - y0
    len_sq = vx * vx + vy * vy + 1e-6
    t = np.clip(((xx - x0) * vx + (yy - y0) * vy) / len_sq, 0.0, 1.0)
    px = x0 + vx * t
    py = y0 + vy * t
    dist = np.sqrt((xx - px) ** 2 + (yy - py) ** 2)
    rad = r0 * (1.0 - t) + r1 * t
    cov = np.clip(rad - dist + 0.75, 0.0, 1.0)

    c0 = np.asarray(col0, dtype=np.float32)
    c1 = np.asarray(col1, dtype=np.float32)
    col = c0[None, None, :] * (1.0 - t[..., None]) + c1[None, None, :] * t[..., None]

    sub_rgb = canvas_rgb[min_y:max_y + 1, min_x:max_x + 1]
    sub_a = canvas_a[min_y:max_y + 1, min_x:max_x + 1]
    sub_h = canvas_h[min_y:max_y + 1, min_x:max_x + 1]

    mask = cov > 0.01
    sub_rgb[mask] = sub_rgb[mask] * (1.0 - cov[mask, None]) + col[mask] * cov[mask, None]
    sub_a[mask] = np.maximum(sub_a[mask], cov[mask])
    ridge_h = np.clip(1.0 - dist / np.maximum(rad, 0.5), 0.0, 1.0) * height_val
    sub_h[mask] = np.maximum(sub_h[mask], ridge_h[mask])


def build_alpha_foliage_cards():
    size = 512
    rng = np.random.default_rng(777)

    # 1. Foliage_PineBranch (central twig growing bottom->top with dense pine needles)
    rgb = np.zeros((size, size, 3), dtype=np.float32)
    alpha = np.zeros((size, size), dtype=np.float32)
    h = np.zeros((size, size), dtype=np.float32)

    # Lateral twigs + dense pine needles
    twig_specs = [
        (256, 480, 256, 45, 7.5, 2.5),
        (256, 390, 128, 225, 5.0, 1.8),
        (256, 390, 384, 225, 5.0, 1.8),
        (256, 260, 148, 125, 4.5, 1.6),
        (256, 260, 364, 125, 4.5, 1.6),
    ]
    for (sx, sy, ex, ey, r0, r1) in twig_specs:
        # Needles fanning out along each twig
        dx = ex - sx
        dy = ey - sy
        length = float(np.hypot(dx, dy))
        ux, uy = dx / length, dy / length
        nx, ny = -uy, ux
        steps = int(length / 4.0)
        for s in range(steps):
            frac = s / max(1, steps)
            bx = sx + dx * frac + rng.uniform(-2.0, 2.0)
            by = sy + dy * frac + rng.uniform(-2.0, 2.0)
            for side in (-1.0, 1.0):
                ang_spread = rng.uniform(0.32, 0.85) * side
                n_len = rng.uniform(44.0, 82.0) * (1.0 - frac * 0.35)
                vx = ux * np.cos(ang_spread) - uy * np.sin(ang_spread)
                vy = ux * np.sin(ang_spread) + uy * np.cos(ang_spread)
                tip_x = bx + (vx * 0.72 + nx * side * 0.48) * n_len
                tip_y = by + (vy * 0.72 + ny * side * 0.48) * n_len
                dark = (0.06 + rng.uniform(0, 0.04), 0.14 + rng.uniform(0, 0.05), 0.06)
                light = (0.14 + rng.uniform(0, 0.07), 0.30 + rng.uniform(0, 0.09), 0.11)
                draw_segment(rgb, alpha, h, bx, by, tip_x, tip_y, 2.6, 0.5, dark, light, 0.75)

        draw_segment(rgb, alpha, h, sx, sy, ex, ey, r0, r1, (0.24, 0.16, 0.10), (0.34, 0.23, 0.14), 1.0)

    rgba = np.zeros((size, size, 4), dtype=np.uint8)
    rgba[..., :3] = np.clip(rgb * 255.0, 0, 255).astype(np.uint8)
    rgba[..., 3] = np.clip(alpha * 255.0, 0, 255).astype(np.uint8)
    Image.fromarray(rgba, mode="RGBA").save(os.path.join(OUT_DIR, "Foliage_PineBranch_Albedo.png"))
    Image.fromarray(height_to_normal(h, 6.0), mode="RGB").save(os.path.join(OUT_DIR, "Foliage_PineBranch_Normal.png"))

    # 2. Grass_Tuft (wild meadow blades + fern tips rising from bottom v=0 -> top v=1)
    g_rgb = np.zeros((size, size, 3), dtype=np.float32)
    g_alpha = np.zeros((size, size), dtype=np.float32)
    g_h = np.zeros((size, size), dtype=np.float32)

    for i in range(42):
        bx = 256.0 + rng.uniform(-165.0, 165.0)
        by = 508.0
        lean = rng.uniform(-115.0, 115.0) + (bx - 256.0) * 0.32
        height_px = rng.uniform(220.0, 445.0)
        mx = bx + lean * 0.35
        my = by - height_px * 0.55
        tx = bx + lean
        ty = by - height_px

        base_col = (0.10 + rng.uniform(0, 0.04), 0.21 + rng.uniform(0, 0.06), 0.08)
        mid_col = (0.20 + rng.uniform(0, 0.07), 0.36 + rng.uniform(0, 0.08), 0.12)
        tip_col = (0.36 + rng.uniform(0, 0.10), 0.48 + rng.uniform(0, 0.10), 0.17)
        w = rng.uniform(5.5, 10.5)

        draw_segment(g_rgb, g_alpha, g_h, bx, by, mx, my, w, w * 0.65, base_col, mid_col, 0.85)
        draw_segment(g_rgb, g_alpha, g_h, mx, my, tx, ty, w * 0.65, 0.8, mid_col, tip_col, 0.70)

    g_rgba = np.zeros((size, size, 4), dtype=np.uint8)
    g_rgba[..., :3] = np.clip(g_rgb * 255.0, 0, 255).astype(np.uint8)
    g_rgba[..., 3] = np.clip(g_alpha * 255.0, 0, 255).astype(np.uint8)
    Image.fromarray(g_rgba, mode="RGBA").save(os.path.join(OUT_DIR, "Grass_Tuft_Albedo.png"))
    Image.fromarray(height_to_normal(g_h, 5.5), mode="RGB").save(os.path.join(OUT_DIR, "Grass_Tuft_Normal.png"))


def build_all():
    os.makedirs(OUT_DIR, exist_ok=True)

    # Hero Nature Maps at 1024x1024
    S_HI = 1024
    yy_h, xx_h = np.mgrid[0:S_HI, 0:S_HI].astype(np.float32) / S_HI
    zero_h = np.zeros((S_HI, S_HI), dtype=np.float32)

    # 1. Bark_Pine (1024)
    warp = fbm(8, 6, 5, 101, S_HI)
    furrows = ridge_fbm(28, 5, 6, 102, S_HI)
    h = np.clip(furrows * 0.78 + warp * 0.22, 0.0, 1.0)
    lichen = np.clip((fbm(12, 12, 4, 103, S_HI) - 0.58) * 3.5, 0.0, 1.0)
    alb = blend_color(h, (0.12, 0.08, 0.05), (0.34, 0.23, 0.14))
    alb = blend_color(lichen * 0.50, alb, (0.28, 0.34, 0.20))
    save_triplet("Bark_Pine", alb, h, zero_h, 0.08 + h * 0.12, 11.0)

    # 2. Terrain_Sand (1024)
    ripple = np.sin((xx_h * 14.0 + fbm(6, 6, 4, 701, S_HI) * 2.1) * np.pi * 2.0) * 0.5 + 0.5
    grain = fbm(64, 64, 4, 702, S_HI)
    pebbles = np.clip((ridge_fbm(32, 32, 3, 703, S_HI) - 0.72) * 3.0, 0.0, 1.0)
    h = np.clip(ripple * 0.52 + grain * 0.38 + pebbles * 0.10, 0.0, 1.0)
    alb = blend_color(h, (0.54, 0.46, 0.33), (0.74, 0.65, 0.48))
    alb = blend_color(pebbles * 0.4, alb, (0.42, 0.38, 0.32))
    save_triplet("Terrain_Sand", alb, h, zero_h, 0.20 + grain * 0.14, 4.8)

    # 3. Terrain_Grass (1024)
    turf = fbm(24, 24, 6, 801, S_HI)
    soil = fbm(10, 10, 4, 802, S_HI)
    needles_floor = fbm(56, 56, 4, 803, S_HI)
    h = np.clip(turf * 0.55 + soil * 0.25 + needles_floor * 0.20, 0.0, 1.0)
    alb = blend_color(soil, (0.18, 0.14, 0.09), (0.16, 0.28, 0.11))
    alb = blend_color(turf, alb * 0.85, (0.26, 0.39, 0.15))
    alb = blend_color(np.clip((needles_floor - 0.55) * 2.5, 0.0, 0.45), alb, (0.34, 0.27, 0.14))
    save_triplet("Terrain_Grass", alb, h, zero_h, 0.12 + turf * 0.10, 7.5)

    # 4. Terrain_Rock (1024)
    strata = np.sin((yy_h * 10.0 + fbm(8, 8, 5, 901, S_HI) * 2.8) * np.pi * 2.0) * 0.5 + 0.5
    fract = ridge_fbm(14, 14, 6, 902, S_HI)
    h = np.clip(strata * 0.36 + fract * 0.64, 0.0, 1.0)
    alb = blend_color(h, (0.17, 0.18, 0.20), (0.43, 0.43, 0.41))
    moss = np.clip((fbm(10, 10, 4, 903, S_HI) - 0.60) * 3.2, 0.0, 0.45)
    alb = blend_color(moss, alb, (0.19, 0.29, 0.14))
    save_triplet("Terrain_Rock", alb, h, zero_h, 0.18 + fract * 0.22, 11.5)

    # 5. Stone_Flint (1024)
    cracks = 1.0 - ridge_fbm(10, 10, 6, 301, S_HI)
    micro = fbm(36, 36, 4, 302, S_HI)
    h = np.clip(cracks * 0.68 + micro * 0.32, 0.0, 1.0)
    alb = blend_color(h, (0.15, 0.16, 0.19), (0.39, 0.41, 0.45))
    save_triplet("Stone_Flint", alb, h, zero_h, 0.20 + (1.0 - cracks) * 0.25, 10.0)

    # 6. Skin_Boar (1024)
    bristle = fbm(64, 16, 5, 1401, S_HI)
    hide = fbm(12, 12, 4, 1402, S_HI)
    h = np.clip(bristle * 0.68 + hide * 0.32, 0.0, 1.0)
    alb = blend_color(h, (0.13, 0.08, 0.06), (0.32, 0.20, 0.13))
    save_triplet("Skin_Boar", alb, h, zero_h, 0.14 + bristle * 0.10, 8.2)

    # 7. Skin_Stalker (1024)
    sinew = ridge_fbm(16, 28, 6, 1501, S_HI)
    h = np.clip(sinew, 0.0, 1.0)
    alb = blend_color(h, (0.04, 0.04, 0.06), (0.14, 0.12, 0.18))
    save_triplet("Skin_Stalker", alb, h, zero_h, 0.45 + h * 0.24, 9.0)

    # Item & Prop Maps at 512x512
    S = 512
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32) / S
    zero = np.zeros((S, S), dtype=np.float32)

    # 8. Wood_Timber
    grain_x = fbm(28, 3, 5, 201, S)
    rings = np.sin((xx * 18.0 + fbm(4, 4, 3, 202, S) * 3.2) * np.pi * 2.0) * 0.5 + 0.5
    plank_seam = np.exp(-np.abs(np.sin(xx * np.pi * 4.0)) * 28.0)
    h = np.clip(grain_x * 0.55 + rings * 0.35 - plank_seam * 0.45, 0.0, 1.0)
    alb = blend_color(h, (0.31, 0.20, 0.11), (0.56, 0.39, 0.23))
    alb *= (1.0 - plank_seam[..., None] * 0.45)
    save_triplet("Wood_Timber", alb, h, zero, 0.18 + rings * 0.15, 5.2)

    # 9. Iron_Forged
    brush = fbm(40, 6, 4, 401, S)
    hammer = ridge_fbm(10, 10, 3, 402, S)
    h = np.clip(brush * 0.55 + hammer * 0.45, 0.0, 1.0)
    alb = blend_color(h, (0.32, 0.35, 0.39), (0.64, 0.67, 0.72))
    met = np.full((S, S), 0.90, dtype=np.float32) - (1.0 - h) * 0.12
    save_triplet("Iron_Forged", alb, h, met, 0.48 + h * 0.30, 4.5)

    # 10. Iron_Ore
    rock = fbm(10, 10, 5, 501, S)
    vein = np.clip((ridge_fbm(6, 6, 4, 502, S) - 0.56) * 3.8, 0.0, 1.0)
    h = np.clip(rock * 0.72 + vein * 0.28, 0.0, 1.0)
    alb = blend_color(rock, (0.19, 0.20, 0.22), (0.36, 0.35, 0.37))
    alb = blend_color(vein, alb, (0.72, 0.50, 0.33))
    save_triplet("Iron_Ore", alb, h, vein * 0.88, 0.20 + vein * 0.52, 8.5)

    # 11. Foliage_Pine
    needles = fbm(36, 36, 5, 601, S)
    clumps = fbm(10, 10, 4, 602, S)
    h = np.clip(needles * 0.65 + clumps * 0.35, 0.0, 1.0)
    alb = blend_color(h, (0.07, 0.16, 0.08), (0.20, 0.36, 0.16))
    save_triplet("Foliage_Pine", alb, h, zero, 0.15 + h * 0.14, 7.5)

    # 12. Leather_Fabric
    weave = (np.sin(xx * 96.0 * np.pi) * np.sin(yy * 96.0 * np.pi)) * 0.5 + 0.5
    creases = fbm(12, 12, 4, 1001, S)
    h = np.clip(creases * 0.72 + weave * 0.28, 0.0, 1.0)
    alb = blend_color(h, (0.26, 0.16, 0.10), (0.45, 0.29, 0.18))
    save_triplet("Leather_Fabric", alb, h, zero, 0.22 + creases * 0.18, 5.5)

    # 13-15. Meat Raw/Cooked/Burnt
    muscle = fbm(14, 14, 5, 1101, S)
    marbling = np.clip((ridge_fbm(10, 10, 4, 1102, S) - 0.62) * 3.6, 0.0, 1.0)
    h = np.clip(muscle * 0.65 + marbling * 0.35, 0.0, 1.0)
    alb = blend_color(muscle, (0.42, 0.07, 0.08), (0.68, 0.16, 0.16))
    alb = blend_color(marbling, alb, (0.90, 0.80, 0.74))
    save_triplet("Meat_Raw", alb, h, zero, 0.52 + marbling * 0.18, 5.0)

    sear = fbm(16, 16, 5, 1201, S)
    grill = np.clip(np.sin((xx * 6.0 + yy * 6.0) * np.pi * 2.0) * 0.5 + 0.5, 0.0, 1.0)
    h = np.clip(sear * 0.75 + grill * 0.25, 0.0, 1.0)
    alb = blend_color(sear, (0.30, 0.14, 0.06), (0.58, 0.31, 0.15))
    alb *= (0.70 + 0.30 * grill[..., None])
    save_triplet("Meat_Cooked", alb, h, zero, 0.42 + sear * 0.16, 5.5)

    char = ridge_fbm(18, 18, 5, 1301, S)
    alb = blend_color(char, (0.05, 0.05, 0.05), (0.17, 0.14, 0.12))
    save_triplet("Meat_Burnt", alb, char, zero, 0.08 + char * 0.08, 7.5)

    # 16. Skin_Human
    pores = fbm(42, 42, 3, 1601, S)
    tone = fbm(8, 8, 3, 1602, S)
    h = np.clip(pores * 0.55 + tone * 0.45, 0.0, 1.0)
    alb = blend_color(h, (0.58, 0.41, 0.32), (0.76, 0.57, 0.46))
    save_triplet("Skin_Human", alb, h, zero, 0.28 + pores * 0.08, 2.2)

    # 17. Crystal_Conduit
    facets = ridge_fbm(8, 8, 4, 1701, S)
    alb = blend_color(facets, (0.08, 0.46, 0.48), (0.34, 0.88, 0.84))
    save_triplet("Crystal_Conduit", alb, facets, np.full((S, S), 0.18, dtype=np.float32), 0.78 + facets * 0.18, 6.5)

    # 18. Berry_Organic
    skin = fbm(24, 24, 4, 1801, S)
    alb = blend_color(skin, (0.38, 0.08, 0.18), (0.68, 0.16, 0.28))
    save_triplet("Berry_Organic", alb, skin, zero, 0.42 + skin * 0.22, 3.8)

    # 19-20. Alpha-cutout Foliage & Grass Cards
    build_alpha_foliage_cards()
    print(f"Generated 18 PBR sets (1024px nature) + 2 alpha-cutout foliage/grass cards in {OUT_DIR}")


if __name__ == "__main__":
    build_all()
