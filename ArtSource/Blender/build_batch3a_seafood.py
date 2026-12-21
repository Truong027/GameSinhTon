#!/usr/bin/env python3
"""Build 50 anatomically sculpted realistic Seafood FBX props for EmberIsle Batch 3A (#134-#183).

v28c Upgrade:
  - ZERO boxy add_beveled_box stripes anywhere!
  - Dedicated 512x512 seafood PBR materials: FishSilverScale, FishReefStripe, FishSpottedSkin,
    CrustaceanShell, CephalopodWetSkin, FishEyeGloss.
  - Explicit longitudinal head-to-tail UVs on fish bodies so overlapping scales align with anatomy.
  - Explicit radial pupil-centered UVs on convex glossy eyes (Mat_PBR_FishEyeGloss).
  - Operculum gill flare/groove, mouth/jaw taper, forked/lunate/rounded 2-lobe caudal tail,
    1st+2nd dorsal, paired swept pectoral & pelvic fins, anal fin, and natural S-curve swim bend.
  - Also exposes `build_anatomical_fish` for CoastalTrout & LagoonPerch in build_batch4b_flora_survival.py.
  - Hard tri budget gate: 220 <= tris <= 1340 per species.
"""

from __future__ import annotations

import math
import os
import sys
import bpy
import bmesh
from mathutils import Euler, Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from batch3_common import (
    add_cylinder,
    add_ellipsoid,
    add_swept_tube,
    finalize_and_export,
    mat_slot,
    reset_scene,
    save_and_render_sheet,
)


def _ensure_uv(bm: bmesh.types.BMesh):
    return bm.loops.layers.uv.verify()


def _set_uv(face: bmesh.types.BMFace, uv_layer, coords: list[tuple[float, float]]) -> None:
    for loop, uv in zip(face.loops, coords):
        loop[uv_layer].uv = uv


def add_fish_eye(
    bm: bmesh.types.BMesh,
    center: Vector,
    radius: float,
    out_dir: Vector,
    mat_idx: int,
    segs: int = 8,
    rings: int = 3,
) -> None:
    """Convex glossy orbital eye with radial pupil-centered UV so Mat_PBR_FishEyeGloss faces out_dir."""
    uv_layer = _ensure_uv(bm)
    od = out_dir.normalized()
    up_ref = Vector((0.0, 0.0, 1.0)) if abs(od.z) < 0.85 else Vector((1.0, 0.0, 0.0))
    ax_u = up_ref.cross(od).normalized()
    ax_v = od.cross(ax_u).normalized()

    apex = bm.verts.new(center + od * (radius * 0.72))
    ring_verts = []
    ring_uvs = []
    for ri in range(1, rings + 1):
        frac = ri / float(rings)
        theta = frac * (math.pi * 0.56)
        r_lat = math.sin(theta) * radius
        r_out = math.cos(theta) * radius * 0.72
        uv_r = frac * 0.48
        rv = []
        ruv = []
        for si in range(segs):
            a = (si / float(segs)) * math.tau
            cu, sv = math.cos(a), math.sin(a)
            p = center + ax_u * (cu * r_lat) + ax_v * (sv * r_lat) + od * r_out
            rv.append(bm.verts.new(p))
            ruv.append((0.5 + cu * uv_r, 0.5 + sv * uv_r))
        ring_verts.append(rv)
        ring_uvs.append(ruv)

    for si in range(segs):
        sn = (si + 1) % segs
        f = bm.faces.new((apex, ring_verts[0][si], ring_verts[0][sn]))
        f.material_index = mat_idx
        f.smooth = True
        _set_uv(f, uv_layer, [(0.5, 0.5), ring_uvs[0][si], ring_uvs[0][sn]])

    for ri in range(rings - 1):
        for si in range(segs):
            sn = (si + 1) % segs
            f = bm.faces.new((ring_verts[ri][si], ring_verts[ri + 1][si], ring_verts[ri + 1][sn], ring_verts[ri][sn]))
            f.material_index = mat_idx
            f.smooth = True
            _set_uv(f, uv_layer, [ring_uvs[ri][si], ring_uvs[ri + 1][si], ring_uvs[ri + 1][sn], ring_uvs[ri][sn]])


def add_tapered_fin(
    bm: bmesh.types.BMesh,
    root_pts: list[Vector],
    tip_pts: list[Vector],
    mat_idx: int,
    root_thick: float = 0.0028,
    tip_thick: float = 0.0007,
) -> None:
    """Thin curved arched fin tapering cleanly from root to razor trailing edge (with planar UVs)."""
    uv_layer = _ensure_uv(bm)
    n = len(root_pts)
    if n < 2 or len(tip_pts) != n:
        return
    # Fin plane normal
    normal = (root_pts[-1] - root_pts[0]).cross(tip_pts[0] - root_pts[0])
    if normal.length < 1e-6:
        normal = Vector((0.0, 1.0, 0.0))
    else:
        normal.normalize()

    r_pos, r_neg, t_pos, t_neg = [], [], [], []
    for i in range(n):
        rp = root_pts[i]
        tp = tip_pts[i]
        r_pos.append(bm.verts.new(rp + normal * (root_thick * 0.5)))
        r_neg.append(bm.verts.new(rp - normal * (root_thick * 0.5)))
        t_pos.append(bm.verts.new(tp + normal * (tip_thick * 0.5)))
        t_neg.append(bm.verts.new(tp - normal * (tip_thick * 0.5)))

    for i in range(n - 1):
        u0, u1 = i / float(n - 1), (i + 1) / float(n - 1)
        f1 = bm.faces.new((r_pos[i], r_pos[i + 1], t_pos[i + 1], t_pos[i]))
        f1.material_index = mat_idx
        f1.smooth = True
        _set_uv(f1, uv_layer, [(u0, 0.1), (u1, 0.1), (u1, 0.9), (u0, 0.9)])

        f2 = bm.faces.new((r_neg[i + 1], r_neg[i], t_neg[i], t_neg[i + 1]))
        f2.material_index = mat_idx
        f2.smooth = True
        _set_uv(f2, uv_layer, [(u1, 0.1), (u0, 0.1), (u0, 0.9), (u1, 0.9)])

        # Outer trailing edge cap
        fe = bm.faces.new((t_pos[i], t_pos[i + 1], t_neg[i + 1], t_neg[i]))
        fe.material_index = mat_idx
        fe.smooth = False
        _set_uv(fe, uv_layer, [(u0, 0.9), (u1, 0.9), (u1, 0.95), (u0, 0.95)])

    # Leading & trailing end caps
    for idx_a, idx_b in ((0, -1),):
        fl = bm.faces.new((r_neg[idx_a], r_pos[idx_a], t_pos[idx_a], t_neg[idx_a]))
        fl.material_index = mat_idx
        fl.smooth = False
        fr = bm.faces.new((r_pos[idx_b], r_neg[idx_b], t_neg[idx_b], t_pos[idx_b]))
        fr.material_index = mat_idx
        fr.smooth = False


def add_spiky_fin_ray(bm: bmesh.types.BMesh, base: Vector, tip: Vector, r_base: float, mat_idx: int) -> None:
    """Thin venomous fin ray spine (used for Lionfish, Angler, Puffer)."""
    uv_layer = _ensure_uv(bm)
    tang = (tip - base)
    if tang.length < 1e-6:
        return
    tang.normalize()
    ref = Vector((0.0, 1.0, 0.0)) if abs(tang.y) < 0.85 else Vector((0.0, 0.0, 1.0))
    u_ax = tang.cross(ref).normalized()
    v_ax = tang.cross(u_ax).normalized()
    segs = 5
    b_ring = []
    t_v = bm.verts.new(tip)
    for s in range(segs):
        a = (s / float(segs)) * math.tau
        b_ring.append(bm.verts.new(base + (u_ax * math.cos(a) + v_ax * math.sin(a)) * r_base))
    for s in range(segs):
        sn = (s + 1) % segs
        f = bm.faces.new((b_ring[s], b_ring[sn], t_v))
        f.material_index = mat_idx
        f.smooth = True
        _set_uv(f, uv_layer, [(s / float(segs), 0.0), ((s + 1) / float(segs), 0.0), (0.5, 1.0)])


def _assign_spherical_uv(bm: bmesh.types.BMesh, faces, center: Vector, scale_u: float = 1.0, scale_v: float = 1.0) -> None:
    uv_layer = _ensure_uv(bm)
    for f in faces:
        for loop in f.loops:
            d = loop.vert.co - center
            ang = math.atan2(d.y, d.x)
            u = (ang / math.tau + 0.5) * scale_u
            v = (0.5 + d.z * 3.0) * scale_v
            loop[uv_layer].uv = (u, v)


def build_anatomical_fish(
    obj: bpy.types.Object,
    bm: bmesh.types.BMesh,
    dorsal_mat: str,
    belly_mat: str,
    fin_mat: str,
    length: float = 0.28,
    height: float = 0.092,
    width: float = 0.044,
    tail_spread: float = 0.068,
    tail_fork: float = 0.62,
    dorsal_height: float = 0.44,
    snout_len: float = 0.0,
    snout_mat: str | None = None,
    has_second_dorsal: bool = True,
    spiky: bool = False,
    swim_bend: float = 0.012,
    jaw_notch: float = 0.14,
) -> None:
    """Sleek anatomically sculpted bony fish oriented along +X (head +X, tail -X) with explicit scale & eye UVs."""
    uv_layer = _ensure_uv(bm)
    m_dors = mat_slot(obj, dorsal_mat)
    m_bell = mat_slot(obj, belly_mat)
    m_fin = mat_slot(obj, fin_mat)
    m_eye = mat_slot(obj, "Mat_PBR_FishEyeGloss")

    hl = length * 0.5
    # 10 longitudinal profile stations: (t_frac, z_off_frac, half_h_frac, half_w_frac)
    stations = [
        (-1.00, 0.00, 0.13, 0.09),   # Caudal peduncle base
        (-0.82, 0.01, 0.19, 0.15),   # Peduncle flare
        (-0.56, 0.02, 0.34, 0.30),   # Rear flank
        (-0.26, 0.03, 0.48, 0.46),   # Mid-rear belly
        (0.06,  0.03, 0.53, 0.52),   # Peak girth
        (0.36,  0.02, 0.50, 0.48),   # Shoulder / gill back
        (0.56,  0.01, 0.46, 0.49),   # Operculum gill-plate flare!
        (0.64,  0.01, 0.44, 0.41),   # Crisp gill crease / cheek transition
        (0.84,  -0.02, 0.33, 0.31),  # Orbital / snout slope
        (1.00,  -0.05, 0.13, 0.14),  # Snout / mouth tip
    ]

    segs = 12
    rings = []
    us = []
    for t, zf, hf, wf in stations:
        x = t * hl
        # Subtle natural S-curve lateral swim bend
        y_b = math.sin((t + 0.4) * 2.4) * swim_bend
        zc = zf * height
        rh = hf * height
        rw = wf * width
        ring = []
        for s in range(segs):
            ang = (s / float(segs)) * math.tau
            sa = math.sin(ang)  # +1 dorsal spine, -1 belly
            ca = math.cos(ang)  # ±1 left/right flanks
            # Taper dorsal spine sharper than fuller belly
            w_mod = (0.76 if sa > 0.35 else (1.06 if sa < -0.2 else 1.0))
            # Operculum notch on cheek
            x_mod = x - (0.008 * length if (0.52 <= t <= 0.62 and abs(ca) > 0.55) else 0.0)
            # Subtle mouth cleft indentation on snout
            if t > 0.92 and abs(sa) < 0.25:
                x_mod -= jaw_notch * length * 0.18
            ring.append(bm.verts.new(Vector((x_mod, y_b + ca * rw * w_mod, zc + sa * rh))))
        rings.append(ring)
        us.append((t + 1.0) * 0.5 * 1.4)

    for i in range(len(rings) - 1):
        for s in range(segs):
            sn = (s + 1) % segs
            v0, v1 = s / float(segs), (s + 1) / float(segs)
            f = bm.faces.new((rings[i][s], rings[i][sn], rings[i + 1][sn], rings[i + 1][s]))
            # Countershading split: upper flank & back get dorsal_mat, lower flank & belly get belly_mat
            mid_ang = ((s + 0.5) / float(segs)) * math.tau
            f.material_index = m_dors if math.sin(mid_ang) >= -0.08 else m_bell
            f.smooth = True
            _set_uv(f, uv_layer, [(us[i], v0), (us[i], v1), (us[i + 1], v1), (us[i + 1], v0)])

    # Cap snout & peduncle cleanly
    f_tail = bm.faces.new(list(reversed(rings[0])))
    f_tail.material_index = m_dors
    f_tail.smooth = False
    f_mouth = bm.faces.new(rings[-1])
    f_mouth.material_index = m_bell
    f_mouth.smooth = False

    # 2-lobe forked / lunate / rounded Caudal Tail fin
    yb_tail = math.sin((-1.0 + 0.4) * 2.4) * swim_bend
    t_len = tail_spread * 1.05
    t_root = [
        Vector((-hl * 0.94, yb_tail, height * 0.13)),
        Vector((-hl * 0.96, yb_tail, height * 0.04)),
        Vector((-hl * 0.96, yb_tail, -height * 0.04)),
        Vector((-hl * 0.94, yb_tail, -height * 0.13)),
    ]
    notch_x = -hl - t_len * (1.0 - tail_fork)
    t_tip = [
        Vector((-hl - t_len, yb_tail * 1.35, tail_spread * 0.72)),
        Vector((notch_x, yb_tail * 1.25, tail_spread * 0.16)),
        Vector((notch_x, yb_tail * 1.25, -tail_spread * 0.16)),
        Vector((-hl - t_len, yb_tail * 1.35, -tail_spread * 0.72)),
    ]
    add_tapered_fin(bm, t_root, t_tip, m_fin, 0.0032, 0.0007)

    # First Dorsal Fin (swept back)
    yb_d = math.sin((0.10 + 0.4) * 2.4) * swim_bend
    d_h = height * dorsal_height
    add_tapered_fin(
        bm,
        [Vector((-hl * 0.16, yb_d, height * 0.48)), Vector((hl * 0.08, yb_d, height * 0.52)), Vector((hl * 0.34, yb_d, height * 0.49))],
        [Vector((-hl * 0.28, yb_d, height * 0.48 + d_h * 0.52)), Vector((-hl * 0.06, yb_d, height * 0.52 + d_h)), Vector((hl * 0.20, yb_d, height * 0.49 + d_h * 0.85))],
        m_fin, 0.0028, 0.0006,
    )

    # Second Dorsal / Adipose Fin
    if has_second_dorsal:
        yb_d2 = math.sin((-0.52 + 0.4) * 2.4) * swim_bend
        add_tapered_fin(
            bm,
            [Vector((-hl * 0.64, yb_d2, height * 0.28)), Vector((-hl * 0.42, yb_d2, height * 0.38))],
            [Vector((-hl * 0.72, yb_d2, height * 0.46)), Vector((-hl * 0.52, yb_d2, height * 0.62))],
            m_fin, 0.0022, 0.0006,
        )

    # Anal Fin
    add_tapered_fin(
        bm,
        [Vector((-hl * 0.62, yb_d, -height * 0.26)), Vector((-hl * 0.30, yb_d, -height * 0.40))],
        [Vector((-hl * 0.72, yb_d, -height * 0.48)), Vector((-hl * 0.44, yb_d, -height * 0.68))],
        m_fin, 0.0022, 0.0006,
    )

    # Paired Swept Pectoral & Pelvic Fins + Convex Glossy Eyes
    yb_head = math.sin((0.72 + 0.4) * 2.4) * swim_bend
    for sy in (-1.0, 1.0):
        yb_p = math.sin((0.46 + 0.4) * 2.4) * swim_bend
        add_tapered_fin(
            bm,
            [Vector((hl * 0.48, yb_p + sy * width * 0.44, -height * 0.08)), Vector((hl * 0.36, yb_p + sy * width * 0.46, -height * 0.20))],
            [Vector((hl * 0.14, yb_p + sy * width * 1.18, -height * 0.16)), Vector((hl * 0.16, yb_p + sy * width * 0.96, -height * 0.34))],
            m_fin, 0.0022, 0.0006,
        )
        add_tapered_fin(
            bm,
            [Vector((hl * 0.24, yb_p + sy * width * 0.24, -height * 0.42)), Vector((hl * 0.08, yb_p + sy * width * 0.24, -height * 0.44))],
            [Vector((hl * 0.04, yb_p + sy * width * 0.56, -height * 0.64)), Vector((-hl * 0.06, yb_p + sy * width * 0.48, -height * 0.68))],
            m_fin, 0.0018, 0.0006,
        )
        add_fish_eye(
            bm,
            Vector((hl * 0.72, yb_head + sy * width * 0.33, height * 0.14)),
            radius=max(0.0065, height * 0.11),
            out_dir=Vector((0.28, sy * 0.94, 0.16)),
            mat_idx=m_eye,
        )

    # Bill / Snout (Swordfish, Barracuda, Catfish whisker feelers)
    if snout_len > 0.002:
        m_sn = mat_slot(obj, snout_mat if snout_mat else dorsal_mat)
        add_swept_tube(
            bm,
            [Vector((hl * 0.90, yb_head, -height * 0.02)), Vector((hl + snout_len, yb_head, 0.002))],
            [width * 0.11, 0.0022],
            [height * 0.09, 0.0018],
            m_sn,
            segs=6,
        )

    if spiky:
        for i in range(7):
            frac = i / 6.0
            rx = hl * (0.42 - frac * 0.68)
            base_z = height * (0.46 - abs(frac - 0.35) * 0.14)
            tip_x = rx - hl * (0.14 + frac * 0.22)
            tip_z = base_z + height * (0.58 + 0.18 * math.sin(frac * math.pi))
            add_spiky_fin_ray(bm, Vector((rx, yb_d, base_z)), Vector((tip_x, yb_d, tip_z)), 0.0036, m_fin)


def build_flatfish(obj: bpy.types.Object, bm: bmesh.types.BMesh, dorsal_mat: str, fin_mat: str, length: float = 0.28, width: float = 0.135) -> None:
    uv_layer = _ensure_uv(bm)
    m_d = mat_slot(obj, dorsal_mat)
    m_b = mat_slot(obj, "Mat_PBR_ProduceCream")
    m_f = mat_slot(obj, fin_mat)
    m_eye = mat_slot(obj, "Mat_PBR_FishEyeGloss")
    hl = length * 0.5
    thick = 0.026
    stations = [(-1.0, 0.12), (-0.75, 0.34), (-0.42, 0.72), (-0.06, 0.98), (0.30, 0.92), (0.64, 0.62), (0.86, 0.32), (1.0, 0.10)]
    segs = 12
    rings = []
    for t, wf in stations:
        ring = []
        for s in range(segs):
            a = (s / float(segs)) * math.tau
            ca, sa = math.cos(a), math.sin(a)
            ring.append(bm.verts.new(Vector((t * hl, ca * width * 0.5 * wf, sa * thick * 0.5 * (0.55 + 0.45 * wf)))))
        rings.append(ring)
    for i in range(len(rings) - 1):
        u0, u1 = i / float(len(rings) - 1), (i + 1) / float(len(rings) - 1)
        for s in range(segs):
            sn = (s + 1) % segs
            f = bm.faces.new((rings[i][s], rings[i][sn], rings[i + 1][sn], rings[i + 1][s]))
            f.material_index = m_d if math.sin(((s + 0.5) / segs) * math.tau) >= 0.0 else m_b
            f.smooth = True
            _set_uv(f, uv_layer, [(u0, s / segs), (u0, (s + 1) / segs), (u1, (s + 1) / segs), (u1, s / segs)])
    bm.faces.new(list(reversed(rings[0]))).material_index = m_d
    bm.faces.new(rings[-1]).material_index = m_b
    # Continuous left/right dorsal-anal fringe fins
    for sy in (-1.0, 1.0):
        roots = [Vector((t * hl, sy * width * 0.48 * wf, 0.0)) for t, wf in stations[1:-1]]
        tips = [Vector((t * hl, sy * (width * 0.48 * wf + 0.022), 0.0)) for t, wf in stations[1:-1]]
        add_tapered_fin(bm, roots, tips, m_f, 0.0024, 0.0007)
    # Fan tail
    add_tapered_fin(
        bm,
        [Vector((-hl * 0.94, 0.014, 0.0)), Vector((-hl * 0.94, 0.0, 0.0)), Vector((-hl * 0.94, -0.014, 0.0))],
        [Vector((-hl - 0.054, 0.044, 0.0)), Vector((-hl - 0.060, 0.0, 0.0)), Vector((-hl - 0.054, -0.044, 0.0))],
        m_f, 0.0026, 0.0007,
    )
    # Both eyes migrated to upper ocular side!
    add_fish_eye(bm, Vector((hl * 0.56, 0.014, thick * 0.42)), 0.0085, Vector((0.18, 0.10, 0.97)), m_eye)
    add_fish_eye(bm, Vector((hl * 0.68, -0.012, thick * 0.42)), 0.0085, Vector((0.20, -0.10, 0.97)), m_eye)


def build_eel_ribbon(obj: bpy.types.Object, bm: bmesh.types.BMesh, body_mat: str, fin_mat: str, crest_mat: str, length: float = 0.40, thickness: float = 0.028, oarfish: bool = False) -> None:
    m_b = mat_slot(obj, body_mat)
    m_f = mat_slot(obj, fin_mat)
    m_c = mat_slot(obj, crest_mat)
    m_eye = mat_slot(obj, "Mat_PBR_FishEyeGloss")
    n = 12
    pts = [Vector((-length * 0.5 + (i / float(n - 1)) * length, math.sin(i * 0.85) * 0.058, math.cos(i * 0.55) * 0.010)) for i in range(n)]
    rxs = [thickness * (0.28 + 0.72 * math.sin((i / float(n - 1)) * math.pi * 0.88)) * (0.65 if oarfish else 1.0) for i in range(n)]
    rzs = [r * (2.1 if oarfish else 1.25) for r in rxs]
    add_swept_tube(bm, pts, rxs, rzs, m_b, segs=8, smooth=True)
    # Continuous ribbon dorsal crest
    roots = [pts[i] + Vector((0.0, 0.0, rzs[i] * 0.85)) for i in range(n - 1)]
    tips = [pts[i] + Vector((0.0, 0.0, rzs[i] * 1.95 + (0.018 if (oarfish and i >= n - 3) else 0.0))) for i in range(n - 1)]
    add_tapered_fin(bm, roots, tips, m_f, 0.0024, 0.0006)
    head_p = pts[-1]
    if oarfish:
        add_spiky_fin_ray(bm, head_p + Vector((0.0, 0.0, rzs[-1] * 0.8)), head_p + Vector((-0.028, 0.0, rzs[-1] + 0.058)), 0.004, m_c)
        add_spiky_fin_ray(bm, head_p + Vector((-0.008, 0.0, rzs[-1] * 0.8)), head_p + Vector((-0.048, 0.0, rzs[-1] + 0.046)), 0.0035, m_c)
    for sy in (-1.0, 1.0):
        add_fish_eye(bm, head_p + Vector((0.002, sy * rxs[-1] * 0.85, rzs[-1] * 0.35)), 0.007, Vector((0.3, sy * 0.9, 0.2)), m_eye)


def build_puffer(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_d = mat_slot(obj, "Mat_PBR_FishSpottedSkin")
    m_b = mat_slot(obj, "Mat_PBR_ProduceCream")
    m_f = mat_slot(obj, "Mat_PBR_ProduceYellow")
    m_eye = mat_slot(obj, "Mat_PBR_FishEyeGloss")
    prev = set(bm.faces)
    add_ellipsoid(bm, Vector((0, 0, 0)), Vector((0.078, 0.068, 0.064)), Euler((0, 0, 0)), m_d, subdiv=2)
    new_f = [f for f in bm.faces if f not in prev]
    for f in new_f:
        if f.calc_center_median().z < -0.014:
            f.material_index = m_b
    _assign_spherical_uv(bm, new_f, Vector((0, 0, 0)), 1.6, 1.2)
    add_tapered_fin(
        bm,
        [Vector((-0.070, 0, 0.012)), Vector((-0.070, 0, -0.012))],
        [Vector((-0.118, 0, 0.036)), Vector((-0.118, 0, -0.036))],
        m_f, 0.0026, 0.0007,
    )
    for sy in (-1.0, 1.0):
        add_tapered_fin(bm, [Vector((0.015, sy * 0.056, -0.002)), Vector((-0.005, sy * 0.056, -0.016))], [Vector((-0.008, sy * 0.095, -0.008)), Vector((-0.022, sy * 0.088, -0.026))], m_f, 0.002, 0.0006)
        add_fish_eye(bm, Vector((0.048, sy * 0.044, 0.024)), 0.010, Vector((0.55, sy * 0.78, 0.25)), m_eye)
    dirs = [
        Vector((0.4, 0.85, 0.3)), Vector((0.4, -0.85, 0.3)), Vector((-0.4, 0.85, 0.2)), Vector((-0.4, -0.85, 0.2)),
        Vector((0.2, 0.4, 0.88)), Vector((-0.2, -0.4, 0.88)), Vector((0.5, -0.2, 0.82)), Vector((-0.5, 0.2, 0.82)),
        Vector((0.0, 0.72, -0.68)), Vector((0.0, -0.72, -0.68)), Vector((0.65, 0.52, -0.5)), Vector((-0.65, -0.52, -0.5)),
        Vector((0.0, 0.0, 0.98)), Vector((-0.78, 0.0, 0.58)),
    ]
    for d in dirs:
        dn = d.normalized()
        add_spiky_fin_ray(bm, dn * 0.054, dn * 0.086, 0.0042, m_b)


def build_angler(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_b = mat_slot(obj, "Mat_PBR_CephalopodWetSkin")
    m_f = mat_slot(obj, "Mat_PBR_ObsidianGlass")
    m_lure = mat_slot(obj, "Mat_PBR_CrystalConduit")
    m_tooth = mat_slot(obj, "Mat_PBR_ProduceCream")
    m_eye = mat_slot(obj, "Mat_PBR_FishEyeGloss")
    prev = set(bm.faces)
    add_ellipsoid(bm, Vector((0.018, 0, 0.0)), Vector((0.095, 0.068, 0.064)), Euler((0, -0.1, 0)), m_b, subdiv=2)
    add_swept_tube(bm, [Vector((-0.04, 0, 0)), Vector((-0.11, 0, 0.004))], [0.042, 0.014], [0.044, 0.018], m_b, segs=8)
    _assign_spherical_uv(bm, [f for f in bm.faces if f not in prev], Vector((0, 0, 0)), 1.5, 1.2)
    add_tapered_fin(bm, [Vector((-0.105, 0, 0.016)), Vector((-0.105, 0, -0.016))], [Vector((-0.156, 0, 0.042)), Vector((-0.156, 0, -0.042))], m_f, 0.0028, 0.0007)
    # Bioluminescent illicium stalk + glowing esca bulb
    add_swept_tube(bm, [Vector((0.050, 0, 0.052)), Vector((0.095, 0, 0.112)), Vector((0.145, 0, 0.072))], [0.004, 0.003, 0.0025], [0.004, 0.003, 0.0025], m_f, segs=5)
    add_ellipsoid(bm, Vector((0.150, 0, 0.064)), Vector((0.017, 0.015, 0.017)), Euler((0, 0, 0)), m_lure, subdiv=1)
    # Curved lower jaw teeth
    for k in range(5):
        ty = (k - 2) * 0.018
        add_spiky_fin_ray(bm, Vector((0.098, ty, -0.032)), Vector((0.108, ty * 0.9, -0.004)), 0.0035, m_tooth)
    for sy in (-1.0, 1.0):
        add_fish_eye(bm, Vector((0.066, sy * 0.048, 0.026)), 0.0085, Vector((0.45, sy * 0.85, 0.25)), m_eye)


def build_crustacean_tail(obj: bpy.types.Object, bm: bmesh.types.BMesh, body_mat: str, trim_mat: str, length: float = 0.28, lobster: bool = False) -> None:
    m_b = mat_slot(obj, body_mat)
    m_t = mat_slot(obj, trim_mat)
    m_eye = mat_slot(obj, "Mat_PBR_FishEyeGloss")
    sc = 1.32 if lobster else 1.0
    # Sculpted curved carapace + 5 distinct overlapping abdominal somite rings
    pts = [
        Vector((-length * 0.44, 0, -0.014)),
        Vector((-length * 0.28, 0, 0.006)),
        Vector((-length * 0.12, 0, 0.018)),
        Vector((length * 0.04, 0, 0.022)),
        Vector((length * 0.22, 0, 0.014)),
        Vector((length * 0.40, 0, -0.002)),
    ]
    rxs = [0.016 * sc, 0.024 * sc, 0.029 * sc, 0.033 * sc, 0.032 * sc, 0.018 * sc]
    rzs = [0.013 * sc, 0.021 * sc, 0.026 * sc, 0.030 * sc, 0.028 * sc, 0.016 * sc]
    add_swept_tube(bm, pts, rxs, rzs, m_b, segs=10, smooth=True)
    # 5-lobe fanned tail uropods
    for k in range(5):
        ang = (k - 2) * 0.36
        base = pts[0]
        tip = base + Vector((-math.cos(ang) * 0.056 * sc, math.sin(ang) * 0.052 * sc, -0.012))
        add_tapered_fin(bm, [base + Vector((0, 0.008 * sc, 0)), base + Vector((0, -0.008 * sc, 0))], [tip + Vector((0, 0.014 * sc, 0)), tip + Vector((0, -0.014 * sc, 0))], m_t, 0.0026, 0.0007)
    for sy in (-1.0, 1.0):
        # Sweeping tapered antennae
        add_swept_tube(bm, [Vector((length * 0.36, sy * 0.016, 0.004)), Vector((length * 0.56, sy * 0.068, 0.018)), Vector((length * 0.72, sy * 0.095, -0.004))], [0.0032, 0.0018, 0.0008], [0.0032, 0.0018, 0.0008], m_t, segs=4)
        add_fish_eye(bm, Vector((length * 0.36, sy * 0.016 * sc, 0.020 * sc)), 0.0075, Vector((0.5, sy * 0.7, 0.5)), m_eye)
        if lobster:
            # Asymmetric heavy pincer claw
            add_swept_tube(bm, [Vector((length * 0.28, sy * 0.028, 0.0)), Vector((length * 0.48, sy * 0.052, 0.0))], [0.011, 0.010], [0.011, 0.010], m_t, segs=6)
            add_ellipsoid(bm, Vector((length * 0.55, sy * 0.060, 0.002)), Vector((0.044, 0.024, 0.019)), Euler((0, 0, sy * -0.35)), m_b, subdiv=1)
        for lg in range(3):
            lx = -0.03 + lg * 0.045
            add_swept_tube(bm, [Vector((lx, sy * 0.022 * sc, 0.0)), Vector((lx - 0.010, sy * 0.052 * sc, -0.030))], [0.0045, 0.0025], [0.0045, 0.0025], m_t, segs=5)


def build_king_crab(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_s = mat_slot(obj, "Mat_PBR_CrustaceanShell")
    m_l = mat_slot(obj, "Mat_PBR_ProduceRed")
    m_eye = mat_slot(obj, "Mat_PBR_FishEyeGloss")
    prev = set(bm.faces)
    add_ellipsoid(bm, Vector((0, 0, 0.012)), Vector((0.082, 0.074, 0.036)), Euler((0, 0, 0)), m_s, subdiv=2)
    _assign_spherical_uv(bm, [f for f in bm.faces if f not in prev], Vector((0, 0, 0)), 1.6, 1.4)
    for sy in (-1.0, 1.0):
        # Hinged pincer arm + crusher claw
        add_swept_tube(bm, [Vector((0.045, sy * 0.055, 0.002)), Vector((0.105, sy * 0.086, 0.012)), Vector((0.136, sy * 0.050, 0.008))], [0.014, 0.020, 0.010], [0.012, 0.018, 0.010], m_l, segs=7)
        add_fish_eye(bm, Vector((0.074, sy * 0.022, 0.030)), 0.0075, Vector((0.65, sy * 0.45, 0.55)), m_eye)
        for k in range(3):
            ang = 0.35 + k * 0.52
            p0 = Vector((math.cos(ang + 1.1) * 0.056, sy * 0.056, 0.004))
            p1 = Vector((p0.x - 0.032, sy * 0.118, 0.014))
            p2 = Vector((p0.x - 0.048, sy * 0.148, -0.026))
            add_swept_tube(bm, [p0, p1, p2], [0.010, 0.007, 0.004], [0.010, 0.007, 0.004], m_l, segs=5)


def build_cephalopod(obj: bpy.types.Object, bm: bmesh.types.BMesh, body_mat: str, under_mat: str, squid: bool = False) -> None:
    m_b = mat_slot(obj, body_mat)
    m_u = mat_slot(obj, under_mat)
    m_eye = mat_slot(obj, "Mat_PBR_FishEyeGloss")
    if squid:
        add_swept_tube(bm, [Vector((-0.04, 0, 0.01)), Vector((0.08, 0, 0.015)), Vector((0.18, 0, 0.01))], [0.040, 0.048, 0.010], [0.034, 0.040, 0.009], m_b, segs=10)
        for sy in (-1.0, 1.0):
            add_tapered_fin(bm, [Vector((0.07, sy * 0.030, 0.012)), Vector((0.16, sy * 0.014, 0.012))], [Vector((0.11, sy * 0.072, 0.012)), Vector((0.175, sy * 0.032, 0.012))], m_u, 0.0024, 0.0007)
            add_fish_eye(bm, Vector((-0.016, sy * 0.032, 0.018)), 0.009, Vector((-0.2, sy * 0.9, 0.3)), m_eye)
        for i in range(6):
            sy = (i - 2.5) * 0.018
            ext = 0.055 if i in (0, 5) else 0.0
            add_swept_tube(bm, [Vector((-0.03, sy * 0.65, 0.0)), Vector((-0.11, sy * 1.15, -0.008)), Vector((-0.16 - ext, sy * 1.35, 0.004))], [0.010, 0.006, 0.003], [0.010, 0.006, 0.003], m_u, segs=5)
    else:
        prev = set(bm.faces)
        add_ellipsoid(bm, Vector((0, 0, 0.046)), Vector((0.062, 0.058, 0.052)), Euler((0.2, 0, 0)), m_b, subdiv=2)
        _assign_spherical_uv(bm, [f for f in bm.faces if f not in prev], Vector((0, 0, 0.046)), 1.6, 1.4)
        for sy in (-1.0, 1.0):
            add_fish_eye(bm, Vector((0.038, sy * 0.038, 0.028)), 0.0095, Vector((0.55, sy * 0.78, 0.25)), m_eye)
        for i in range(8):
            a = (i / 8.0) * math.tau
            pts = [
                Vector((math.cos(a) * 0.032, math.sin(a) * 0.032, 0.010)),
                Vector((math.cos(a + 0.24) * 0.092, math.sin(a + 0.24) * 0.092, -0.012)),
                Vector((math.cos(a + 0.62) * 0.125, math.sin(a + 0.62) * 0.125, 0.006)),
            ]
            add_swept_tube(bm, pts, [0.014, 0.0095, 0.004], [0.012, 0.0085, 0.004], m_b if i % 2 == 0 else m_u, segs=6)


def build_bivalve_shell(obj: bpy.types.Object, bm: bmesh.types.BMesh, outer_mat: str, inner_mat: str, mode: str = "oyster") -> None:
    m_o = mat_slot(obj, outer_mat)
    m_i = mat_slot(obj, inner_mat)
    if mode == "abalone":
        prev = set(bm.faces)
        add_ellipsoid(bm, Vector((0, 0, 0)), Vector((0.095, 0.068, 0.030)), Euler((0, 0, 0.2)), m_o, subdiv=3)
        add_ellipsoid(bm, Vector((0.018, 0.008, 0.016)), Vector((0.056, 0.044, 0.018)), Euler((0, 0, 0.3)), m_i, subdiv=2)
        for k in range(5):
            a = 0.25 + k * 0.36
            add_ellipsoid(bm, Vector((-0.018 + math.cos(a) * 0.046, math.sin(a) * 0.032, 0.022)), Vector((0.009, 0.008, 0.007)), Euler((0, 0, 0)), m_i, subdiv=1)
        _assign_spherical_uv(bm, [f for f in bm.faces if f not in prev], Vector((0, 0, 0)), 1.4, 1.4)
        return
    sx = 0.120 if mode in ("mussel", "razor") else (0.090 if mode in ("scallop", "clam") else 0.084)
    sy = 0.036 if mode == "razor" else (0.044 if mode == "mussel" else (0.096 if mode in ("scallop", "clam") else 0.070))
    rib_amp = 0.006 if mode in ("scallop", "clam") else (0.003 if mode == "oyster" else 0.002)
    rib_cnt = 9 if mode == "scallop" else (6 if mode == "clam" else (7 if mode == "oyster" else 4))
    for half_z, tilt in ((-0.011, 0.08), (0.016, -0.18)):
        prev = set(bm.faces)
        res = bmesh.ops.create_icosphere(bm, subdivisions=3, radius=1.0)
        rm = Euler((tilt, 0, 0)).to_matrix()
        for v in res["verts"]:
            ang = math.atan2(v.co.y, v.co.x)
            rib = rib_amp * math.cos(rib_cnt * ang) * max(0.0, 1.0 - abs(v.co.z))
            v.co = Vector((0, 0, half_z)) + rm @ Vector((v.co.x * sx, v.co.y * sy, v.co.z * 0.024 + rib))
        nf = [f for f in bm.faces if f not in prev]
        for f in nf:
            f.material_index = m_o
            f.smooth = True
        _assign_spherical_uv(bm, nf, Vector((0, 0, half_z)), 1.5, 1.5)
    add_ellipsoid(bm, Vector((0, -0.006, 0.005)), Vector((sx * 0.60, sy * 0.56, 0.014)), Euler((0, 0, 0)), m_i, subdiv=1)


def build_sea_urchin(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_b = mat_slot(obj, "Mat_PBR_ProducePurple")
    m_s = mat_slot(obj, "Mat_PBR_ObsidianGlass")
    add_ellipsoid(bm, Vector((0, 0, 0)), Vector((0.068, 0.066, 0.044)), Euler((0, 0, 0)), m_b, subdiv=3)
    dirs = [
        Vector((1, 0, 0.25)), Vector((-1, 0, 0.25)), Vector((0, 1, 0.25)), Vector((0, -1, 0.25)),
        Vector((0.7, 0.7, 0.35)), Vector((-0.7, 0.7, 0.35)), Vector((0.7, -0.7, 0.35)), Vector((-0.7, -0.7, 0.35)),
        Vector((0.45, 0.22, 0.85)), Vector((-0.45, -0.22, 0.85)), Vector((0.12, -0.52, 0.84)), Vector((-0.22, 0.52, 0.84)),
        Vector((0.88, -0.35, 0.30)), Vector((-0.88, 0.35, 0.30)), Vector((0.35, 0.88, 0.30)), Vector((-0.35, -0.88, 0.30)),
    ]
    for d in dirs:
        dn = d.normalized()
        add_spiky_fin_ray(bm, dn * 0.042, dn * 0.112, 0.0058, m_s)


def build_sea_cucumber(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_b = mat_slot(obj, "Mat_PBR_CephalopodWetSkin")
    m_n = mat_slot(obj, "Mat_PBR_LeafDeep")
    pts = [Vector((-0.11 + i * 0.036, math.sin(i * 0.9) * 0.012, math.sin(i * 0.5) * 0.011)) for i in range(7)]
    rxs = [0.020, 0.029, 0.034, 0.035, 0.034, 0.028, 0.018]
    rzs = [r * 0.84 for r in rxs]
    add_swept_tube(bm, pts, rxs, rzs, m_b, segs=12)
    for x in (-0.07, -0.035, 0.0, 0.035, 0.07):
        for sy in (-1.0, 1.0):
            add_ellipsoid(bm, Vector((x, sy * 0.025, 0.020)), Vector((0.009, 0.008, 0.009)), Euler((0, 0, 0)), m_n, subdiv=1)


def build_seaweed_frond(obj: bpy.types.Object, bm: bmesh.types.BMesh, main_mat: str, trim_mat: str, mode: str = "kelp") -> None:
    m1 = mat_slot(obj, main_mat)
    m2 = mat_slot(obj, trim_mat)
    if mode == "nori":
        for i in range(6):
            y_off = i * 0.004 - 0.010
            z_off = i * 0.008 - 0.020
            roots = [Vector((-0.088 + j * 0.025, -0.068 + y_off, z_off + math.sin(j * 1.1 + i) * 0.003)) for j in range(8)]
            tips = [Vector((-0.085 + j * 0.025, 0.068 + y_off, z_off + math.cos(j * 1.0 + i) * 0.004)) for j in range(8)]
            add_tapered_fin(bm, roots, tips, m1 if i % 2 == 0 else m2, 0.0026, 0.0022)
        return
    if mode == "grapes":
        add_swept_tube(bm, [Vector((-0.09, 0, -0.01)), Vector((0.0, 0.01, 0.0)), Vector((0.09, -0.01, 0.005))], [0.007, 0.006, 0.004], [0.007, 0.006, 0.004], m2, segs=6)
        for i in range(14):
            t = i / 13.0
            a = i * 1.4
            p = Vector((-0.075 + t * 0.15, math.cos(a) * 0.030, math.sin(a) * 0.024 + 0.008))
            add_ellipsoid(bm, p, Vector((0.016, 0.016, 0.016)), Euler((0, 0, 0)), m1, subdiv=1)
        return
    for k in range(5):
        oy = (k - 2.0) * 0.028
        roots = [Vector((-0.14 + i * 0.035, oy + math.sin(i * 0.9 + k) * 0.016, math.cos(i * 0.7 + k) * 0.008)) for i in range(9)]
        tips = [r + Vector((0.0, 0.028 * (1.0 - abs(i - 4) * 0.14), 0.006 * math.sin(i * 1.3))) for i, r in enumerate(roots)]
        add_tapered_fin(bm, roots, tips, m1 if k % 2 == 0 else m2, 0.0028, 0.0009)


def build_caviar_tin(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_tin = mat_slot(obj, "Mat_PBR_MetalGold")
    m_rim = mat_slot(obj, "Mat_PBR_MetalBronze")
    m_egg = mat_slot(obj, "Mat_PBR_ProduceYellow")
    add_cylinder(bm, Vector((0, 0, -0.010)), 0.072, 0.074, 0.044, Euler((0, 0, 0)), m_tin, segs=18, cap_mat=m_rim)
    for i in range(13):
        r = 0.0 if i == 0 else (0.026 if i < 6 else 0.050)
        a = i * 1.15
        add_ellipsoid(bm, Vector((math.cos(a) * r, math.sin(a) * r, 0.016)), Vector((0.014, 0.014, 0.011)), Euler((0, 0, 0)), m_egg, subdiv=1)


BUILDERS = {
    # 1. Coastal & Lagoon (10)
    "SilverSardine": lambda o, bm: build_anatomical_fish(o, bm, "Mat_PBR_FishSilverScale", "Mat_PBR_MetalSilver", "Mat_PBR_FishSilverScale", 0.24, 0.068, 0.030, 0.048, tail_fork=0.70, dorsal_height=0.38),
    "CoastalMackerel": lambda o, bm: build_anatomical_fish(o, bm, "Mat_PBR_FishReefStripe", "Mat_PBR_FishSilverScale", "Mat_PBR_MetalSteel", 0.28, 0.078, 0.038, 0.058, tail_fork=0.75, dorsal_height=0.40),
    "SandFlounder": lambda o, bm: build_flatfish(o, bm, "Mat_PBR_FishSpottedSkin", "Mat_PBR_ProduceCream", 0.27, 0.125),
    "LagoonBream": lambda o, bm: build_anatomical_fish(o, bm, "Mat_PBR_FishSilverScale", "Mat_PBR_ProduceCream", "Mat_PBR_LeafSage", 0.26, 0.106, 0.044, 0.058, tail_fork=0.60, dorsal_height=0.44),
    "SpottedMullet": lambda o, bm: build_anatomical_fish(o, bm, "Mat_PBR_FishSpottedSkin", "Mat_PBR_FishSilverScale", "Mat_PBR_StoneFlint", 0.27, 0.076, 0.038, 0.054, tail_fork=0.66),
    "GoldenSnapper": lambda o, bm: build_anatomical_fish(o, bm, "Mat_PBR_ProducePeach", "Mat_PBR_FishSilverScale", "Mat_PBR_MetalGold", 0.29, 0.106, 0.046, 0.064, tail_fork=0.58, dorsal_height=0.46),
    "SeaBass": lambda o, bm: build_anatomical_fish(o, bm, "Mat_PBR_FishSilverScale", "Mat_PBR_ProduceCream", "Mat_PBR_LeafSage", 0.31, 0.098, 0.046, 0.062, tail_fork=0.52),
    "RedGrouper": lambda o, bm: build_anatomical_fish(o, bm, "Mat_PBR_FishSpottedSkin", "Mat_PBR_ProduceOrange", "Mat_PBR_ProduceRed", 0.30, 0.112, 0.052, 0.054, tail_fork=0.22),
    "EmeraldCatfish": lambda o, bm: build_anatomical_fish(o, bm, "Mat_PBR_LeafFresh", "Mat_PBR_LeafSage", "Mat_PBR_LeafDeep", 0.30, 0.088, 0.052, 0.052, tail_fork=0.38, snout_len=0.038, snout_mat="Mat_PBR_ProduceYellow"),
    "TidepoolGoby": lambda o, bm: build_anatomical_fish(o, bm, "Mat_PBR_FishSpottedSkin", "Mat_PBR_LeafWheat", "Mat_PBR_ProduceCopper", 0.22, 0.074, 0.038, 0.044, tail_fork=0.18),
    # 2. Coral Reef (10)
    "ReefParrotfish": lambda o, bm: build_anatomical_fish(o, bm, "Mat_PBR_CrystalConduit", "Mat_PBR_FishReefStripe", "Mat_PBR_PetalPink", 0.28, 0.104, 0.044, 0.060, tail_fork=0.34),
    "BlueTang": lambda o, bm: build_anatomical_fish(o, bm, "Mat_PBR_FishReefStripe", "Mat_PBR_FishSilverScale", "Mat_PBR_ProduceYellow", 0.24, 0.118, 0.036, 0.056, tail_fork=0.68, dorsal_height=0.42),
    "ClownWrasse": lambda o, bm: build_anatomical_fish(o, bm, "Mat_PBR_FishReefStripe", "Mat_PBR_ProduceOrange", "Mat_PBR_PetalWhite", 0.26, 0.094, 0.042, 0.054, tail_fork=0.24),
    "Lionfish": lambda o, bm: build_anatomical_fish(o, bm, "Mat_PBR_FishReefStripe", "Mat_PBR_ProduceRed", "Mat_PBR_PetalWhite", 0.25, 0.104, 0.042, 0.064, tail_fork=0.16, dorsal_height=0.62, spiky=True),
    "MorayEel": lambda o, bm: build_eel_ribbon(o, bm, "Mat_PBR_CephalopodWetSkin", "Mat_PBR_ProduceYellow", "Mat_PBR_LeafFresh", 0.40, 0.030, oarfish=False),
    "StripedTriggerfish": lambda o, bm: build_anatomical_fish(o, bm, "Mat_PBR_FishReefStripe", "Mat_PBR_ProduceYellow", "Mat_PBR_ProduceOrange", 0.25, 0.120, 0.038, 0.054, tail_fork=0.46),
    "CoralGrouper": lambda o, bm: build_anatomical_fish(o, bm, "Mat_PBR_FishSpottedSkin", "Mat_PBR_PetalPink", "Mat_PBR_ProduceRed", 0.29, 0.108, 0.048, 0.056, tail_fork=0.22),
    "SpottedPuffer": build_puffer,
    "BarredBarracuda": lambda o, bm: build_anatomical_fish(o, bm, "Mat_PBR_FishReefStripe", "Mat_PBR_FishSilverScale", "Mat_PBR_StoneFlint", 0.36, 0.072, 0.038, 0.068, tail_fork=0.78, snout_len=0.048),
    "SunsetAngelfish": lambda o, bm: build_anatomical_fish(o, bm, "Mat_PBR_FishReefStripe", "Mat_PBR_ProduceOrange", "Mat_PBR_PetalGold", 0.24, 0.130, 0.032, 0.062, tail_fork=0.38, dorsal_height=0.68),
    # 3. Deep Sea & Night (10)
    "BluefinTuna": lambda o, bm: build_anatomical_fish(o, bm, "Mat_PBR_FishSilverScale", "Mat_PBR_MetalSilver", "Mat_PBR_MetalGold", 0.35, 0.114, 0.060, 0.078, tail_fork=0.82, dorsal_height=0.46),
    "IslandSalmon": lambda o, bm: build_anatomical_fish(o, bm, "Mat_PBR_FishSpottedSkin", "Mat_PBR_FishSilverScale", "Mat_PBR_ProducePeach", 0.33, 0.094, 0.048, 0.062, tail_fork=0.62),
    "SilverSwordfish": lambda o, bm: build_anatomical_fish(o, bm, "Mat_PBR_FishSilverScale", "Mat_PBR_MetalSilver", "Mat_PBR_MetalSteel", 0.34, 0.092, 0.046, 0.076, tail_fork=0.84, dorsal_height=0.74, snout_len=0.118, snout_mat="Mat_PBR_MetalSteel"),
    "MahiMahi": lambda o, bm: build_anatomical_fish(o, bm, "Mat_PBR_FishSilverScale", "Mat_PBR_ProduceYellow", "Mat_PBR_CrystalConduit", 0.33, 0.106, 0.044, 0.072, tail_fork=0.78, dorsal_height=0.58),
    "DeepCod": lambda o, bm: build_anatomical_fish(o, bm, "Mat_PBR_FishSpottedSkin", "Mat_PBR_ProduceCream", "Mat_PBR_LeafSage", 0.32, 0.104, 0.056, 0.058, tail_fork=0.28),
    "MoonlightLanternfish": lambda o, bm: build_anatomical_fish(o, bm, "Mat_PBR_CephalopodWetSkin", "Mat_PBR_FishSilverScale", "Mat_PBR_CrystalConduit", 0.25, 0.088, 0.042, 0.056, tail_fork=0.66),
    "ObsidianSquid": lambda o, bm: build_cephalopod(o, bm, "Mat_PBR_CephalopodWetSkin", "Mat_PBR_ObsidianGlass", squid=True),
    "KingHalibut": lambda o, bm: build_flatfish(o, bm, "Mat_PBR_FishSpottedSkin", "Mat_PBR_StoneFlint", 0.32, 0.148),
    "AbyssalAngler": build_angler,
    "CrimsonOarfish": lambda o, bm: build_eel_ribbon(o, bm, "Mat_PBR_FishSilverScale", "Mat_PBR_ProduceRed", "Mat_PBR_ProduceRed", 0.42, 0.026, oarfish=True),
    # 4. Crustaceans & Mollusks (10)
    "TigerPrawn": lambda o, bm: build_crustacean_tail(o, bm, "Mat_PBR_CrustaceanShell", "Mat_PBR_ProduceOrange", 0.26, lobster=False),
    "KingCrab": build_king_crab,
    "SpinyLobster": lambda o, bm: build_crustacean_tail(o, bm, "Mat_PBR_CrustaceanShell", "Mat_PBR_ProduceRed", 0.31, lobster=True),
    "RockOyster": lambda o, bm: build_bivalve_shell(o, bm, "Mat_PBR_StoneFlint", "Mat_PBR_ProduceCream", mode="oyster"),
    "BlueMussel": lambda o, bm: build_bivalve_shell(o, bm, "Mat_PBR_ObsidianGlass", "Mat_PBR_ProduceOrange", mode="mussel"),
    "GiantClam": lambda o, bm: build_bivalve_shell(o, bm, "Mat_PBR_ProduceCream", "Mat_PBR_CrystalConduit", mode="clam"),
    "CoastalScallop": lambda o, bm: build_bivalve_shell(o, bm, "Mat_PBR_CrustaceanShell", "Mat_PBR_PetalWhite", mode="scallop"),
    "ReefOctopus": lambda o, bm: build_cephalopod(o, bm, "Mat_PBR_CephalopodWetSkin", "Mat_PBR_PetalPink", squid=False),
    "SeaUrchin": build_sea_urchin,
    "SpottedAbalone": lambda o, bm: build_bivalve_shell(o, bm, "Mat_PBR_LeafSage", "Mat_PBR_CrystalConduit", mode="abalone"),
    # 5. Seaweed & Delicacies (10)
    "GreenKelp": lambda o, bm: build_seaweed_frond(o, bm, "Mat_PBR_LeafFresh", "Mat_PBR_LeafDeep", "kelp"),
    "NoriSheet": lambda o, bm: build_seaweed_frond(o, bm, "Mat_PBR_LeafDeep", "Mat_PBR_FoliagePine", "nori"),
    "RedDulse": lambda o, bm: build_seaweed_frond(o, bm, "Mat_PBR_BerryOrganic", "Mat_PBR_ProduceRed", "kelp"),
    "SeaGrapes": lambda o, bm: build_seaweed_frond(o, bm, "Mat_PBR_ProduceGreen", "Mat_PBR_LeafFresh", "grapes"),
    "WakameFrond": lambda o, bm: build_seaweed_frond(o, bm, "Mat_PBR_LeafSage", "Mat_PBR_LeafFresh", "kelp"),
    "SeaCucumber": build_sea_cucumber,
    "SandDollarClam": lambda o, bm: build_bivalve_shell(o, bm, "Mat_PBR_PaperParchment", "Mat_PBR_ProduceCream", mode="scallop"),
    "RazorClam": lambda o, bm: build_bivalve_shell(o, bm, "Mat_PBR_CrustaceanShell", "Mat_PBR_PaperParchment", mode="razor"),
    "MantisShrimp": lambda o, bm: build_crustacean_tail(o, bm, "Mat_PBR_CrustaceanShell", "Mat_PBR_CrystalConduit", 0.27, lobster=True),
    "GoldenCaviar": build_caviar_tin,
}


def main() -> int:
    reset_scene()
    objs = []
    for item_id, fn in BUILDERS.items():
        mesh = bpy.data.meshes.new(f"Mesh_PROP_{item_id}")
        obj = bpy.data.objects.new(f"PROP_{item_id}", mesh)
        bpy.context.collection.objects.link(obj)
        bm = bmesh.new()
        fn(obj, bm)
        tris, mats, _ = finalize_and_export(obj, bm, item_id, preserve_existing_uvs=True)
        print(f"[Batch3A] {item_id:22s} | tris={tris:4d} | mats={mats}")
        assert 220 <= tris <= 1340, f"Tri budget violation on {item_id}: {tris} (must be 220..1340)"
        objs.append((item_id, obj))

    save_and_render_sheet(
        objs,
        "PROPS_Batch3A_Seafood.blend",
        "blender_seafood_realistic_sheet.png",
        cols=10,
        cell_x=0.44,
        cell_y=0.32,
        res_x=2400,
        res_y=1400,
        cam_dist=5.4,
        lens=44.0,
        rot_deg=(18.0, -8.0, 12.0),
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
