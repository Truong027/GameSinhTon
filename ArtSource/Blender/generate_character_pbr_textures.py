#!/usr/bin/env python3
"""Generate seamless 1024x1024 PBR character & survival fabric texture triplets.

Outputs (_Albedo.png sRGB, _Normal.png tangent-space OpenGL, _Mask.png R=Metallic, G=AO, B=0, A=Smoothness)
into EmberIsle_Unity/Assets/_Project/Art/Textures/PBR/.
"""

from __future__ import annotations

import os
import sys
import numpy as np
import bpy


OUT_DIR = r"E:\GameNew\EmberIsle_Unity\Assets\_Project\Art\Textures\PBR"
SIZE = 1024


def value_noise_tileable(shape: tuple[int, int], grid: int, seed: int) -> np.ndarray:
    rng = np.random.default_rng(seed)
    h, w = shape
    coarse = rng.random((grid, grid), dtype=np.float32)
    # Bilinear periodic interpolation via numpy indexing
    y = np.linspace(0.0, grid, h, endpoint=False, dtype=np.float32)
    x = np.linspace(0.0, grid, w, endpoint=False, dtype=np.float32)
    y0 = np.floor(y).astype(np.int32) % grid
    x0 = np.floor(x).astype(np.int32) % grid
    y1 = (y0 + 1) % grid
    x1 = (x0 + 1) % grid
    fy = (y - np.floor(y))[:, None]
    fx = (x - np.floor(x))[None, :]
    # Smoothstep
    fy = fy * fy * (3.0 - 2.0 * fy)
    fx = fx * fx * (3.0 - 2.0 * fx)

    c00 = coarse[y0[:, None], x0[None, :]]
    c10 = coarse[y0[:, None], x1[None, :]]
    c01 = coarse[y1[:, None], x0[None, :]]
    c11 = coarse[y1[:, None], x1[None, :]]
    top = c00 * (1.0 - fx) + c10 * fx
    bot = c01 * (1.0 - fx) + c11 * fx
    return top * (1.0 - fy) + bot * fy


def fbm_tileable(size: int, octaves: list[tuple[int, float]], seed: int) -> np.ndarray:
    acc = np.zeros((size, size), dtype=np.float32)
    norm = 0.0
    for idx, (grid, weight) in enumerate(octaves):
        acc += value_noise_tileable((size, size), grid, seed + idx * 97) * weight
        norm += weight
    return acc / max(1e-6, norm)


def height_to_normal(height: np.ndarray, strength: float) -> np.ndarray:
    """Convert periodic heightmap [0..1] to OpenGL tangent-space normal [0..1] RGB."""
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
    # Blender stores bottom-to-top rows in pixels; flip Y for intuitive top-down math if needed (tileable is symmetric)
    img.colorspace_settings.name = colorspace
    flat = np.clip(rgba, 0.0, 1.0).astype(np.float32).ravel()
    img.pixels.foreach_set(flat)
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


def save_triplet(prefix: str, albedo_rgb: np.ndarray, height: np.ndarray, normal_strength: float,
                 metallic: np.ndarray, ao: np.ndarray, smoothness: np.ndarray) -> None:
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
    print(f"[PBRTex] Saved {prefix} 1024x1024 triplet.")


def gen_skin_human() -> None:
    macro = fbm_tileable(SIZE, [(8, 0.5), (24, 0.35), (64, 0.15)], seed=101)
    pores = fbm_tileable(SIZE, [(128, 0.45), (256, 0.55)], seed=107)
    micro_crease = fbm_tileable(SIZE, [(96, 0.6), (192, 0.4)], seed=113)
    # Neutral warm-ivory canvas so MPB skinTones[0..7] multiply cleanly without dark blotches
    warm_shift = (macro - 0.5) * 0.020
    pore_dip = np.clip((0.40 - pores) * 0.025, 0.0, 0.008)
    r = 0.96 + warm_shift - pore_dip * 0.35
    g = 0.92 + warm_shift * 0.6 - pore_dip * 0.45
    b = 0.90 + (0.5 - macro) * 0.012 - pore_dip * 0.5
    albedo = np.stack([r, g, b], axis=-1)

    height = np.clip(0.52 + (macro - 0.5) * 0.025 - pore_dip * 0.25 + (micro_crease - 0.5) * 0.015, 0.0, 1.0)
    metallic = np.zeros((SIZE, SIZE), dtype=np.float32)
    ao = np.clip(0.992 - pore_dip * 0.18 - (0.5 - macro) * 0.012, 0.97, 1.0)
    # Realistic matte skin (0.18..0.30) with soft micro-variation
    smooth = np.clip(0.23 + (macro - 0.5) * 0.05 + (pores - 0.5) * 0.03, 0.18, 0.30)
    save_triplet("Skin_Human", albedo, height, 0.65, metallic, ao, smooth)


def gen_hair_strand() -> None:
    y, x = np.mgrid[0:SIZE, 0:SIZE].astype(np.float32)
    # Vertical anisotropic strand frequency along U (x) and long streaks along V (y)
    fine_x = value_noise_tileable((SIZE, SIZE), 256, seed=201)
    med_x = value_noise_tileable((SIZE, SIZE), 64, seed=203)
    flow_y = fbm_tileable(SIZE, [(4, 0.5), (16, 0.5)], seed=209)
    wave = np.sin((x / SIZE) * 2.0 * np.pi * 190.0 + flow_y * 6.0) * 0.5 + 0.5
    clump = np.sin((x / SIZE) * 2.0 * np.pi * 38.0 + med_x * 4.5) * 0.5 + 0.5
    strand_h = 0.50 * wave + 0.30 * clump + 0.20 * fine_x

    # Neutral bright gray-white so hairColors[0..7] multiply without crushing blacks
    lum = 0.74 + strand_h * 0.22
    albedo = np.stack([lum, lum * 0.99, lum * 0.98], axis=-1)
    metallic = np.zeros((SIZE, SIZE), dtype=np.float32)
    ao = np.clip(0.68 + 0.32 * clump, 0.62, 1.0)
    smooth = np.clip(0.18 + 0.16 * wave, 0.15, 0.34)
    save_triplet("Hair_Strand", albedo, strand_h, 5.5, metallic, ao, smooth)


def gen_cloth_woven() -> None:
    y, x = np.mgrid[0:SIZE, 0:SIZE].astype(np.float32)
    macro = fbm_tileable(SIZE, [(8, 0.6), (24, 0.4)], seed=307)
    slub = fbm_tileable(SIZE, [(64, 0.5), (128, 0.5)], seed=311)
    threads = 160.0
    warp = np.sin((x / SIZE) * 2.0 * np.pi * threads + (slub - 0.5) * 0.8)
    weft = np.sin((y / SIZE) * 2.0 * np.pi * threads + (slub - 0.5) * 0.8)
    checker = np.sin((x / SIZE) * np.pi * threads) * np.sin((y / SIZE) * np.pi * threads)
    weave = np.maximum(warp * (0.6 + 0.4 * checker), weft * (0.6 - 0.4 * checker))
    weave_n = np.clip(weave * 0.5 + 0.5, 0.0, 1.0)

    # Neutral textured canvas weave (deeply matte)
    lum = 0.78 + (weave_n - 0.5) * 0.14 + (macro - 0.5) * 0.08 + (slub - 0.5) * 0.05
    albedo = np.stack([lum, lum * 0.99, lum * 0.96], axis=-1)
    height = np.clip(0.5 + (weave_n - 0.5) * 0.65 + (macro - 0.5) * 0.20, 0.0, 1.0)
    metallic = np.zeros((SIZE, SIZE), dtype=np.float32)
    ao = np.clip(0.78 + weave_n * 0.22 - (0.5 - macro) * 0.06, 0.70, 1.0)
    smooth = np.clip(0.12 + (macro - 0.5) * 0.06 + (1.0 - weave_n) * 0.05, 0.10, 0.24)
    save_triplet("Cloth_Woven", albedo, height, 6.2, metallic, ao, smooth)


def gen_leather_fabric() -> None:
    macro = fbm_tileable(SIZE, [(6, 0.5), (18, 0.35), (48, 0.15)], seed=401)
    pebble = fbm_tileable(SIZE, [(72, 0.5), (144, 0.5)], seed=409)
    grain = np.abs(pebble - 0.5) * 2.0
    # Smooth pebble domes with crease valleys
    dome = 1.0 - np.power(grain, 0.85)
    # Neutral warm tan-gray so outfit leather tints cleanly
    base_l = 0.68 + dome * 0.12 + (macro - 0.5) * 0.12
    albedo = np.stack([base_l * 1.03, base_l * 0.96, base_l * 0.90], axis=-1)
    height = np.clip(0.45 + dome * 0.42 + (macro - 0.5) * 0.15, 0.0, 1.0)
    metallic = np.zeros((SIZE, SIZE), dtype=np.float32)
    ao = np.clip(0.76 + dome * 0.24, 0.72, 1.0)
    smooth = np.clip(0.24 + dome * 0.12 + (macro - 0.5) * 0.08, 0.18, 0.42)
    save_triplet("Leather_Fabric", albedo, height, 5.2, metallic, ao, smooth)


def gen_eye_textures() -> None:
    y, x = np.mgrid[0:SIZE, 0:SIZE].astype(np.float32)
    cx = (x - SIZE * 0.5) / (SIZE * 0.5)
    cy = (y - SIZE * 0.5) / (SIZE * 0.5)
    r = np.sqrt(cx * cx + cy * cy)
    theta = np.arctan2(cy, cx)

    # Sclera
    soft = fbm_tileable(SIZE, [(8, 0.6), (24, 0.4)], seed=501)
    vein = np.clip(1.0 - np.abs(np.sin(theta * 9.0 + soft * 5.0)) * 18.0, 0.0, 1.0) * np.clip((r - 0.42) * 1.6, 0.0, 1.0)
    sr = 0.93 - r * 0.06 + vein * 0.03
    sg = 0.91 - r * 0.07 - vein * 0.04
    sb = 0.89 - r * 0.08 - vein * 0.05
    sclera_alb = np.stack([sr, sg, sb], axis=-1)
    sclera_h = np.full((SIZE, SIZE), 0.5, dtype=np.float32)
    sclera_m = np.zeros((SIZE, SIZE), dtype=np.float32)
    sclera_ao = np.clip(1.0 - r * 0.14, 0.84, 1.0)
    sclera_sm = np.full((SIZE, SIZE), 0.86, dtype=np.float32)
    save_triplet("Eye_Sclera", sclera_alb, sclera_h, 0.8, sclera_m, sclera_ao, sclera_sm)

    # Iris (neutral radial grayscale iris + dark limbal ring + pupil; MPB tints iris color)
    radial = np.sin(theta * 46.0 + soft * 4.0) * 0.5 + 0.5
    radial2 = np.sin(theta * 92.0 - soft * 6.0) * 0.5 + 0.5
    fibers = 0.62 * radial + 0.38 * radial2
    iris_val = 0.64 + fibers * 0.30 - np.clip((r - 0.20) * 0.65, 0.0, 0.22)
    # Limbal dark ring near r=0.68..0.88
    limbal = np.clip((r - 0.64) / 0.24, 0.0, 1.0)
    iris_val = iris_val * (1.0 - limbal * 0.72)
    # Deep pupil inside r < 0.27
    pupil_mask = np.clip((0.29 - r) / 0.04, 0.0, 1.0)
    iris_val = iris_val * (1.0 - pupil_mask) + 0.03 * pupil_mask

    iris_alb = np.stack([iris_val, iris_val, iris_val], axis=-1)
    iris_h = np.clip(0.5 + (fibers - 0.5) * 0.35 * (1.0 - pupil_mask), 0.0, 1.0)
    iris_ao = np.clip(0.88 + 0.12 * fibers * (1.0 - pupil_mask), 0.82, 1.0)
    iris_sm = np.full((SIZE, SIZE), 0.88, dtype=np.float32)
    save_triplet("Eye_Iris", iris_alb, iris_h, 3.0, sclera_m, iris_ao, iris_sm)


def main() -> int:
    os.makedirs(OUT_DIR, exist_ok=True)
    gen_skin_human()
    gen_hair_strand()
    gen_cloth_woven()
    gen_leather_fabric()
    gen_eye_textures()
    print("[PBRTex] All 6 character/fabric 1024x1024 PBR triplets generated.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
