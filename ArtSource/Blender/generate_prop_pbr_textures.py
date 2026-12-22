#!/usr/bin/env python3
"""Generate seamless 512x512 calibrated PBR prop texture triplets for EmberIsle v26.

Creates 3 brand-new neutral/organic triplets:
  - Wood_Neutral
  - Stone_Neutral
  - Paper_Parchment
Upgrades 5 organic triplets for non-plastic real-world micro-detail & cavity AO:
  - Fruit_Skin
  - Plant_Organic
  - Petal_Floral
  - Meat_Raw
  - Meat_Cooked

Outputs (_Albedo.png sRGB, _Normal.png tangent-space OpenGL, _Mask.png R=Metallic, G=AO, B=0, A=Smoothness)
into EmberIsle_Unity/Assets/_Project/Art/Textures/PBR/.
"""

from __future__ import annotations

import os
import sys
import numpy as np
import bpy


OUT_DIR = r"E:\GameNew\EmberIsle_Unity\Assets\_Project\Art\Textures\PBR"
SIZE = 512


def value_noise_tileable(shape: tuple[int, int], grid_y: int, grid_x: int, seed: int) -> np.ndarray:
    rng = np.random.default_rng(seed)
    h, w = shape
    coarse = rng.random((grid_y, grid_x), dtype=np.float32)
    y = np.linspace(0.0, grid_y, h, endpoint=False, dtype=np.float32)
    x = np.linspace(0.0, grid_x, w, endpoint=False, dtype=np.float32)
    y0 = np.floor(y).astype(np.int32) % grid_y
    x0 = np.floor(x).astype(np.int32) % grid_x
    y1 = (y0 + 1) % grid_y
    x1 = (x0 + 1) % grid_x
    fy = (y - np.floor(y))[:, None]
    fx = (x - np.floor(x))[None, :]
    fy = fy * fy * (3.0 - 2.0 * fy)
    fx = fx * fx * (3.0 - 2.0 * fx)

    c00 = coarse[y0[:, None], x0[None, :]]
    c10 = coarse[y0[:, None], x1[None, :]]
    c01 = coarse[y1[:, None], x0[None, :]]
    c11 = coarse[y1[:, None], x1[None, :]]
    top = c00 * (1.0 - fx) + c10 * fx
    bot = c01 * (1.0 - fx) + c11 * fx
    return top * (1.0 - fy) + bot * fy


def fbm_aniso(size: int, octaves: list[tuple[int, int, float]], seed: int) -> np.ndarray:
    acc = np.zeros((size, size), dtype=np.float32)
    norm = 0.0
    for idx, (gy, gx, w) in enumerate(octaves):
        acc += value_noise_tileable((size, size), gy, gx, seed + idx * 131) * w
        norm += w
    return acc / max(1e-6, norm)


def smoothstep(edge0: float, edge1: float, x: np.ndarray) -> np.ndarray:
    t = np.clip((x - edge0) / max(1e-6, edge1 - edge0), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def height_to_normal(height: np.ndarray, strength: float) -> np.ndarray:
    dx = (np.roll(height, -1, axis=1) - np.roll(height, 1, axis=1)) * 0.5 * strength
    dy = (np.roll(height, -1, axis=0) - np.roll(height, 1, axis=0)) * 0.5 * strength
    nx = -dx
    ny = -dy
    nz = np.ones_like(height, dtype=np.float32)
    inv_len = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz + 1e-8)
    nx *= inv_len
    ny *= inv_len
    nz *= inv_len
    out = np.empty((height.shape[0], height.shape[1], 4), dtype=np.float32)
    out[..., 0] = np.clip(nx * 0.5 + 0.5, 0.0, 1.0)
    out[..., 1] = np.clip(ny * 0.5 + 0.5, 0.0, 1.0)
    out[..., 2] = np.clip(nz * 0.5 + 0.5, 0.0, 1.0)
    out[..., 3] = 1.0
    return out


def save_rgba_png(path: str, rgba: np.ndarray, colorspace: str) -> None:
    h, w, _ = rgba.shape
    img = bpy.data.images.new(os.path.basename(path), width=w, height=h, alpha=True, float_buffer=False)
    img.colorspace_settings.name = colorspace
    img.pixels.foreach_set(np.clip(rgba, 0.0, 1.0).astype(np.float32).ravel())
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


def save_triplet(
    prefix: str,
    albedo_rgb: np.ndarray,
    height: np.ndarray,
    normal_strength: float,
    metallic: np.ndarray,
    ao: np.ndarray,
    smoothness: np.ndarray,
) -> None:
    os.makedirs(OUT_DIR, exist_ok=True)
    albedo = np.ones((SIZE, SIZE, 4), dtype=np.float32)
    albedo[..., :3] = np.clip(albedo_rgb, 0.0, 1.0)
    normal = height_to_normal(height, normal_strength)
    mask = np.zeros((SIZE, SIZE, 4), dtype=np.float32)
    mask[..., 0] = np.clip(metallic, 0.0, 1.0)
    mask[..., 1] = np.clip(ao, 0.0, 1.0)
    mask[..., 2] = 0.0
    mask[..., 3] = np.clip(smoothness, 0.0, 1.0)

    save_rgba_png(os.path.join(OUT_DIR, f"{prefix}_Albedo.png"), albedo, "sRGB")
    save_rgba_png(os.path.join(OUT_DIR, f"{prefix}_Normal.png"), normal, "Non-Color")
    save_rgba_png(os.path.join(OUT_DIR, f"{prefix}_Mask.png"), mask, "Non-Color")
    print(
        f"[PropPBR] {prefix:16s} | "
        f"lum={albedo_rgb.mean():.3f} | "
        f"AO=[{ao.min():.2f},{ao.max():.2f}] | "
        f"A=[{smoothness.min():.2f},{smoothness.max():.2f}]"
    )


def gen_wood_neutral() -> None:
    y = np.linspace(0.0, 1.0, SIZE, endpoint=False, dtype=np.float32)[:, None]
    x = np.linspace(0.0, 1.0, SIZE, endpoint=False, dtype=np.float32)[None, :]
    warp = fbm_aniso(SIZE, [(4, 4, 0.55), (8, 8, 0.30), (16, 16, 0.15)], 101)
    ring_phase = (x * 9.0 + warp * 1.45) * np.pi * 2.0
    rings = 0.5 + 0.5 * np.sin(ring_phase)
    rings_sharp = np.power(rings, 0.65)
    fibers = fbm_aniso(SIZE, [(8, 64, 0.50), (16, 128, 0.32), (32, 256, 0.18)], 203)
    pores = fbm_aniso(SIZE, [(12, 96, 0.6), (24, 192, 0.4)], 307)
    pore_pits = smoothstep(0.68, 0.88, pores)

    # Periodic subtle knot
    dx = np.minimum(np.abs(x - 0.34), 1.0 - np.abs(x - 0.34))
    dy = np.minimum(np.abs(y - 0.58), 1.0 - np.abs(y - 0.58))
    dist = np.sqrt((dx * 3.8) ** 2 + (dy * 1.9) ** 2)
    knot = np.exp(-dist * dist * 4.5) * (0.55 + 0.45 * np.sin(dist * 28.0))

    h = np.clip(0.45 * rings_sharp + 0.45 * fibers - 0.32 * pore_pits - 0.22 * knot, 0.0, 1.0)
    tone = 0.62 + 0.22 * rings_sharp + 0.14 * fibers - 0.18 * pore_pits - 0.22 * knot
    # Slight neutral-warm tint so Unity _BaseColor controls wood species hue accurately
    albedo = np.stack([tone * 1.02, tone * 0.99, tone * 0.94], axis=-1)
    ao = np.clip(0.58 + 0.42 * h - 0.14 * knot, 0.48, 1.0)
    smooth = np.clip(0.42 + 0.28 * rings_sharp - 0.18 * pore_pits, 0.22, 0.72)
    save_triplet("Wood_Neutral", albedo, h, 8.5, np.zeros_like(h), ao, smooth)


def gen_stone_neutral() -> None:
    macro = fbm_aniso(SIZE, [(6, 6, 0.45), (12, 12, 0.30), (24, 24, 0.15), (48, 48, 0.10)], 409)
    grit = fbm_aniso(SIZE, [(64, 64, 0.5), (128, 128, 0.35), (256, 256, 0.15)], 503)
    cracks_n = fbm_aniso(SIZE, [(8, 8, 0.55), (16, 16, 0.30), (32, 32, 0.15)], 607)
    cracks = 1.0 - smoothstep(0.0, 0.055, np.abs(cracks_n - 0.50))
    flecks = smoothstep(0.76, 0.92, fbm_aniso(SIZE, [(48, 48, 0.6), (96, 96, 0.4)], 709))

    h = np.clip(0.52 * macro + 0.34 * grit - 0.38 * cracks + 0.10 * flecks, 0.0, 1.0)
    tone = 0.56 + 0.26 * macro + 0.14 * grit - 0.26 * cracks + 0.12 * flecks
    albedo = np.stack([tone * 1.00, tone * 1.00, tone * 0.98], axis=-1)
    ao = np.clip(0.54 + 0.46 * macro - 0.36 * cracks, 0.35, 1.0)
    smooth = np.clip(0.38 + 0.24 * macro + 0.18 * flecks - 0.22 * cracks, 0.18, 0.70)
    save_triplet("Stone_Neutral", albedo, h, 10.5, np.zeros_like(h), ao, smooth)


def gen_paper_parchment() -> None:
    macro = fbm_aniso(SIZE, [(4, 4, 0.50), (8, 8, 0.32), (16, 16, 0.18)], 811)
    fiber_x = fbm_aniso(SIZE, [(16, 96, 0.60), (32, 192, 0.40)], 919)
    fiber_y = fbm_aniso(SIZE, [(96, 16, 0.60), (192, 32, 0.40)], 1013)
    fibers = 0.5 * fiber_x + 0.5 * fiber_y
    specks = smoothstep(0.78, 0.95, fbm_aniso(SIZE, [(64, 64, 0.6), (128, 128, 0.4)], 1109))
    foxing = smoothstep(0.62, 0.88, fbm_aniso(SIZE, [(6, 6, 0.7), (12, 12, 0.3)], 1217))

    h = np.clip(0.45 * macro + 0.48 * fibers - 0.12 * specks, 0.0, 1.0)
    r = 0.90 + 0.08 * macro + 0.05 * (fibers - 0.5) - 0.12 * foxing - 0.18 * specks
    g = 0.84 + 0.08 * macro + 0.05 * (fibers - 0.5) - 0.16 * foxing - 0.20 * specks
    b = 0.72 + 0.07 * macro + 0.04 * (fibers - 0.5) - 0.20 * foxing - 0.22 * specks
    albedo = np.stack([r, g, b], axis=-1)
    ao = np.clip(0.70 + 0.30 * fibers - 0.12 * foxing, 0.58, 1.0)
    smooth = np.clip(0.35 + 0.24 * macro - 0.12 * specks, 0.22, 0.62)
    save_triplet("Paper_Parchment", albedo, h, 4.8, np.zeros_like(h), ao, smooth)


def gen_fruit_skin() -> None:
    mottle = fbm_aniso(SIZE, [(5, 5, 0.45), (10, 10, 0.35), (20, 20, 0.20)], 1301)
    dimple = fbm_aniso(SIZE, [(48, 48, 0.55), (96, 96, 0.45)], 1409)
    lenticel = smoothstep(0.80, 0.95, fbm_aniso(SIZE, [(40, 40, 0.6), (80, 80, 0.4)], 1511))

    h = np.clip(0.42 * mottle + 0.48 * dimple - 0.22 * lenticel, 0.0, 1.0)
    # Bright neutral albedo with subtle biological variation so Produce* tints stay true and never muddy
    v = 0.82 + 0.18 * mottle + 0.08 * (dimple - 0.5) - 0.16 * lenticel
    albedo = np.stack([v * 1.01, v * 0.99, v * 0.96], axis=-1)
    ao = np.clip(0.72 + 0.28 * dimple - 0.16 * lenticel, 0.56, 1.0)
    smooth = np.clip(0.56 + 0.28 * mottle - 0.22 * lenticel + 0.08 * (dimple - 0.5), 0.32, 0.88)
    save_triplet("Fruit_Skin", albedo, h, 5.2, np.zeros_like(h), ao, smooth)


def gen_plant_organic() -> None:
    y = np.linspace(0.0, 1.0, SIZE, endpoint=False, dtype=np.float32)[:, None]
    x = np.linspace(0.0, 1.0, SIZE, endpoint=False, dtype=np.float32)[None, :]
    warp = fbm_aniso(SIZE, [(6, 6, 0.6), (12, 12, 0.4)], 1607)
    vein_main = np.power(0.5 + 0.5 * np.sin((x * 16.0 + warp * 0.55) * np.pi * 2.0), 3.0)
    vein_cross = np.power(0.5 + 0.5 * np.sin((y * 22.0 + np.abs(x - 0.5) * 6.0 + warp * 0.4) * np.pi * 2.0), 4.0)
    veins = np.clip(0.65 * vein_main + 0.45 * vein_cross, 0.0, 1.0)
    cells = fbm_aniso(SIZE, [(32, 32, 0.5), (64, 64, 0.3), (128, 128, 0.2)], 1709)
    mottle = fbm_aniso(SIZE, [(5, 5, 0.6), (10, 10, 0.4)], 1811)

    h = np.clip(0.35 * veins + 0.45 * cells + 0.20 * mottle, 0.0, 1.0)
    v = 0.76 + 0.16 * mottle + 0.12 * veins + 0.08 * (cells - 0.5)
    albedo = np.stack([v * 0.99, v * 1.02, v * 0.95], axis=-1)
    ao = np.clip(0.66 + 0.34 * cells - 0.10 * (1.0 - veins), 0.54, 1.0)
    smooth = np.clip(0.42 + 0.28 * mottle + 0.10 * (1.0 - veins), 0.28, 0.78)
    save_triplet("Plant_Organic", albedo, h, 6.2, np.zeros_like(h), ao, smooth)


def gen_petal_floral() -> None:
    x = np.linspace(0.0, 1.0, SIZE, endpoint=False, dtype=np.float32)[None, :]
    warp = fbm_aniso(SIZE, [(4, 8, 0.6), (8, 16, 0.4)], 1907)
    striations = 0.5 + 0.5 * np.sin((x * 38.0 + warp * 0.85) * np.pi * 2.0)
    velvet = fbm_aniso(SIZE, [(64, 64, 0.6), (128, 128, 0.4)], 2003)
    mottle = fbm_aniso(SIZE, [(5, 5, 0.7), (10, 10, 0.3)], 2111)

    h = np.clip(0.45 * striations + 0.40 * velvet + 0.15 * mottle, 0.0, 1.0)
    v = 0.84 + 0.12 * striations + 0.08 * (mottle - 0.5)
    albedo = np.stack([v * 1.01, v * 0.99, v * 1.00], axis=-1)
    ao = np.clip(0.75 + 0.25 * striations, 0.66, 1.0)
    smooth = np.clip(0.36 + 0.22 * striations + 0.08 * mottle, 0.24, 0.66)
    save_triplet("Petal_Floral", albedo, h, 4.2, np.zeros_like(h), ao, smooth)


def gen_meat_raw() -> None:
    y = np.linspace(0.0, 1.0, SIZE, endpoint=False, dtype=np.float32)[:, None]
    warp = fbm_aniso(SIZE, [(6, 6, 0.5), (12, 12, 0.3), (24, 24, 0.2)], 2207)
    fibers = fbm_aniso(SIZE, [(12, 96, 0.55), (24, 192, 0.45)], 2311)
    stripe = 0.5 + 0.5 * np.sin((y * 14.0 + warp * 2.4) * np.pi * 2.0)
    marbling = smoothstep(0.68, 0.86, 0.55 * warp + 0.45 * stripe)

    # Rich raw crimson muscle + creamy fat marbling
    mr = 0.58 + 0.18 * fibers
    mg = 0.12 + 0.07 * fibers
    mb = 0.11 + 0.06 * fibers
    fr, fg, fb = 0.90, 0.81, 0.72
    r = mr * (1.0 - marbling) + fr * marbling
    g = mg * (1.0 - marbling) + fg * marbling
    b = mb * (1.0 - marbling) + fb * marbling
    albedo = np.stack([r, g, b], axis=-1)

    h = np.clip(0.55 * fibers + 0.30 * marbling + 0.15 * stripe, 0.0, 1.0)
    ao = np.clip(0.62 + 0.38 * fibers + 0.08 * marbling, 0.50, 1.0)
    # Muscle moist & shiny, fat slightly softer/waxy
    smooth = np.clip(0.84 - 0.28 * marbling + 0.12 * (fibers - 0.5), 0.46, 0.94)
    save_triplet("Meat_Raw", albedo, h, 7.2, np.zeros_like(h), ao, smooth)


def gen_meat_cooked() -> None:
    fibers = fbm_aniso(SIZE, [(12, 72, 0.5), (24, 144, 0.35), (48, 256, 0.15)], 2411)
    crust = fbm_aniso(SIZE, [(8, 8, 0.45), (16, 16, 0.35), (32, 32, 0.20)], 2503)
    char = smoothstep(0.66, 0.88, crust * 0.75 + (1.0 - fibers) * 0.25)
    rendered = smoothstep(0.72, 0.90, fbm_aniso(SIZE, [(18, 18, 0.6), (36, 36, 0.4)], 2617))

    # Golden Maillard brown + darker char pockets
    br = 0.48 + 0.18 * fibers
    bg = 0.25 + 0.12 * fibers
    bb = 0.12 + 0.07 * fibers
    cr, cg, cb = 0.14, 0.08, 0.05
    r = br * (1.0 - char) + cr * char + 0.12 * rendered
    g = bg * (1.0 - char) + cg * char + 0.08 * rendered
    b = bb * (1.0 - char) + cb * char + 0.03 * rendered
    albedo = np.stack([r, g, b], axis=-1)

    h = np.clip(0.45 * crust + 0.40 * fibers - 0.24 * char, 0.0, 1.0)
    ao = np.clip(0.55 + 0.45 * crust - 0.22 * char, 0.38, 1.0)
    # Charred areas matte, rendered fat catches soft specular highlight
    smooth = np.clip(0.52 - 0.28 * char + 0.34 * rendered + 0.08 * (fibers - 0.5), 0.18, 0.88)
    save_triplet("Meat_Cooked", albedo, h, 8.8, np.zeros_like(h), ao, smooth)


def gen_dry_grass_straw() -> None:
    """Seamless 512x512 dry tropical straw/reed PBR triplet (strictly matte Smoothness <= 0.24)."""
    y = np.linspace(0.0, 1.0, SIZE, endpoint=False, dtype=np.float32)[:, None]
    x = np.linspace(0.0, 1.0, SIZE, endpoint=False, dtype=np.float32)[None, :]
    warp = fbm_aniso(SIZE, [(6, 6, 0.55), (12, 12, 0.30), (24, 24, 0.15)], 2713)
    # Anisotropic vertical straw blades/fibers aligned along Y (root->tip)
    fibers = fbm_aniso(SIZE, [(8, 96, 0.50), (16, 192, 0.32), (32, 256, 0.18)], 2819)
    grooves = 0.5 + 0.5 * np.sin((x * 28.0 + warp * 0.65) * np.pi * 2.0)
    grooves_sharp = np.power(grooves, 0.72)
    nodes = smoothstep(0.84, 0.96, np.abs(np.sin((y * 2.0 + warp * 0.20) * np.pi)))
    specks = smoothstep(0.78, 0.95, fbm_aniso(SIZE, [(48, 48, 0.6), (96, 96, 0.4)], 2903))
    dry_mottle = fbm_aniso(SIZE, [(5, 5, 0.6), (10, 10, 0.4)], 3001)

    h = np.clip(0.50 * grooves_sharp + 0.46 * fibers + 0.04 * nodes - 0.16 * specks, 0.0, 1.0)
    # Sun-bleached golden straw blended with dry tan/brown husk crevices
    base_r = 0.58 + 0.22 * dry_mottle + 0.14 * grooves_sharp - 0.14 * specks - 0.02 * nodes
    base_g = 0.47 + 0.19 * dry_mottle + 0.12 * grooves_sharp - 0.12 * specks - 0.02 * nodes
    base_b = 0.24 + 0.12 * dry_mottle + 0.06 * grooves_sharp - 0.08 * specks - 0.01 * nodes
    albedo = np.stack([base_r, base_g, base_b], axis=-1)

    # Strong cavity AO inside straw crevices, zero metal, matte roughness (A <= 0.24)
    ao = np.clip(0.48 + 0.48 * grooves_sharp - 0.12 * specks, 0.36, 0.98)
    smooth = np.clip(0.14 + 0.08 * grooves_sharp + 0.04 * dry_mottle - 0.05 * specks, 0.10, 0.24)
    save_triplet("DryGrass_Straw", albedo, h, 9.5, np.zeros_like(h), ao, smooth)


def gen_foliage_dry_grass_card() -> None:
    """Alpha-cutout 512x512 dry tropical grass frond card (roots at bottom V=0, tapered tips at V=1)."""
    rng = np.random.default_rng(3109)
    h_px, w_px = SIZE, SIZE
    # In Blender image buffer row 0 is V=0 (bottom/root), row h-1 is V=1 (top/tip)
    yy = np.linspace(0.0, 1.0, h_px, dtype=np.float32)[:, None]
    xx = np.linspace(0.0, 1.0, w_px, dtype=np.float32)[None, :]

    rgb = np.zeros((h_px, w_px, 3), dtype=np.float32)
    alpha = np.zeros((h_px, w_px), dtype=np.float32)
    height = np.zeros((h_px, w_px), dtype=np.float32)

    blade_count = 24
    for b in range(blade_count):
        base_x = rng.uniform(0.12, 0.88)
        top_h = rng.uniform(0.56, 0.97)
        lean = rng.uniform(-0.28, 0.28)
        arch = rng.uniform(-0.18, 0.18)
        half_w_base = rng.uniform(0.011, 0.022)
        kink_v = rng.uniform(0.58, 0.84) if b % 4 == 0 else 2.0
        kink_dir = rng.choice([-1.0, 1.0]) * rng.uniform(0.12, 0.26)
        hue_shift = rng.uniform(-0.07, 0.09)

        t = np.clip(yy / top_h, 0.0, 1.0)
        # Blade centerline x(v) with natural arch and occasional dry kink
        cx = base_x + lean * t + arch * (t * t)
        kink_mask = np.maximum(0.0, t - kink_v)
        cx = cx + kink_dir * (kink_mask * 2.2)
        # Tapered width (widest near root, sharp tip)
        hw = half_w_base * (1.0 - np.power(t, 1.18)) + 0.0012
        dist = np.abs(xx - cx) / np.maximum(0.001, hw)
        inside = (yy <= top_h) & (dist <= 1.0)
        if not np.any(inside):
            continue

        # Soft edge anti-alias + center midrib ridge
        edge_a = np.clip((1.0 - dist) * 4.5, 0.0, 1.0) * (yy <= top_h).astype(np.float32)
        midrib = np.clip(1.0 - dist * 1.15, 0.0, 1.0)
        # Root-to-tip dry gradient: dark dried soil base -> warm golden straw -> bleached tip
        r_col = np.clip((0.30 + 0.48 * t + 0.12 * np.power(t, 2.0)) + hue_shift, 0.18, 0.94)
        g_col = np.clip((0.22 + 0.39 * t + 0.11 * np.power(t, 2.0)) + hue_shift * 0.85, 0.14, 0.84)
        b_col = np.clip((0.10 + 0.17 * t + 0.08 * np.power(t, 2.0)) + hue_shift * 0.45, 0.06, 0.48)
        shade = 0.78 + 0.22 * midrib

        # Composite front-to-back where new opaque blade covers behind
        mask = edge_a > 0.35
        rgb[..., 0] = np.where(mask, r_col * shade, rgb[..., 0])
        rgb[..., 1] = np.where(mask, g_col * shade, rgb[..., 1])
        rgb[..., 2] = np.where(mask, b_col * shade, rgb[..., 2])
        height = np.where(mask, 0.35 + 0.65 * midrib, height)
        alpha = np.maximum(alpha, edge_a)

    # Dilate blade RGB slightly into transparent pixels to prevent dark alpha-cutout fringes
    for _ in range(4):
        empty = alpha < 0.05
        if not np.any(empty):
            break
        acc_rgb = np.zeros_like(rgb)
        acc_w = np.zeros((h_px, w_px), dtype=np.float32)
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            na = np.roll(np.roll(alpha, dy, axis=0), dx, axis=1)
            valid = (na > 0.2).astype(np.float32)
            acc_rgb += np.roll(np.roll(rgb, dy, axis=0), dx, axis=1) * valid[..., None]
            acc_w += valid
        fill = empty & (acc_w > 0.0)
        for ch in range(3):
            rgb[..., ch] = np.where(fill, acc_rgb[..., ch] / np.maximum(1.0, acc_w), rgb[..., ch])

    rgba = np.empty((h_px, w_px, 4), dtype=np.float32)
    rgba[..., :3] = np.clip(rgb, 0.0, 1.0)
    rgba[..., 3] = np.clip(alpha, 0.0, 1.0)
    normal = height_to_normal(height, 6.0)
    save_rgba_png(os.path.join(OUT_DIR, "Foliage_DryGrass_Albedo.png"), rgba, "sRGB")
    save_rgba_png(os.path.join(OUT_DIR, "Foliage_DryGrass_Normal.png"), normal, "Non-Color")
    print(f"[PropPBR] Foliage_DryGrass | cov={(alpha > 0.34).mean():.3f} | lum={rgb[alpha > 0.34].mean():.3f}")


def main() -> int:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    gen_wood_neutral()
    gen_stone_neutral()
    gen_paper_parchment()
    gen_fruit_skin()
    gen_plant_organic()
    gen_petal_floral()
    gen_meat_raw()
    gen_meat_cooked()
    gen_dry_grass_straw()
    gen_foliage_dry_grass_card()
    print("[PropPBR] Done: 9 PBR triplets + Foliage_DryGrass cutout pair written to", OUT_DIR)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
