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


def tileable_voronoi(grid_x: int, grid_y: int, seed: int, size: int, jitter: float = 0.88):
    """Fast vectorized tileable Worley/Voronoi returning (f1, f2_minus_f1, cell_id_norm)."""
    rng = np.random.default_rng(seed)
    pts_x = (1.0 - jitter) * 0.5 + rng.random((grid_y, grid_x), dtype=np.float32) * jitter
    pts_y = (1.0 - jitter) * 0.5 + rng.random((grid_y, grid_x), dtype=np.float32) * jitter
    cell_val = rng.random((grid_y, grid_x), dtype=np.float32)

    yc = (np.arange(size, dtype=np.float32) / size) * grid_y
    xc = (np.arange(size, dtype=np.float32) / size) * grid_x

    iy = np.floor(yc).astype(np.int32) % grid_y
    ix = np.floor(xc).astype(np.int32) % grid_x
    fy = (yc - np.floor(yc))[:, None]
    fx = (xc - np.floor(xc))[None, :]

    d1 = np.full((size, size), 99.0, dtype=np.float32)
    d2 = np.full((size, size), 99.0, dtype=np.float32)
    cid = np.zeros((size, size), dtype=np.float32)

    for dy in (-1, 0, 1):
        ny = (iy + dy) % grid_y
        for dx in (-1, 0, 1):
            nx = (ix + dx) % grid_x
            px = pts_x[np.ix_(ny, nx)] + dx
            py = pts_y[np.ix_(ny, nx)] + dy
            dist = np.sqrt((px - fx) ** 2 + (py - fy) ** 2)
            closer1 = dist < d1
            d2 = np.where(closer1, d1, np.minimum(d2, dist))
            d1 = np.where(closer1, dist, d1)
            cid = np.where(closer1, cell_val[np.ix_(ny, nx)], cid)

    return np.clip(d1, 0.0, 1.4), np.clip(d2 - d1, 0.0, 1.4), cid


def compute_cavity_ao(height: np.ndarray, strength: float = 2.2) -> np.ndarray:
    """Computes seamless multi-radius cavity ambient occlusion from heightfield."""
    acc = np.zeros_like(height)
    weights = ((2, 0.35), (5, 0.35), (11, 0.30))
    for r, w in weights:
        local_avg = (
            np.roll(height, r, axis=0) + np.roll(height, -r, axis=0) +
            np.roll(height, r, axis=1) + np.roll(height, -r, axis=1) +
            np.roll(np.roll(height, r, axis=0), r, axis=1) +
            np.roll(np.roll(height, -r, axis=0), -r, axis=1) +
            np.roll(np.roll(height, r, axis=0), -r, axis=1) +
            np.roll(np.roll(height, -r, axis=0), r, axis=1)
        ) * 0.125
        acc += np.maximum(0.0, local_avg - height) * w
    return np.clip(1.0 - acc * strength, 0.28, 1.0)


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


def save_triplet(name: str, albedo_f: np.ndarray, height_f: np.ndarray, metallic_f: np.ndarray, smoothness_f: np.ndarray, normal_strength: float, ao_strength: float = 2.0):
    """Packs R=Metallic, G=CavityAO, B=Height, A=Smoothness for URP Lit & PBRTerrain."""
    size = height_f.shape[0]
    ao = compute_cavity_ao(height_f, ao_strength)
    baked_albedo = albedo_f * (0.45 + 0.55 * ao[..., None])

    albedo_u8 = np.clip(baked_albedo * 255.0, 0, 255).astype(np.uint8)
    normal_u8 = height_to_normal(height_f, normal_strength)

    mask = np.zeros((size, size, 4), dtype=np.uint8)
    mask[..., 0] = np.clip(metallic_f * 255.0, 0, 255).astype(np.uint8)
    mask[..., 1] = np.clip(ao * 255.0, 0, 255).astype(np.uint8)
    mask[..., 2] = np.clip(height_f * 255.0, 0, 255).astype(np.uint8)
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
    size = 1024
    rng = np.random.default_rng(777)

    # 1. Foliage_PineBranch (1024px)
    rgb = np.zeros((size, size, 3), dtype=np.float32)
    alpha = np.zeros((size, size), dtype=np.float32)
    h = np.zeros((size, size), dtype=np.float32)

    twig_specs = [
        (512, 980, 512, 68, 13.0, 4.0),
        (512, 810, 220, 460, 9.0, 3.0),
        (512, 810, 804, 460, 9.0, 3.0),
        (512, 560, 248, 260, 8.0, 2.8),
        (512, 560, 776, 260, 8.0, 2.8),
        (512, 320, 340, 120, 6.0, 2.2),
        (512, 320, 684, 120, 6.0, 2.2),
    ]
    for (sx, sy, ex, ey, r0, r1) in twig_specs:
        dx = ex - sx
        dy = ey - sy
        length = float(np.hypot(dx, dy))
        ux, uy = dx / length, dy / length
        nx, ny = -uy, ux
        steps = int(length / 5.5)
        for s in range(steps):
            frac = s / max(1, steps)
            bx = sx + dx * frac + rng.uniform(-3.5, 3.5)
            by = sy + dy * frac + rng.uniform(-3.5, 3.5)
            for side in (-1.0, 1.0):
                ang_spread = rng.uniform(0.28, 0.88) * side
                n_len = rng.uniform(86.0, 162.0) * (1.0 - frac * 0.32)
                vx = ux * np.cos(ang_spread) - uy * np.sin(ang_spread)
                vy = ux * np.sin(ang_spread) + uy * np.cos(ang_spread)
                tip_x = bx + (vx * 0.72 + nx * side * 0.48) * n_len
                tip_y = by + (vy * 0.72 + ny * side * 0.48) * n_len
                dark = (0.05 + rng.uniform(0, 0.03), 0.12 + rng.uniform(0, 0.04), 0.05)
                light = (0.14 + rng.uniform(0, 0.06), 0.28 + rng.uniform(0, 0.09), 0.09)
                draw_segment(rgb, alpha, h, bx, by, tip_x, tip_y, 4.4, 0.8, dark, light, 0.78)

        draw_segment(rgb, alpha, h, sx, sy, ex, ey, r0, r1, (0.22, 0.14, 0.09), (0.32, 0.22, 0.13), 1.0)

    rgba = np.zeros((size, size, 4), dtype=np.uint8)
    rgba[..., :3] = np.clip(rgb * 255.0, 0, 255).astype(np.uint8)
    rgba[..., 3] = np.clip(alpha * 255.0, 0, 255).astype(np.uint8)
    Image.fromarray(rgba, mode="RGBA").save(os.path.join(OUT_DIR, "Foliage_PineBranch_Albedo.png"))
    Image.fromarray(height_to_normal(h, 6.5), mode="RGB").save(os.path.join(OUT_DIR, "Foliage_PineBranch_Normal.png"))

    # 2. Grass_Tuft (1024px - 76 lush blades + golden straw accents)
    g_rgb = np.zeros((size, size, 3), dtype=np.float32)
    g_alpha = np.zeros((size, size), dtype=np.float32)
    g_h = np.zeros((size, size), dtype=np.float32)

    for i in range(76):
        bx = 512.0 + rng.uniform(-345.0, 345.0)
        by = 1016.0
        lean = rng.uniform(-220.0, 220.0) + (bx - 512.0) * 0.34
        height_px = rng.uniform(420.0, 910.0)
        mx = bx + lean * 0.38
        my = by - height_px * 0.55
        tx = bx + lean
        ty = by - height_px

        is_golden = (i % 7 == 0)
        if is_golden:
            base_col = (0.14, 0.18, 0.07)
            mid_col = (0.34, 0.33, 0.13)
            tip_col = (0.48, 0.42, 0.17)
        else:
            base_col = (0.08 + rng.uniform(0, 0.03), 0.18 + rng.uniform(0, 0.05), 0.06)
            mid_col = (0.18 + rng.uniform(0, 0.06), 0.34 + rng.uniform(0, 0.07), 0.10)
            tip_col = (0.32 + rng.uniform(0, 0.08), 0.46 + rng.uniform(0, 0.09), 0.15)
        w = rng.uniform(8.0, 16.5)

        draw_segment(g_rgb, g_alpha, g_h, bx, by, mx, my, w, w * 0.62, base_col, mid_col, 0.85)
        draw_segment(g_rgb, g_alpha, g_h, mx, my, tx, ty, w * 0.62, 1.2, mid_col, tip_col, 0.70)

    g_rgba = np.zeros((size, size, 4), dtype=np.uint8)
    g_rgba[..., :3] = np.clip(g_rgb * 255.0, 0, 255).astype(np.uint8)
    g_rgba[..., 3] = np.clip(g_alpha * 255.0, 0, 255).astype(np.uint8)
    Image.fromarray(g_rgba, mode="RGBA").save(os.path.join(OUT_DIR, "Grass_Tuft_Albedo.png"))
    Image.fromarray(height_to_normal(g_h, 5.5), mode="RGB").save(os.path.join(OUT_DIR, "Grass_Tuft_Normal.png"))

    # 3. Foliage_Fern (1024px - arched woodland sword-fern frond)
    f_rgb = np.zeros((size, size, 3), dtype=np.float32)
    f_alpha = np.zeros((size, size), dtype=np.float32)
    f_h = np.zeros((size, size), dtype=np.float32)

    stem_pts = 30
    for s in range(stem_pts):
        frac = s / float(stem_pts - 1)
        sx = 512.0 + np.sin(frac * 1.4) * 28.0
        sy = 995.0 - frac * 910.0
        pinna_len = np.sin(np.power(frac, 0.65) * np.pi) * 370.0 + 26.0 * (1.0 - frac)
        for side in (-1.0, 1.0):
            ex = sx + side * pinna_len
            ey = sy - 38.0 - frac * 42.0
            mx = (sx + ex) * 0.5
            my = (sy + ey) * 0.5 - 12.0
            dark = (0.07, 0.18, 0.06)
            mid = (0.17 + rng.uniform(0, 0.04), 0.34 + rng.uniform(0, 0.06), 0.10)
            tip = (0.28 + rng.uniform(0, 0.06), 0.44 + rng.uniform(0, 0.07), 0.13)
            r = 14.0 * (1.0 - frac * 0.55)
            draw_segment(f_rgb, f_alpha, f_h, sx, sy, mx, my, r, r * 0.72, dark, mid, 0.80)
            draw_segment(f_rgb, f_alpha, f_h, mx, my, ex, ey, r * 0.72, 1.5, mid, tip, 0.65)

    draw_segment(f_rgb, f_alpha, f_h, 512.0, 1012.0, 538.0, 82.0, 12.0, 2.5, (0.16, 0.22, 0.09), (0.22, 0.34, 0.12), 1.0)
    f_rgba = np.zeros((size, size, 4), dtype=np.uint8)
    f_rgba[..., :3] = np.clip(f_rgb * 255.0, 0, 255).astype(np.uint8)
    f_rgba[..., 3] = np.clip(f_alpha * 255.0, 0, 255).astype(np.uint8)
    Image.fromarray(f_rgba, mode="RGBA").save(os.path.join(OUT_DIR, "Foliage_Fern_Albedo.png"))
    Image.fromarray(height_to_normal(f_h, 6.0), mode="RGB").save(os.path.join(OUT_DIR, "Foliage_Fern_Normal.png"))

    # 4. Foliage_BushLeaves (1024px - broadleaf berry shrub branches)
    b_rgb = np.zeros((size, size, 3), dtype=np.float32)
    b_alpha = np.zeros((size, size), dtype=np.float32)
    b_h = np.zeros((size, size), dtype=np.float32)

    bush_twigs = [
        (512, 990, 512, 120, 11.0, 3.0),
        (512, 820, 210, 440, 8.0, 2.5),
        (512, 820, 814, 440, 8.0, 2.5),
        (512, 540, 240, 240, 7.0, 2.2),
        (512, 540, 784, 240, 7.0, 2.2),
    ]
    for (sx, sy, ex, ey, r0, r1) in bush_twigs:
        dx, dy = ex - sx, ey - sy
        steps = 16
        for s in range(1, steps):
            frac = s / float(steps)
            bx = sx + dx * frac + rng.uniform(-6, 6)
            by = sy + dy * frac + rng.uniform(-6, 6)
            for side in (-1.0, 1.0):
                ang = rng.uniform(0.35, 1.15) * side + np.arctan2(dy, dx)
                llen = rng.uniform(68.0, 118.0) * (1.0 - frac * 0.25)
                lx = bx + np.cos(ang) * llen
                ly = by + np.sin(ang) * llen
                lw = llen * 0.34
                c0 = (0.09, 0.21 + rng.uniform(0, 0.05), 0.07)
                c1 = (0.20 + rng.uniform(0, 0.06), 0.39 + rng.uniform(0, 0.08), 0.12)
                draw_segment(b_rgb, b_alpha, b_h, bx, by, (bx + lx) * 0.5, (by + ly) * 0.5, lw * 0.55, lw, c0, c1, 0.80)
                draw_segment(b_rgb, b_alpha, b_h, (bx + lx) * 0.5, (by + ly) * 0.5, lx, ly, lw, 2.0, c1, (c1[0] * 1.12, c1[1] * 1.12, c1[2]), 0.72)
        draw_segment(b_rgb, b_alpha, b_h, sx, sy, ex, ey, r0, r1, (0.24, 0.17, 0.11), (0.32, 0.23, 0.15), 1.0)

    b_rgba = np.zeros((size, size, 4), dtype=np.uint8)
    b_rgba[..., :3] = np.clip(b_rgb * 255.0, 0, 255).astype(np.uint8)
    b_rgba[..., 3] = np.clip(b_alpha * 255.0, 0, 255).astype(np.uint8)
    Image.fromarray(b_rgba, mode="RGBA").save(os.path.join(OUT_DIR, "Foliage_BushLeaves_Albedo.png"))
    Image.fromarray(height_to_normal(b_h, 6.2), mode="RGB").save(os.path.join(OUT_DIR, "Foliage_BushLeaves_Normal.png"))


def build_soft_vfx_textures():
    S = 256
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32) / S
    cx = xx - 0.5
    cy = yy - 0.5
    dist = np.sqrt(cx * cx + cy * cy) * 2.0

    # 1. FX_SmokePuff.png (billowing soft puff with circular falloff)
    wisp = fbm(5, 5, 4, 2101, S)
    radial = np.clip(1.0 - dist, 0.0, 1.0)
    smoke_a = np.clip((radial ** 1.45) * (0.55 + wisp * 0.75), 0.0, 1.0)
    smoke_rgb = np.clip(0.75 + wisp * 0.25, 0.0, 1.0)[..., None] * np.ones((1, 1, 3), dtype=np.float32)
    smoke_rgba = np.zeros((S, S, 4), dtype=np.uint8)
    smoke_rgba[..., :3] = np.clip(smoke_rgb * 255.0, 0, 255).astype(np.uint8)
    smoke_rgba[..., 3] = np.clip(smoke_a * 255.0, 0, 255).astype(np.uint8)
    Image.fromarray(smoke_rgba, mode="RGBA").save(os.path.join(OUT_DIR, "FX_SmokePuff.png"))

    # 2. FX_FlameSoft.png (soft wispy teardrop flame tongue)
    flame_wisp = fbm(4, 6, 4, 2201, S)
    tx = cx * (1.0 + (0.5 - yy) * 0.9)
    ty = (yy - 0.56) * 0.88
    fdist = np.sqrt(tx * tx + ty * ty) * 2.2
    flame_mask = np.clip(1.0 - fdist + (flame_wisp - 0.5) * 0.35, 0.0, 1.0) ** 1.6
    flame_col = blend_color(flame_mask, (1.0, 0.36, 0.05), (1.0, 0.96, 0.76))
    flame_rgba = np.zeros((S, S, 4), dtype=np.uint8)
    flame_rgba[..., :3] = np.clip(flame_col * 255.0, 0, 255).astype(np.uint8)
    flame_rgba[..., 3] = np.clip(flame_mask * 255.0, 0, 255).astype(np.uint8)
    Image.fromarray(flame_rgba, mode="RGBA").save(os.path.join(OUT_DIR, "FX_FlameSoft.png"))

    # 3. FX_SparkEmber.png (crisp glowing core + soft halo)
    core = np.exp(-(dist * dist) * 14.0)
    halo = np.clip(1.0 - dist, 0.0, 1.0) ** 2.6 * 0.65
    spark_a = np.clip(core + halo, 0.0, 1.0)
    spark_col = blend_color(core, (1.0, 0.55, 0.16), (1.0, 0.98, 0.92))
    spark_rgba = np.zeros((S, S, 4), dtype=np.uint8)
    spark_rgba[..., :3] = np.clip(spark_col * 255.0, 0, 255).astype(np.uint8)
    spark_rgba[..., 3] = np.clip(spark_a * 255.0, 0, 255).astype(np.uint8)
    Image.fromarray(spark_rgba, mode="RGBA").save(os.path.join(OUT_DIR, "FX_SparkEmber.png"))


def build_all():
    os.makedirs(OUT_DIR, exist_ok=True)

    # Hero Nature & Prop Maps at 1024x1024
    S_HI = 1024
    yy_h, xx_h = np.mgrid[0:S_HI, 0:S_HI].astype(np.float32) / S_HI
    zero_h = np.zeros((S_HI, S_HI), dtype=np.float32)

    # 1. Bark_Pine (1024 - Voronoi bark plates + vertical fissures + moss)
    _, edge_bark, cell_bark = tileable_voronoi(18, 7, 104, S_HI, jitter=0.82)
    plate_shape = np.clip(edge_bark * 2.4, 0.0, 1.0)
    furrows = ridge_fbm(28, 6, 5, 102, S_HI)
    h = np.clip(plate_shape * 0.56 + furrows * 0.34 + cell_bark * 0.10, 0.0, 1.0)
    lichen = np.clip((fbm(10, 10, 4, 103, S_HI) - 0.58) * 3.4, 0.0, 1.0)
    alb = blend_color(h, (0.11, 0.07, 0.05), (0.35, 0.24, 0.15))
    alb = blend_color(lichen * 0.45, alb, (0.24, 0.31, 0.17))
    save_triplet("Bark_Pine", alb, h, zero_h, 0.04 + h * 0.10, 13.0, 2.6)

    # 2. Terrain_Sand (1024 - cool grey-beige coastal ripples + fine quartz grain + pebbles)
    ripple = np.sin((xx_h * 13.0 + fbm(6, 6, 4, 701, S_HI) * 2.2) * np.pi * 2.0) * 0.5 + 0.5
    grain = fbm(72, 72, 4, 702, S_HI)
    _, peb_edge, peb_id = tileable_voronoi(26, 26, 704, S_HI, jitter=0.9)
    pebbles = np.clip((0.18 - peb_edge) * 5.0, 0.0, 1.0) * (peb_id > 0.78)
    h = np.clip(ripple * 0.46 + grain * 0.38 + pebbles * 0.16, 0.0, 1.0)
    alb = blend_color(h, (0.48, 0.43, 0.34), (0.64, 0.59, 0.48))
    alb = blend_color(pebbles * 0.75, alb, (0.36, 0.34, 0.32))
    save_triplet("Terrain_Sand", alb, h, zero_h, 0.05 + grain * 0.06 + pebbles * 0.05, 6.2, 2.0)

    # 3. Terrain_Grass (1024 - muted Pacific Northwest olive-moss turf + loam)
    turf = fbm(24, 24, 6, 801, S_HI)
    soil = fbm(10, 10, 4, 802, S_HI)
    micro_blade = fbm(84, 84, 3, 803, S_HI)
    h = np.clip(turf * 0.50 + soil * 0.25 + micro_blade * 0.25, 0.0, 1.0)
    alb = blend_color(soil, (0.14, 0.12, 0.08), (0.14, 0.21, 0.09))
    alb = blend_color(turf, alb * 0.92, (0.20, 0.28, 0.12))
    alb = blend_color(np.clip((micro_blade - 0.52) * 2.4, 0.0, 0.42), alb, (0.25, 0.27, 0.13))
    save_triplet("Terrain_Grass", alb, h, zero_h, 0.06 + micro_blade * 0.07, 9.0, 2.3)

    # 4. Terrain_ForestFloor (1024 - cool pine-needle umber matching Bark_Pine & Foliage_Pine)
    humus = fbm(12, 12, 5, 851, S_HI)
    needles_l = fbm(68, 28, 4, 852, S_HI)
    needles_r = fbm(28, 68, 4, 853, S_HI)
    twigs = np.clip((ridge_fbm(18, 18, 3, 854, S_HI) - 0.65) * 3.0, 0.0, 1.0)
    h = np.clip(humus * 0.48 + (needles_l + needles_r) * 0.20 + twigs * 0.12, 0.0, 1.0)
    alb = blend_color(humus, (0.10, 0.08, 0.06), (0.19, 0.15, 0.10))
    alb = blend_color(np.clip((needles_l * 0.5 + needles_r * 0.5 - 0.42) * 2.2, 0.0, 0.72), alb, (0.24, 0.19, 0.11))
    moss_patch = np.clip((fbm(8, 8, 4, 855, S_HI) - 0.56) * 3.2, 0.0, 0.65)
    alb = blend_color(moss_patch, alb, (0.14, 0.21, 0.10))
    save_triplet("Terrain_ForestFloor", alb, h, zero_h, 0.06 + humus * 0.08, 9.6, 2.5)

    # 5. Terrain_Rock (1024 - slate-grey Pacific Northwest coastal granite matching Stone_Flint)
    _, rock_edge, rock_cell = tileable_voronoi(10, 10, 904, S_HI, jitter=0.92)
    strata = np.sin((yy_h * 11.0 + fbm(8, 8, 4, 901, S_HI) * 2.5) * np.pi * 2.0) * 0.5 + 0.5
    fract = ridge_fbm(18, 18, 5, 902, S_HI)
    vor_block = np.clip(rock_edge * 2.2, 0.0, 1.0) * (0.75 + rock_cell * 0.25)
    h = np.clip(vor_block * 0.48 + fract * 0.34 + strata * 0.18, 0.0, 1.0)
    alb = blend_color(h, (0.16, 0.17, 0.19), (0.37, 0.39, 0.42))
    moss = np.clip((fbm(10, 10, 4, 903, S_HI) - 0.58) * 3.0, 0.0, 0.52)
    alb = blend_color(moss, alb, (0.15, 0.23, 0.11))
    save_triplet("Terrain_Rock", alb, h, zero_h, 0.08 + vor_block * 0.10, 13.5, 2.8)

    # 6. Stone_Flint (1024)
    _, flint_edge, _ = tileable_voronoi(12, 12, 303, S_HI, jitter=0.88)
    cracks = 1.0 - ridge_fbm(12, 12, 5, 301, S_HI)
    micro = fbm(40, 40, 4, 302, S_HI)
    h = np.clip(np.clip(flint_edge * 2.1, 0.0, 1.0) * 0.45 + cracks * 0.35 + micro * 0.20, 0.0, 1.0)
    alb = blend_color(h, (0.14, 0.15, 0.18), (0.39, 0.41, 0.45))
    save_triplet("Stone_Flint", alb, h, zero_h, 0.10 + (1.0 - cracks) * 0.18, 11.5, 2.5)

    # 7. Wood_Timber (1024)
    grain_x = fbm(34, 4, 5, 201, S_HI)
    rings = np.sin((xx_h * 18.0 + fbm(5, 5, 3, 202, S_HI) * 3.2) * np.pi * 2.0) * 0.5 + 0.5
    plank_seam = np.exp(-np.abs(np.sin(xx_h * np.pi * 4.0)) * 34.0)
    h = np.clip(grain_x * 0.55 + rings * 0.35 - plank_seam * 0.50, 0.0, 1.0)
    alb = blend_color(h, (0.29, 0.19, 0.10), (0.55, 0.38, 0.22))
    alb *= (1.0 - plank_seam[..., None] * 0.48)
    save_triplet("Wood_Timber", alb, h, zero_h, 0.10 + rings * 0.14, 6.8, 2.4)

    # 8. Water_Normal (1024 - seamless capillary ripple & swell normal map)
    w_a = fbm(12, 18, 5, 1901, S_HI)
    w_b = fbm(24, 14, 5, 1902, S_HI)
    w_fine = fbm(56, 56, 4, 1903, S_HI)
    w_h = np.clip(w_a * 0.45 + w_b * 0.35 + w_fine * 0.20, 0.0, 1.0)
    Image.fromarray(height_to_normal(w_h, 9.5), mode="RGB").save(os.path.join(OUT_DIR, "Water_Normal.png"))

    # 9. Skin_Boar (1024)
    bristle = fbm(68, 18, 5, 1401, S_HI)
    hide = fbm(12, 12, 4, 1402, S_HI)
    h = np.clip(bristle * 0.68 + hide * 0.32, 0.0, 1.0)
    alb = blend_color(h, (0.12, 0.08, 0.06), (0.31, 0.19, 0.12))
    save_triplet("Skin_Boar", alb, h, zero_h, 0.08 + bristle * 0.10, 8.8, 2.0)

    # 10. Skin_Stalker (1024)
    sinew = ridge_fbm(18, 32, 6, 1501, S_HI)
    h = np.clip(sinew, 0.0, 1.0)
    alb = blend_color(h, (0.04, 0.04, 0.06), (0.14, 0.12, 0.18))
    save_triplet("Skin_Stalker", alb, h, zero_h, 0.48 + h * 0.26, 9.5, 2.2)

    # Item & Prop Maps at 512x512
    S = 512
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32) / S
    zero = np.zeros((S, S), dtype=np.float32)

    # 11. Iron_Forged
    brush = fbm(40, 6, 4, 401, S)
    hammer = ridge_fbm(10, 10, 3, 402, S)
    h = np.clip(brush * 0.55 + hammer * 0.45, 0.0, 1.0)
    alb = blend_color(h, (0.32, 0.35, 0.39), (0.64, 0.67, 0.72))
    met = np.full((S, S), 0.90, dtype=np.float32) - (1.0 - h) * 0.12
    save_triplet("Iron_Forged", alb, h, met, 0.48 + h * 0.30, 4.5, 1.4)

    # 12. Iron_Ore
    rock = fbm(10, 10, 5, 501, S)
    vein = np.clip((ridge_fbm(6, 6, 4, 502, S) - 0.56) * 3.8, 0.0, 1.0)
    h = np.clip(rock * 0.72 + vein * 0.28, 0.0, 1.0)
    alb = blend_color(rock, (0.19, 0.20, 0.22), (0.36, 0.35, 0.37))
    alb = blend_color(vein, alb, (0.72, 0.50, 0.33))
    save_triplet("Iron_Ore", alb, h, vein * 0.88, 0.20 + vein * 0.52, 8.5, 1.8)

    # 13. Foliage_Pine
    needles = fbm(36, 36, 5, 601, S)
    clumps = fbm(10, 10, 4, 602, S)
    h = np.clip(needles * 0.65 + clumps * 0.35, 0.0, 1.0)
    alb = blend_color(h, (0.07, 0.16, 0.08), (0.20, 0.36, 0.16))
    save_triplet("Foliage_Pine", alb, h, zero, 0.08 + h * 0.12, 7.8, 2.0)

    # 14. Leather_Fabric
    weave = (np.sin(xx * 96.0 * np.pi) * np.sin(yy * 96.0 * np.pi)) * 0.5 + 0.5
    creases = fbm(12, 12, 4, 1001, S)
    h = np.clip(creases * 0.72 + weave * 0.28, 0.0, 1.0)
    alb = blend_color(h, (0.26, 0.16, 0.10), (0.45, 0.29, 0.18))
    save_triplet("Leather_Fabric", alb, h, zero, 0.12 + creases * 0.14, 6.0, 1.9)

    # 15-17. Meat Raw/Cooked/Burnt
    muscle = fbm(14, 14, 5, 1101, S)
    marbling = np.clip((ridge_fbm(10, 10, 4, 1102, S) - 0.62) * 3.6, 0.0, 1.0)
    h = np.clip(muscle * 0.65 + marbling * 0.35, 0.0, 1.0)
    alb = blend_color(muscle, (0.42, 0.07, 0.08), (0.68, 0.16, 0.16))
    alb = blend_color(marbling, alb, (0.90, 0.80, 0.74))
    save_triplet("Meat_Raw", alb, h, zero, 0.52 + marbling * 0.18, 5.0, 1.4)

    sear = fbm(16, 16, 5, 1201, S)
    grill = np.clip(np.sin((xx * 6.0 + yy * 6.0) * np.pi * 2.0) * 0.5 + 0.5, 0.0, 1.0)
    h = np.clip(sear * 0.75 + grill * 0.25, 0.0, 1.0)
    alb = blend_color(sear, (0.30, 0.14, 0.06), (0.58, 0.31, 0.15))
    alb *= (0.70 + 0.30 * grill[..., None])
    save_triplet("Meat_Cooked", alb, h, zero, 0.42 + sear * 0.16, 5.5, 1.6)

    char = ridge_fbm(18, 18, 5, 1301, S)
    alb = blend_color(char, (0.05, 0.05, 0.05), (0.17, 0.14, 0.12))
    save_triplet("Meat_Burnt", alb, char, zero, 0.04 + char * 0.06, 7.8, 2.2)

    # 18. Skin_Human (neutral bright pore texture so 8 skin tints render accurately in FP/3P/Studio)
    pores = fbm(46, 46, 3, 1601, S)
    tone = fbm(8, 8, 3, 1602, S)
    h = np.clip(pores * 0.55 + tone * 0.45, 0.0, 1.0)
    alb = blend_color(h, (0.83, 0.79, 0.77), (0.94, 0.91, 0.89))
    save_triplet("Skin_Human", alb, h, zero, 0.16 + pores * 0.08, 2.6, 1.1)

    # 19. Crystal_Conduit
    facets = ridge_fbm(8, 8, 4, 1701, S)
    alb = blend_color(facets, (0.08, 0.46, 0.48), (0.34, 0.88, 0.84))
    save_triplet("Crystal_Conduit", alb, facets, np.full((S, S), 0.18, dtype=np.float32), 0.78 + facets * 0.18, 6.5, 1.2)

    # 20. Berry_Organic
    skin = fbm(24, 24, 4, 1801, S)
    alb = blend_color(skin, (0.38, 0.08, 0.18), (0.68, 0.16, 0.28))
    save_triplet("Berry_Organic", alb, skin, zero, 0.42 + skin * 0.22, 3.8, 1.2)

    # 21. Soil_Wet (512 - rich damp tilled garden soil with moisture sheen)
    furrow = np.sin((xx * 6.0 + fbm(6, 6, 3, 2001, S) * 0.4) * np.pi * 2.0) * 0.5 + 0.5
    clod = fbm(22, 22, 5, 2002, S)
    micro_soil = fbm(54, 54, 3, 2003, S)
    h_soil = np.clip(furrow * 0.38 + clod * 0.44 + micro_soil * 0.18, 0.0, 1.0)
    alb_soil = blend_color(h_soil, (0.07, 0.045, 0.03), (0.16, 0.10, 0.06))
    save_triplet("Soil_Wet", alb_soil, h_soil, zero, 0.58 + (1.0 - furrow) * 0.24, 9.0, 2.4)

    # 22. Fish_Scale (512 - iridescent wet silver-teal overlapping fish scales)
    _, sc_edge, sc_id = tileable_voronoi(18, 12, 2101, S, jitter=0.22)
    scale_h = np.clip(sc_edge * 2.1, 0.0, 1.0) * 0.65 + (1.0 - yy) * 0.20 + fbm(36, 36, 3, 2102, S) * 0.15
    alb_fish = blend_color(scale_h, (0.16, 0.26, 0.32), (0.58, 0.72, 0.76))
    alb_fish = blend_color(sc_id * 0.35, alb_fish, (0.28, 0.55, 0.58))
    met_fish = np.clip(0.25 + scale_h * 0.20, 0.0, 0.45)
    save_triplet("Fish_Scale", alb_fish, scale_h, met_fish, 0.65 + scale_h * 0.23, 5.5, 1.6)

    # 23. Metal_Copper (512 - warm brushed hammered copper)
    cu_brush = fbm(42, 6, 4, 2201, S)
    cu_hammer = ridge_fbm(12, 12, 3, 2202, S)
    cu_h = np.clip(cu_brush * 0.55 + cu_hammer * 0.45, 0.0, 1.0)
    alb_cu = blend_color(cu_h, (0.56, 0.26, 0.16), (0.86, 0.50, 0.32))
    met_cu = np.full((S, S), 0.88, dtype=np.float32) - (1.0 - cu_h) * 0.10
    save_triplet("Metal_Copper", alb_cu, cu_h, met_cu, 0.52 + cu_h * 0.28, 4.8, 1.4)

    # 24. Metal_Gold (512 - refined warm gold bullion)
    au_brush = fbm(36, 6, 4, 2301, S)
    au_hammer = ridge_fbm(10, 10, 3, 2302, S)
    au_h = np.clip(au_brush * 0.55 + au_hammer * 0.45, 0.0, 1.0)
    alb_au = blend_color(au_h, (0.68, 0.48, 0.14), (0.96, 0.78, 0.30))
    met_au = np.full((S, S), 0.92, dtype=np.float32) - (1.0 - au_h) * 0.08
    save_triplet("Metal_Gold", alb_au, au_h, met_au, 0.58 + au_h * 0.26, 4.2, 1.2)

    # 25. Crystal_Gem (512 - bright neutral faceted mineral crystal ready for tinting)
    _, cr_edge, cr_id = tileable_voronoi(8, 8, 2401, S, jitter=0.92)
    cr_facet = ridge_fbm(10, 10, 4, 2402, S)
    cr_h = np.clip(np.clip(cr_edge * 2.0, 0.0, 1.0) * 0.60 + cr_facet * 0.25 + cr_id * 0.15, 0.0, 1.0)
    alb_cr = blend_color(cr_h, (0.68, 0.74, 0.78), (0.96, 0.98, 1.0))
    met_cr = np.full((S, S), 0.18, dtype=np.float32)
    save_triplet("Crystal_Gem", alb_cr, cr_h, met_cr, 0.78 + cr_h * 0.18, 7.2, 1.3)

    # 26. Plant_Organic (512 - neutral botanical foliage veins ready for tinting)
    vein = np.abs(np.sin((xx * 6.0 + fbm(6, 42, 4, 2501, S) * 0.55) * np.pi))
    cell = fbm(36, 36, 3, 2502, S)
    pl_h = np.clip(vein * 0.52 + cell * 0.48, 0.0, 1.0)
    alb_pl = blend_color(pl_h, (0.74, 0.74, 0.74), (0.94, 0.94, 0.94))
    save_triplet("Plant_Organic", alb_pl, pl_h, zero, 0.10 + pl_h * 0.14, 6.8, 2.2)

    # 27. Fruit_Skin (512 - neutral organic fruit & vegetable peel with soft dimples)
    pores = fbm(24, 24, 4, 2601, S)
    micro_p = fbm(56, 56, 3, 2602, S)
    fr_h = np.clip(pores * 0.62 + micro_p * 0.38, 0.0, 1.0)
    alb_fr = blend_color(fr_h, (0.78, 0.78, 0.78), (0.96, 0.96, 0.96))
    save_triplet("Fruit_Skin", alb_fr, fr_h, zero, 0.22 + fr_h * 0.16, 4.6, 1.5)

    # 28. Petal_Floral (512 - velvety fine-striated flower petals ready for tinting)
    ridge = fbm(8, 34, 4, 2701, S)
    velvet = fbm(28, 28, 3, 2702, S)
    pe_h = np.clip(ridge * 0.58 + velvet * 0.42, 0.0, 1.0)
    alb_pe = blend_color(pe_h, (0.80, 0.80, 0.80), (0.98, 0.98, 0.98))
    save_triplet("Petal_Floral", alb_pe, pe_h, zero, 0.08 + pe_h * 0.12, 4.0, 1.4)

    # 29. Alpha-cutout Botanical Cards (1024px) & Soft VFX Textures (256px)
    build_alpha_foliage_cards()
    build_soft_vfx_textures()
    print(f"Generated 27 PBR triplets + Water_Normal + 4 alpha foliage cards + 3 VFX maps in {OUT_DIR}")


if __name__ == "__main__":
    build_all()
