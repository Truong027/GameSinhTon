#!/usr/bin/env python3
"""Generate 3 photorealistic seamless 1024x1024 PBR terrain triplets for EmberIsle v32a.

Uses domain-warped multi-octave fBm, organic warped fracture cracks, fine multi-scale soil grit,
angular mineral pebbles, and realistic outdoor reflectance (no geometric polka-dots or straight Voronoi nets).

Outputs into E:/GameNew/EmberIsle_Unity/Assets/_Project/Art/Textures/PBR/:
  - Terrain_LoamSoil_{Albedo,Normal,Mask}.png   (matte organic loam, fine grit, small roots, subtle cracks)
  - Terrain_SwampMud_{Albedo,Normal,Mask}.png   (wet peat mud, silt ridges, fallen leaves, damp sheen)
  - Terrain_CaveStone_{Albedo,Normal,Mask}.png  (warped fractured slate/limestone, gravel, damp crevices)

Mask packing: R=Metallic (0), G=Cavity AO, B=Normalized Height (height-based splat blending), A=Smoothness.
Normal maps: Tangent-space OpenGL RGB (X=+Right, Y=+Up, Z=+Out).
"""

from __future__ import annotations

import os
import numpy as np
from PIL import Image


OUT_DIR = r"E:\GameNew\EmberIsle_Unity\Assets\_Project\Art\Textures\PBR"
SIZE = 1024


def value_noise_tileable(size: int, grid_y: int, grid_x: int, seed: int) -> np.ndarray:
    rng = np.random.default_rng(seed)
    coarse = rng.random((grid_y, grid_x), dtype=np.float32)
    y = np.linspace(0.0, grid_y, size, endpoint=False, dtype=np.float32)
    x = np.linspace(0.0, grid_x, size, endpoint=False, dtype=np.float32)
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
    return (c00 * (1.0 - fx) + c10 * fx) * (1.0 - fy) + (c01 * (1.0 - fx) + c11 * fx) * fy


def fbm(size: int, octaves: list[tuple[int, int, float]], seed: int) -> np.ndarray:
    acc = np.zeros((size, size), dtype=np.float32)
    total = 0.0
    for i, (gy, gx, w) in enumerate(octaves):
        acc += value_noise_tileable(size, gy, gx, seed + i * 223) * w
        total += w
    return acc / max(1e-6, total)


def bilinear_sample_tileable(img: np.ndarray, gx: np.ndarray, gy: np.ndarray) -> np.ndarray:
    h, w = img.shape
    x = np.mod(gx, w)
    y = np.mod(gy, h)
    x0 = np.floor(x).astype(np.int32)
    y0 = np.floor(y).astype(np.int32)
    x1 = (x0 + 1) % w
    y1 = (y0 + 1) % h
    fx = x - x0
    fy = y - y0
    return (
        img[y0, x0] * (1.0 - fx) * (1.0 - fy)
        + img[y0, x1] * fx * (1.0 - fy)
        + img[y1, x0] * (1.0 - fx) * fy
        + img[y1, x1] * fx * fy
    )


def warped_worley(size: int, cells: int, warp_amp: float, seed: int) -> tuple[np.ndarray, np.ndarray]:
    """Domain-warped Worley F1 and F2-F1 for natural organic rock fractures / soil fissures."""
    rng = np.random.default_rng(seed)
    px = rng.random((cells, cells), dtype=np.float32)
    py = rng.random((cells, cells), dtype=np.float32)

    wx = fbm(size, [(6, 6, 0.45), (16, 16, 0.35), (40, 40, 0.20)], seed + 71) - 0.5
    wy = fbm(size, [(6, 6, 0.45), (16, 16, 0.35), (40, 40, 0.20)], seed + 139) - 0.5

    coords = np.linspace(0.0, cells, size, endpoint=False, dtype=np.float32)
    gx, gy = np.meshgrid(coords, coords)
    gx = gx + wx * warp_amp
    gy = gy + wy * warp_amp

    ix = np.floor(gx).astype(np.int32)
    iy = np.floor(gy).astype(np.int32)
    f1 = np.full((size, size), 10.0, dtype=np.float32)
    f2 = np.full((size, size), 10.0, dtype=np.float32)
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            nx = (ix + dx) % cells
            ny = (iy + dy) % cells
            cx = ix + dx + px[ny, nx]
            cy = iy + dy + py[ny, nx]
            d = np.sqrt((gx - cx) ** 2 + (gy - cy) ** 2)
            c1 = d < f1
            f2 = np.where(c1, f1, np.minimum(f2, d))
            f1 = np.where(c1, d, f1)
    return f1, (f2 - f1)


def ridged_fbm(size: int, octaves: list[tuple[int, int, float]], seed: int) -> np.ndarray:
    acc = np.zeros((size, size), dtype=np.float32)
    total = 0.0
    for i, (gy, gx, w) in enumerate(octaves):
        n = value_noise_tileable(size, gy, gx, seed + i * 257)
        r = 1.0 - np.abs(n * 2.0 - 1.0)
        acc += (r * r) * w
        total += w
    return acc / max(1e-6, total)


def smoothstep(e0: float, e1: float, x: np.ndarray) -> np.ndarray:
    t = np.clip((x - e0) / max(1e-6, e1 - e0), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def normalize01(arr: np.ndarray) -> np.ndarray:
    lo = float(np.percentile(arr, 1.0))
    hi = float(np.percentile(arr, 99.0))
    return np.clip((arr - lo) / max(1e-5, hi - lo), 0.0, 1.0)


def height_to_normal_opengl(height: np.ndarray, strength: float) -> np.ndarray:
    dx = (np.roll(height, -1, axis=1) - np.roll(height, 1, axis=1)) * 0.5 * strength
    dy = (np.roll(height, 1, axis=0) - np.roll(height, -1, axis=0)) * 0.5 * strength
    nx, ny = -dx, -dy
    nz = np.ones_like(height, dtype=np.float32)
    inv_len = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz + 1e-8)
    rgb = np.empty((height.shape[0], height.shape[1], 3), dtype=np.float32)
    rgb[..., 0] = nx * inv_len * 0.5 + 0.5
    rgb[..., 1] = ny * inv_len * 0.5 + 0.5
    rgb[..., 2] = nz * inv_len * 0.5 + 0.5
    return np.clip(rgb, 0.0, 1.0)


def scatter_fibers(size: int, count: int, len_range: tuple[float, float], width: float, seed: int) -> np.ndarray:
    rng = np.random.default_rng(seed)
    canvas = np.zeros((size, size), dtype=np.float32)
    rad = max(1, int(np.ceil(width)))
    for _ in range(count):
        x = float(rng.uniform(0.0, size))
        y = float(rng.uniform(0.0, size))
        ang = float(rng.uniform(0.0, 2.0 * np.pi))
        length = float(rng.uniform(*len_range))
        steps = max(10, int(length * 0.8))
        turn = float(rng.uniform(-0.06, 0.06))
        val = float(rng.uniform(0.45, 0.95))
        for s in range(steps):
            t = s / max(1, steps - 1)
            taper = np.sin(t * np.pi) ** 0.5
            ang += turn + float(rng.normal(0.0, 0.08))
            x = (x + np.cos(ang) * 1.4) % size
            y = (y + np.sin(ang) * 1.4) % size
            xi, yi = int(x), int(y)
            for dy in range(-rad, rad + 1):
                for dx in range(-rad, rad + 1):
                    d = np.sqrt(dx * dx + dy * dy)
                    if d <= width:
                        v = val * taper * (1.0 - d / (width + 0.25))
                        py_i = (yi + dy) % size
                        px_i = (xi + dx) % size
                        if v > canvas[py_i, px_i]:
                            canvas[py_i, px_i] = v
    return canvas


def save_triplet(
    prefix: str,
    albedo_rgb: np.ndarray,
    height: np.ndarray,
    normal_strength: float,
    ao: np.ndarray,
    smoothness: np.ndarray,
) -> None:
    os.makedirs(OUT_DIR, exist_ok=True)
    h_norm = normalize01(height)
    alb_u8 = np.clip(albedo_rgb * 255.0 + 0.5, 0, 255).astype(np.uint8)
    nrm_u8 = np.clip(height_to_normal_opengl(h_norm, normal_strength) * 255.0 + 0.5, 0, 255).astype(np.uint8)
    mask = np.zeros((SIZE, SIZE, 4), dtype=np.float32)
    mask[..., 0] = 0.0
    mask[..., 1] = np.clip(ao, 0.0, 1.0)
    mask[..., 2] = h_norm
    mask[..., 3] = np.clip(smoothness, 0.0, 1.0)
    mask_u8 = np.clip(mask * 255.0 + 0.5, 0, 255).astype(np.uint8)

    Image.fromarray(alb_u8, mode="RGB").save(os.path.join(OUT_DIR, f"{prefix}_Albedo.png"))
    Image.fromarray(nrm_u8, mode="RGB").save(os.path.join(OUT_DIR, f"{prefix}_Normal.png"))
    Image.fromarray(mask_u8, mode="RGBA").save(os.path.join(OUT_DIR, f"{prefix}_Mask.png"))
    mean_rgb = albedo_rgb.mean(axis=(0, 1))
    print(f"[TerrainPBR] {prefix}: meanRGB=({mean_rgb[0]:.2f},{mean_rgb[1]:.2f},{mean_rgb[2]:.2f}) AO=[{ao.min():.2f},{ao.max():.2f}] Smooth=[{smoothness.min():.2f},{smoothness.max():.2f}]")


def build_loam_soil() -> None:
    macro = fbm(SIZE, [(4, 4, 0.45), (9, 9, 0.35), (20, 20, 0.20)], 101)
    clods = fbm(SIZE, [(22, 22, 0.38), (48, 48, 0.34), (96, 96, 0.28)], 211)
    crumbs = ridged_fbm(SIZE, [(64, 64, 0.42), (128, 128, 0.36), (256, 256, 0.22)], 313)
    fine_grain = value_noise_tileable(SIZE, 512, 512, 419)

    # Tiny natural quartz/gravel flecks (NOT polka-dot discs!)
    speck_noise = value_noise_tileable(SIZE, 192, 192, 521)
    speck_fine = value_noise_tileable(SIZE, 384, 384, 547)
    gravel_mask = smoothstep(0.76, 0.91, speck_noise * 0.65 + speck_fine * 0.35)

    # Subtle domain-warped hairline dry cracks in drier patches only
    _, edge = warped_worley(SIZE, 9, 1.45, 607)
    cracks = (1.0 - smoothstep(0.008, 0.032, edge)) * smoothstep(0.50, 0.80, macro)

    # Delicate dry grass root fibers
    roots = scatter_fibers(SIZE, 140, (18.0, 62.0), 1.35, 709)

    height = macro * 0.26 + clods * 0.36 + crumbs * 0.24 + fine_grain * 0.10 + gravel_mask * 0.16 + roots * 0.08 - cracks * 0.28

    deep_humus = np.array([0.20, 0.145, 0.10], dtype=np.float32)
    rich_loam = np.array([0.33, 0.245, 0.165], dtype=np.float32)
    dry_silt = np.array([0.44, 0.34, 0.23], dtype=np.float32)
    gravel_col = np.array([0.52, 0.47, 0.40], dtype=np.float32)
    root_col = np.array([0.43, 0.33, 0.20], dtype=np.float32)
    moss_speck = np.array([0.24, 0.29, 0.15], dtype=np.float32)

    t1 = smoothstep(0.24, 0.74, clods * 0.58 + macro * 0.42)[..., None]
    t2 = smoothstep(0.55, 0.88, crumbs * 0.55 + macro * 0.45)[..., None]
    rgb = deep_humus * (1.0 - t1) + rich_loam * t1
    rgb = rgb * (1.0 - t2 * 0.42) + dry_silt * (t2 * 0.42)
    rgb *= (0.86 + fine_grain[..., None] * 0.26)
    rgb = rgb * (1.0 - gravel_mask[..., None] * 0.62) + gravel_col * (gravel_mask[..., None] * 0.62)
    rgb = rgb * (1.0 - roots[..., None] * 0.52) + root_col * (roots[..., None] * 0.52)
    moss_m = smoothstep(0.68, 0.90, fbm(SIZE, [(10, 10, 0.6), (26, 26, 0.4)], 757))[..., None]
    rgb = rgb * (1.0 - moss_m * 0.30) + moss_speck * (moss_m * 0.30)
    rgb *= (1.0 - cracks[..., None] * 0.52)

    ao = np.clip(0.46 + normalize01(height) * 0.52 - cracks * 0.26, 0.42, 0.98)
    smooth = np.clip(0.11 + (1.0 - crumbs) * 0.08 + gravel_mask * 0.07 + (1.0 - macro) * 0.03, 0.10, 0.28)
    save_triplet("Terrain_LoamSoil", rgb, height, 6.8, ao, smooth)


def build_swamp_mud() -> None:
    macro = fbm(SIZE, [(4, 4, 0.46), (9, 9, 0.34), (19, 19, 0.20)], 809)
    ridges = ridged_fbm(SIZE, [(16, 16, 0.44), (36, 36, 0.34), (80, 80, 0.22)], 907)
    fine_silt = fbm(SIZE, [(96, 96, 0.52), (220, 220, 0.48)], 1013)
    fine_grain = value_noise_tileable(SIZE, 512, 512, 1049)

    # Organic swirled silt ridges (domain-warped)
    wx = (fbm(SIZE, [(6, 6, 0.6), (14, 14, 0.4)], 1091) - 0.5) * 90.0
    wy = (fbm(SIZE, [(6, 6, 0.6), (14, 14, 0.4)], 1117) - 0.5) * 90.0
    yy, xx = np.meshgrid(np.arange(SIZE, dtype=np.float32), np.arange(SIZE, dtype=np.float32), indexing="ij")
    swirl_silt = bilinear_sample_tileable(ridges, xx + wx, yy + wy)

    # Wet glistening depressions & dark fallen twigs/organic flecks
    puddle = 1.0 - smoothstep(0.30, 0.56, macro * 0.65 + swirl_silt * 0.35)
    twigs = scatter_fibers(SIZE, 130, (16.0, 58.0), 1.45, 1181)
    leaf_bits = smoothstep(0.73, 0.89, value_noise_tileable(SIZE, 110, 110, 1229) * 0.65 + fine_silt * 0.35) * (1.0 - puddle * 0.65)

    height = (macro * 0.30 + swirl_silt * 0.42 + fine_silt * 0.16 + fine_grain * 0.08 + twigs * 0.12) * (1.0 - puddle * 0.48) + puddle * 0.10

    wet_peat = np.array([0.145, 0.130, 0.095], dtype=np.float32)
    damp_silt = np.array([0.245, 0.215, 0.155], dtype=np.float32)
    olive_moss = np.array([0.20, 0.245, 0.125], dtype=np.float32)
    dead_litter = np.array([0.33, 0.225, 0.12], dtype=np.float32)

    t_silt = smoothstep(0.28, 0.76, swirl_silt * 0.7 + fine_silt * 0.3)[..., None]
    rgb = wet_peat * (1.0 - t_silt) + damp_silt * t_silt
    moss_m = smoothstep(0.56, 0.84, fbm(SIZE, [(8, 8, 0.55), (22, 22, 0.45)], 1291))[..., None] * (1.0 - puddle[..., None] * 0.72)
    rgb = rgb * (1.0 - moss_m * 0.52) + olive_moss * (moss_m * 0.52)
    rgb = rgb * (1.0 - leaf_bits[..., None] * 0.55) + dead_litter * (leaf_bits[..., None] * 0.55)
    rgb = rgb * (1.0 - twigs[..., None] * 0.48) + dead_litter * (twigs[..., None] * 0.42)
    rgb *= (0.86 + fine_grain[..., None] * 0.24)
    rgb *= (1.0 - puddle[..., None] * 0.26)

    ao = np.clip(0.40 + normalize01(height) * 0.56 - puddle * 0.06, 0.36, 0.96)
    smooth = np.clip(0.44 + puddle * 0.20 + (1.0 - fine_silt) * 0.05, 0.44, 0.64)
    save_triplet("Terrain_SwampMud", rgb, height, 6.2, ao, smooth)


def build_cave_stone() -> None:
    # Heavily domain-warped stratified sedimentary rock + organic fractured fissures (zero zebra/net look!)
    wx = fbm(SIZE, [(4, 4, 0.50), (10, 10, 0.32), (24, 24, 0.18)], 1307) - 0.5
    wy = fbm(SIZE, [(4, 4, 0.50), (10, 10, 0.32), (24, 24, 0.18)], 1399) - 0.5
    y_coords = np.linspace(0.0, 1.0, SIZE, endpoint=False, dtype=np.float32)[:, None]
    strata_raw = 0.5 + 0.5 * np.sin((y_coords * 5.0 + wx * 1.85 + wy * 0.95) * 2.0 * np.pi)
    strata = smoothstep(0.20, 0.85, strata_raw) * 0.55 + ridged_fbm(SIZE, [(12, 12, 0.55), (28, 28, 0.45)], 1451) * 0.45

    f1, edge = warped_worley(SIZE, 8, 1.85, 1511)
    cracks = 1.0 - smoothstep(0.008, 0.044, edge)
    _, edge2 = warped_worley(SIZE, 16, 1.35, 1579)
    micro_cracks = (1.0 - smoothstep(0.006, 0.028, edge2)) * 0.55

    block_relief = 1.0 - np.clip(f1 * 0.88, 0.0, 1.0)
    gravel = ridged_fbm(SIZE, [(48, 48, 0.45), (112, 112, 0.35), (224, 224, 0.20)], 1621)
    fine_grit = value_noise_tileable(SIZE, 512, 512, 1693)

    height = strata * 0.28 + block_relief * 0.36 + gravel * 0.28 + fine_grit * 0.10 - cracks * 0.42 - micro_cracks * 0.20

    slate_dark = np.array([0.19, 0.205, 0.23], dtype=np.float32)
    limestone = np.array([0.36, 0.375, 0.40], dtype=np.float32)
    ochre_mineral = np.array([0.39, 0.33, 0.26], dtype=np.float32)
    damp_crevice = np.array([0.125, 0.145, 0.17], dtype=np.float32)

    t_band = smoothstep(0.22, 0.78, strata * 0.52 + block_relief * 0.48)[..., None]
    rgb = slate_dark * (1.0 - t_band) + limestone * t_band
    ochre_m = smoothstep(0.58, 0.86, fbm(SIZE, [(9, 9, 0.55), (24, 24, 0.45)], 1741))[..., None]
    rgb = rgb * (1.0 - ochre_m * 0.34) + ochre_mineral * (ochre_m * 0.34)
    rgb *= (0.80 + gravel[..., None] * 0.32 + fine_grit[..., None] * 0.10)
    crack_sum = np.clip(cracks + micro_cracks * 0.6, 0.0, 1.0)[..., None]
    rgb = rgb * (1.0 - crack_sum * 0.55) + damp_crevice * (crack_sum * 0.22)

    ao = np.clip(0.35 + normalize01(height) * 0.60 - cracks * 0.28 - micro_cracks * 0.12, 0.30, 0.95)
    damp_mask = smoothstep(0.42, 0.76, 1.0 - strata) * 0.55 + np.clip(cracks + micro_cracks, 0.0, 1.0) * 0.55
    smooth = np.clip(0.36 + damp_mask * 0.20, 0.36, 0.58)
    save_triplet("Terrain_CaveStone", rgb, height, 8.2, ao, smooth)


def build_temple_stone() -> None:
    # Weathered carved warm sandstone/limestone pavers with irregular worn seams & subtle mossy mortar
    wx = fbm(SIZE, [(6, 6, 0.55), (16, 16, 0.30), (36, 36, 0.15)], 2011) - 0.5
    wy = fbm(SIZE, [(6, 6, 0.55), (16, 16, 0.30), (36, 36, 0.15)], 2083) - 0.5
    gy, gx = np.meshgrid(np.linspace(0.0, 4.0, SIZE, endpoint=False), np.linspace(0.0, 4.0, SIZE, endpoint=False), indexing="ij")
    row_idx = np.floor(gy + wy * 0.08).astype(np.int32)
    gx_off = gx + (row_idx % 2) * 0.5 + wx * 0.08
    fy = np.mod(gy + wy * 0.08, 1.0)
    fx = np.mod(gx_off, 1.0)
    seam_y = np.minimum(fy, 1.0 - fy)
    seam_x = np.minimum(fx, 1.0 - fx)
    seam_dist = np.minimum(seam_y, seam_x)
    mortar = 1.0 - smoothstep(0.015, 0.055, seam_dist)

    f1, edge = warped_worley(SIZE, 10, 1.4, 2131)
    wear = fbm(SIZE, [(8, 8, 0.45), (22, 22, 0.35), (64, 64, 0.20)], 2179)
    chisel = value_noise_tileable(SIZE, 256, 256, 2213)
    cracks = (1.0 - smoothstep(0.008, 0.032, edge)) * 0.65

    height = np.clip(0.62 + wear * 0.22 + chisel * 0.08 - mortar * 0.46 - cracks * 0.24, 0.0, 1.0)

    sandstone = np.array([0.56, 0.48, 0.34], dtype=np.float32)
    pale_lime = np.array([0.66, 0.59, 0.45], dtype=np.float32)
    moss = np.array([0.23, 0.30, 0.16], dtype=np.float32)
    crevice = np.array([0.20, 0.17, 0.12], dtype=np.float32)

    t_var = smoothstep(0.25, 0.78, wear)[..., None]
    rgb = sandstone * (1.0 - t_var) + pale_lime * t_var
    rgb *= (0.86 + chisel[..., None] * 0.20)
    moss_m = np.clip(mortar * smoothstep(0.42, 0.78, fbm(SIZE, [(8, 8, 0.6), (24, 24, 0.4)], 2251)), 0.0, 1.0)[..., None]
    rgb = rgb * (1.0 - mortar[..., None] * 0.55) + crevice * (mortar[..., None] * 0.55)
    rgb = rgb * (1.0 - moss_m * 0.75) + moss * (moss_m * 0.75)
    rgb *= (1.0 - cracks[..., None] * 0.38)

    ao = np.clip(0.38 + normalize01(height) * 0.56 - mortar * 0.24, 0.30, 0.96)
    smooth = np.clip(0.14 + (1.0 - mortar) * 0.10 + (1.0 - chisel) * 0.04, 0.12, 0.28)
    save_triplet("Terrain_TempleStone", rgb, height, 6.8, ao, smooth)


def build_dark_obsidian() -> None:
    # Scorched black-violet volcanic basalt & jagged fractured obsidian planes w/ subtle amethyst/ash veins
    macro = fbm(SIZE, [(4, 4, 0.45), (12, 12, 0.35), (32, 32, 0.20)], 2309)
    f1, edge = warped_worley(SIZE, 9, 1.65, 2371)
    _, edge2 = warped_worley(SIZE, 20, 1.25, 2417)
    shards = 1.0 - np.clip(f1 * 0.85, 0.0, 1.0)
    veins = (1.0 - smoothstep(0.008, 0.042, edge))
    micro_cracks = (1.0 - smoothstep(0.005, 0.025, edge2)) * 0.5
    grit = ridged_fbm(SIZE, [(48, 48, 0.5), (128, 128, 0.5)], 2467)

    height = shards * 0.42 + macro * 0.26 + grit * 0.22 - veins * 0.38 - micro_cracks * 0.16

    charcoal = np.array([0.095, 0.088, 0.115], dtype=np.float32)
    obsidian_violet = np.array([0.165, 0.120, 0.220], dtype=np.float32)
    ash_dust = np.array([0.23, 0.21, 0.25], dtype=np.float32)
    amethyst_vein = np.array([0.36, 0.19, 0.48], dtype=np.float32)

    t_v = smoothstep(0.32, 0.78, shards * 0.65 + macro * 0.35)[..., None]
    rgb = charcoal * (1.0 - t_v) + obsidian_violet * t_v
    ash_m = smoothstep(0.58, 0.86, grit * 0.6 + macro * 0.4)[..., None]
    rgb = rgb * (1.0 - ash_m * 0.42) + ash_dust * (ash_m * 0.42)
    vein_m = np.clip(veins * smoothstep(0.45, 0.82, macro), 0.0, 1.0)[..., None]
    rgb = rgb * (1.0 - vein_m * 0.75) + amethyst_vein * (vein_m * 0.75)

    ao = np.clip(0.32 + normalize01(height) * 0.62 - veins * 0.22, 0.26, 0.94)
    smooth = np.clip(0.20 + shards * 0.22 - ash_m[..., 0] * 0.12, 0.16, 0.44)
    save_triplet("Terrain_DarkObsidian", rgb, height, 7.6, ao, smooth)


def build_sacred_marble() -> None:
    # Luminous ivory-cream travertine marble veined with subtle warm gold/amber mineral streaks
    wx = fbm(SIZE, [(4, 4, 0.55), (12, 12, 0.30), (28, 28, 0.15)], 2521) - 0.5
    wy = fbm(SIZE, [(4, 4, 0.55), (12, 12, 0.30), (28, 28, 0.15)], 2579) - 0.5
    y = np.linspace(0.0, 1.0, SIZE, endpoint=False, dtype=np.float32)[:, None]
    x = np.linspace(0.0, 1.0, SIZE, endpoint=False, dtype=np.float32)[None, :]
    wave = np.abs(np.sin(((x * 2.0 + y * 3.0) + wx * 2.1 + wy * 1.4) * np.pi))
    gold_vein = 1.0 - smoothstep(0.0, 0.095, wave)
    soft_cloud = fbm(SIZE, [(6, 6, 0.45), (18, 18, 0.35), (56, 56, 0.20)], 2633)
    fine = value_noise_tileable(SIZE, 256, 256, 2689)

    height = soft_cloud * 0.55 + fine * 0.18 + (1.0 - gold_vein) * 0.22

    ivory = np.array([0.82, 0.79, 0.72], dtype=np.float32)
    cream = np.array([0.90, 0.87, 0.80], dtype=np.float32)
    gold = np.array([0.78, 0.64, 0.34], dtype=np.float32)
    soft_sage = np.array([0.62, 0.68, 0.56], dtype=np.float32)

    t_c = smoothstep(0.28, 0.76, soft_cloud)[..., None]
    rgb = ivory * (1.0 - t_c) + cream * t_c
    rgb = rgb * (1.0 - gold_vein[..., None] * 0.58) + gold * (gold_vein[..., None] * 0.58)
    sage_m = smoothstep(0.70, 0.90, fbm(SIZE, [(8, 8, 0.6), (20, 20, 0.4)], 2741))[..., None]
    rgb = rgb * (1.0 - sage_m * 0.28) + soft_sage * (sage_m * 0.28)
    rgb *= (0.92 + fine[..., None] * 0.12)

    ao = np.clip(0.56 + normalize01(height) * 0.40, 0.52, 0.98)
    smooth = np.clip(0.18 + (1.0 - fine) * 0.10 + gold_vein * 0.04, 0.16, 0.30)
    save_triplet("Terrain_SacredMarble", rgb, height, 4.2, ao, smooth)


def main() -> None:
    build_loam_soil()
    build_swamp_mud()
    build_cave_stone()
    build_temple_stone()
    build_dark_obsidian()
    build_sacred_marble()


if __name__ == "__main__":
    main()
