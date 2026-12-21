#!/usr/bin/env python3
"""Generate 6 dedicated seamless 512x512 calibrated PBR seafood texture triplets for EmberIsle v28c.

Outputs (_Albedo.png sRGB, _Normal.png tangent-space OpenGL, _Mask.png R=Metallic, G=AO, B=0, A=Smoothness)
into EmberIsle_Unity/Assets/_Project/Art/Textures/PBR/:
  1. Fish_SilverScale
  2. Fish_ReefStripe
  3. Fish_SpottedSkin
  4. Crustacean_Shell
  5. Cephalopod_WetSkin
  6. Fish_EyeGloss
"""

from __future__ import annotations

import os
import sys
import numpy as np
import bpy

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from generate_prop_pbr_textures import (
    OUT_DIR,
    SIZE,
    fbm_aniso,
    save_triplet,
    smoothstep,
)


def overlapping_scales_field(nx: int = 18, ny: int = 26) -> tuple[np.ndarray, np.ndarray, np.ndarray]:
    """Compute staggered horizontal overlapping cycloid scale height, cavity AO, and ridge mask.
    Horizontal orientation along U (+X head-to-tail) aligns with fish body longitudinal UVs.
    """
    v = np.linspace(0.0, 1.0, SIZE, endpoint=False, dtype=np.float32)[:, None]
    u = np.linspace(0.0, 1.0, SIZE, endpoint=False, dtype=np.float32)[None, :]

    best_h = np.zeros((SIZE, SIZE), dtype=np.float32)
    edge_min = np.ones((SIZE, SIZE), dtype=np.float32)

    # Evaluate staggered overlapping half-disc rows (back-to-front along U)
    su = u * nx
    sv = v * ny
    iu = np.floor(su).astype(np.int32)
    iv = np.floor(sv).astype(np.int32)

    for du in (-1, 0, 1):
        col = iu + du
        stagger = (col & 1) * 0.5
        for dv in (-1, 0, 1):
            row = iv + dv
            cx = col + 0.5
            cy = row + 0.5 + stagger
            dx = (su - cx) * 1.15
            dy = (sv - cy) * 1.08
            r = np.sqrt(dx * dx + dy * dy)
            # Dome height slightly higher near trailing rim (-dx side)
            inside = np.clip(1.0 - r / 0.66, 0.0, 1.0)
            dome = np.power(inside, 0.42) * (0.72 + 0.28 * np.clip(0.5 - dx, 0.0, 1.0))
            rim_dist = np.abs(r - 0.63)
            best_h = np.maximum(best_h, dome)
            edge_min = np.minimum(edge_min, rim_dist)

    lip_ao = smoothstep(0.0, 0.14, edge_min)
    return best_h, lip_ao, u


def gen_fish_silver_scale() -> None:
    h_sc, lip_ao, u = overlapping_scales_field(nx=18, ny=26)
    v = np.linspace(0.0, 1.0, SIZE, endpoint=False, dtype=np.float32)[:, None]
    micro = fbm_aniso(SIZE, [(32, 32, 0.5), (64, 64, 0.35), (128, 128, 0.15)], 811)
    # Periodic dorsal-to-ventral iridescent countershading along V
    counter = 0.5 + 0.5 * np.cos(v * np.pi * 2.0)
    shimmer = fbm_aniso(SIZE, [(8, 16, 0.55), (16, 32, 0.45)], 821)

    dorsal_rgb = np.array([0.24, 0.40, 0.52], dtype=np.float32)
    mid_rgb = np.array([0.58, 0.72, 0.80], dtype=np.float32)
    belly_rgb = np.array([0.84, 0.88, 0.90], dtype=np.float32)

    w_d = np.clip((0.5 - counter) * 2.0, 0.0, 1.0)[..., None]
    w_b = np.clip((counter - 0.5) * 2.0, 0.0, 1.0)[..., None]
    base = mid_rgb * (1.0 - w_d - w_b) + dorsal_rgb * w_d + belly_rgb * w_b
    shade = (0.76 + 0.24 * h_sc + 0.08 * (shimmer - 0.5) + 0.05 * (micro - 0.5))[..., None]
    albedo = base * shade * (0.78 + 0.22 * lip_ao)[..., None]

    height = np.clip(0.76 * h_sc + 0.24 * micro, 0.0, 1.0)
    metallic = np.clip(0.04 + 0.36 * np.power(h_sc, 0.9) * lip_ao, 0.04, 0.40)
    ao = np.clip(0.52 + 0.48 * lip_ao * (0.65 + 0.35 * h_sc), 0.52, 1.0)
    smooth = np.clip(0.58 + 0.24 * h_sc - 0.06 * (1.0 - lip_ao), 0.58, 0.82)
    save_triplet("Fish_SilverScale", albedo, height, 6.2, metallic, ao, smooth)


def gen_fish_reef_stripe() -> None:
    h_sc, lip_ao, u = overlapping_scales_field(nx=22, ny=30)
    v = np.linspace(0.0, 1.0, SIZE, endpoint=False, dtype=np.float32)[:, None]
    warp = fbm_aniso(SIZE, [(6, 6, 0.55), (12, 12, 0.30), (24, 24, 0.15)], 907)
    micro = fbm_aniso(SIZE, [(48, 48, 0.55), (96, 96, 0.45)], 919)

    # Organic feathered vertical/diagonal reef melanin bars on luminous warm coral-gold base
    bar_wave = np.sin((u * 5.0 + v * 0.65 + (warp - 0.5) * 0.38) * np.pi * 2.0)
    stripe_mask = smoothstep(-0.18, 0.38, bar_wave)
    halo_mask = smoothstep(-0.42, -0.05, bar_wave) * (1.0 - stripe_mask)

    base_col = np.array([0.88, 0.72, 0.42], dtype=np.float32)
    halo_col = np.array([0.92, 0.88, 0.78], dtype=np.float32)
    stripe_col = np.array([0.24, 0.20, 0.26], dtype=np.float32)

    alb = base_col * (1.0 - stripe_mask - halo_mask)[..., None] + halo_col * halo_mask[..., None] + stripe_col * stripe_mask[..., None]
    alb *= (0.78 + 0.22 * h_sc + 0.08 * (micro - 0.5))[..., None]
    alb *= (0.82 + 0.18 * lip_ao)[..., None]

    height = np.clip(0.66 * h_sc + 0.34 * micro, 0.0, 1.0)
    metallic = np.clip(0.06 + 0.10 * h_sc * (1.0 - 0.5 * stripe_mask), 0.06, 0.16)
    ao = np.clip(0.56 + 0.44 * lip_ao * (0.72 + 0.28 * h_sc), 0.56, 1.0)
    smooth = np.clip(0.48 + 0.24 * h_sc - 0.08 * stripe_mask, 0.48, 0.72)
    save_triplet("Fish_ReefStripe", alb, height, 5.4, metallic, ao, smooth)


def gen_fish_spotted_skin() -> None:
    h_sc, lip_ao, _ = overlapping_scales_field(nx=24, ny=32)
    micro = fbm_aniso(SIZE, [(32, 32, 0.5), (64, 64, 0.3), (128, 128, 0.2)], 1009)
    n1 = fbm_aniso(SIZE, [(12, 12, 0.5), (24, 24, 0.35), (48, 48, 0.15)], 1021)
    n2 = fbm_aniso(SIZE, [(18, 18, 0.6), (36, 36, 0.4)], 1033)

    dark_spots = smoothstep(0.62, 0.74, n1)
    pale_ocelli = smoothstep(0.70, 0.80, n2) * (1.0 - dark_spots)
    ring_halo = smoothstep(0.55, 0.66, n1) * (1.0 - dark_spots)

    skin_rgb = np.array([0.46, 0.52, 0.44], dtype=np.float32)
    dark_rgb = np.array([0.14, 0.16, 0.15], dtype=np.float32)
    halo_rgb = np.array([0.74, 0.70, 0.56], dtype=np.float32)
    pale_rgb = np.array([0.84, 0.80, 0.66], dtype=np.float32)

    alb = skin_rgb * (1.0 - dark_spots - ring_halo - pale_ocelli)[..., None]
    alb += dark_rgb * dark_spots[..., None] + halo_rgb * ring_halo[..., None] + pale_rgb * pale_ocelli[..., None]
    alb *= (0.78 + 0.22 * h_sc + 0.10 * (micro - 0.5))[..., None]

    height = np.clip(0.52 * h_sc + 0.36 * micro + 0.12 * dark_spots, 0.0, 1.0)
    metallic = np.clip(0.04 + 0.08 * h_sc * (1.0 - dark_spots), 0.04, 0.12)
    ao = np.clip(0.55 + 0.45 * lip_ao * (0.7 + 0.3 * h_sc), 0.55, 1.0)
    smooth = np.clip(0.44 + 0.24 * h_sc - 0.06 * dark_spots, 0.44, 0.68)
    save_triplet("Fish_SpottedSkin", alb, height, 5.2, metallic, ao, smooth)


def gen_crustacean_shell() -> None:
    y = np.linspace(0.0, 1.0, SIZE, endpoint=False, dtype=np.float32)[:, None]
    macro = fbm_aniso(SIZE, [(6, 6, 0.45), (12, 12, 0.30), (24, 24, 0.25)], 1103)
    striations = 0.5 + 0.5 * np.sin((y * 28.0 + macro * 2.2) * np.pi * 2.0)
    pits_n = fbm_aniso(SIZE, [(32, 32, 0.55), (64, 64, 0.45)], 1117)
    pits = smoothstep(0.68, 0.86, pits_n)
    mottle = fbm_aniso(SIZE, [(10, 10, 0.6), (20, 20, 0.4)], 1129)

    coral = np.array([0.82, 0.38, 0.24], dtype=np.float32)
    deep_red = np.array([0.46, 0.16, 0.12], dtype=np.float32)
    ochre = np.array([0.90, 0.66, 0.44], dtype=np.float32)

    alb = coral * (1.0 - 0.45 * mottle)[..., None] + deep_red * (0.45 * mottle)[..., None]
    alb = alb * (1.0 - 0.28 * striations)[..., None] + ochre * (0.28 * striations)[..., None]
    alb *= (0.78 + 0.22 * macro - 0.22 * pits)[..., None]

    height = np.clip(0.45 * macro + 0.35 * striations - 0.42 * pits, 0.0, 1.0)
    metallic = np.zeros_like(height)
    ao = np.clip(0.48 + 0.52 * (1.0 - pits * 0.72) * (0.72 + 0.28 * striations), 0.48, 1.0)
    smooth = np.clip(0.38 + 0.24 * (1.0 - pits) * (0.65 + 0.35 * macro), 0.38, 0.62)
    save_triplet("Crustacean_Shell", alb, height, 7.6, metallic, ao, smooth)


def gen_cephalopod_wet_skin() -> None:
    macro = fbm_aniso(SIZE, [(6, 6, 0.5), (12, 12, 0.3), (24, 24, 0.2)], 1201)
    papillae = fbm_aniso(SIZE, [(28, 28, 0.45), (56, 56, 0.35), (112, 112, 0.20)], 1217)
    bumps = np.power(np.clip(papillae, 0.0, 1.0), 1.35)
    freckles = smoothstep(0.58, 0.76, fbm_aniso(SIZE, [(20, 20, 0.6), (40, 40, 0.4)], 1231))

    base_rgb = np.array([0.56, 0.48, 0.54], dtype=np.float32)
    dark_chrom = np.array([0.28, 0.18, 0.26], dtype=np.float32)
    pale_ridge = np.array([0.78, 0.70, 0.74], dtype=np.float32)

    alb = base_rgb * (1.0 - freckles * 0.65)[..., None] + dark_chrom * (freckles * 0.65)[..., None]
    alb = alb * (0.76 + 0.24 * macro)[..., None] + pale_ridge * (bumps * 0.20)[..., None]

    height = np.clip(0.32 * macro + 0.68 * bumps, 0.0, 1.0)
    metallic = np.zeros_like(height)
    ao = np.clip(0.58 + 0.42 * (0.65 + 0.35 * bumps) * (1.0 - 0.18 * freckles), 0.58, 1.0)
    smooth = np.clip(0.66 + 0.20 * (0.5 + 0.5 * bumps) - 0.06 * (1.0 - macro), 0.66, 0.86)
    save_triplet("Cephalopod_WetSkin", alb, height, 6.8, metallic, ao, smooth)


def gen_fish_eye_gloss() -> None:
    y = np.linspace(0.0, 1.0, SIZE, endpoint=False, dtype=np.float32)[:, None] - 0.5
    x = np.linspace(0.0, 1.0, SIZE, endpoint=False, dtype=np.float32)[None, :] - 0.5
    r = np.sqrt(x * x + y * y)
    ang = np.arctan2(y, x)

    # Radial iris striations
    striations = 0.5 + 0.5 * np.sin(ang * 44.0) * 0.6 + 0.5 * np.sin(ang * 23.0 + r * 14.0) * 0.4
    pupil = 1.0 - smoothstep(0.20, 0.235, r)
    iris_outer = 1.0 - smoothstep(0.40, 0.44, r)
    iris = np.clip(iris_outer - pupil, 0.0, 1.0)
    rim = np.clip(1.0 - iris_outer, 0.0, 1.0)

    pupil_col = np.array([0.02, 0.02, 0.03], dtype=np.float32)
    iris_col = np.array([0.84, 0.72, 0.38], dtype=np.float32) * (0.72 + 0.28 * striations)[..., None]
    silver_mix = np.clip((r - 0.24) / 0.18, 0.0, 1.0)[..., None]
    iris_col = iris_col * (1.0 - 0.38 * silver_mix) + np.array([0.78, 0.82, 0.84], dtype=np.float32) * (0.38 * silver_mix)
    rim_col = np.array([0.12, 0.13, 0.14], dtype=np.float32)

    alb = pupil_col * pupil[..., None] + iris_col * iris[..., None] + rim_col * rim[..., None]
    # Small crisp corneal catchlight
    glint = np.exp(-((x + 0.12) ** 2 + (y - 0.12) ** 2) / 0.0022)
    alb = np.clip(alb + glint[..., None] * 0.45, 0.0, 1.0)

    height = np.clip(0.85 - r * 1.1 + iris * striations * 0.08, 0.0, 1.0)
    metallic = np.clip(iris * 0.38, 0.0, 0.38)
    ao = np.clip(0.82 + 0.18 * (1.0 - rim), 0.78, 1.0)
    smooth = np.clip(0.90 + 0.08 * (1.0 - rim), 0.90, 0.98)
    save_triplet("Fish_EyeGloss", alb, height, 2.0, metallic, ao, smooth)


def main() -> int:
    os.makedirs(OUT_DIR, exist_ok=True)
    gen_fish_silver_scale()
    gen_fish_reef_stripe()
    gen_fish_spotted_skin()
    gen_crustacean_shell()
    gen_cephalopod_wet_skin()
    gen_fish_eye_gloss()
    print("[SeafoodPBR] Generated all 6 dedicated 512x512 seafood PBR triplets (18 PNGs).")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
