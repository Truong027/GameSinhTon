import os
import math
import numpy as np
from PIL import Image, ImageDraw

OUT_DIR = r"e:\GameNew\EmberIsle_Unity\Assets\_Project\Art\UI"
os.makedirs(OUT_DIR, exist_ok=True)


def save_rgba(name: str, arr: np.ndarray):
    u8 = np.clip(arr * 255.0, 0, 255).astype(np.uint8)
    Image.fromarray(u8, mode="RGBA").save(os.path.join(OUT_DIR, name))


def sd_rounded_box(xx: np.ndarray, yy: np.ndarray, hw: float, hh: float, r: float) -> np.ndarray:
    qx = np.abs(xx) - (hw - r)
    qy = np.abs(yy) - (hh - r)
    out = np.sqrt(np.maximum(qx, 0.0) ** 2 + np.maximum(qy, 0.0) ** 2) + np.minimum(np.maximum(qx, qy), 0.0) - r
    return out


def make_rounded_card():
    size = 128
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32) + 0.5 - size * 0.5
    d = sd_rounded_box(xx, yy, 60.0, 60.0, 18.0)
    alpha = np.clip(0.5 - d, 0.0, 1.0)
    # Soft top-to-bottom glass sheen + delicate bright inner contour rim
    v_norm = (yy + 64.0) / 128.0
    lum = 1.0 - v_norm * 0.14
    rim = np.exp(-np.abs(d + 1.5) * 0.85) * 0.25
    rgb = np.clip(lum + rim, 0.0, 1.0)
    rgba = np.stack([rgb, np.clip(rgb + 0.02 * rim, 0.0, 1.0), np.clip(rgb + 0.04 * rim, 0.0, 1.0), alpha], axis=-1)
    save_rgba("UI_RoundedCard.png", rgba)


def make_white_fill():
    rgba = np.ones((16, 16, 4), dtype=np.float32)
    save_rgba("UI_WhiteFill.png", rgba)


def make_circle_ring(name: str):
    size = 128
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32) + 0.5 - size * 0.5
    dist = np.sqrt(xx * xx + yy * yy)
    outer, inner = 58.0, 42.0
    alpha = np.clip(outer - dist + 0.85, 0.0, 1.0) * np.clip(dist - inner + 0.85, 0.0, 1.0)
    mid = (outer + inner) * 0.5
    bevel = 1.0 - np.abs(dist - mid) / ((outer - inner) * 0.5) * 0.10
    rgba = np.stack([bevel, bevel, bevel, alpha], axis=-1)
    save_rgba(name, rgba)


def make_bar_track():
    size_x, size_y = 128, 48
    yy, xx = np.mgrid[0:size_y, 0:size_x].astype(np.float32) + 0.5
    xx -= size_x * 0.5
    yy -= size_y * 0.5
    d = sd_rounded_box(xx, yy, 61.0, 20.0, 10.0)
    alpha = np.clip(0.5 - d, 0.0, 1.0)
    # Recessed top inner shadow & subtle bottom rim
    v_norm = (yy + 20.0) / 40.0
    shade = np.clip(0.76 + v_norm * 0.24, 0.72, 1.0)
    rgba = np.stack([shade, shade, shade, alpha], axis=-1)
    save_rgba("UI_BarTrack.png", rgba)


def make_bar_fill():
    size_x, size_y = 128, 48
    yy, xx = np.mgrid[0:size_y, 0:size_x].astype(np.float32) + 0.5
    xx -= size_x * 0.5
    yy -= size_y * 0.5
    d = sd_rounded_box(xx, yy, 62.0, 21.0, 9.0)
    alpha = np.clip(0.5 - d, 0.0, 1.0)
    v_norm = np.clip((yy + 21.0) / 42.0, 0.0, 1.0)
    # Glossy top highlight band + rich solid middle + soft bottom shadow
    gloss = np.exp(-((v_norm - 0.18) ** 2) / 0.045) * 0.18
    shade = 0.90 + gloss - v_norm * 0.12
    shade = np.clip(shade, 0.75, 1.0)
    rgba = np.stack([shade, shade, shade, alpha], axis=-1)
    save_rgba("UI_BarFill.png", rgba)


def make_bar_ticks():
    size_x, size_y = 256, 32
    rgba = np.zeros((size_y, size_x, 4), dtype=np.float32)
    for frac in (0.25, 0.50, 0.75):
        cx = int(round(frac * size_x))
        rgba[3:size_y - 3, cx - 1:cx + 1, :3] = 1.0
        rgba[3:size_y - 3, cx - 1:cx + 1, 3] = 0.48
        rgba[4:size_y - 4, cx + 1:cx + 2, :3] = 0.0
        rgba[4:size_y - 4, cx + 1:cx + 2, 3] = 0.35
    save_rgba("UI_BarTicks.png", rgba)


def make_slot_frame():
    size = 128
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32) + 0.5 - size * 0.5
    d = sd_rounded_box(xx, yy, 59.0, 59.0, 14.0)
    alpha = np.clip(0.5 - d, 0.0, 1.0)
    v_norm = (yy + 64.0) / 128.0
    base = 0.88 - v_norm * 0.10
    border_glow = np.exp(-np.abs(d + 2.0) * 0.7) * 0.18
    val = np.clip(base + border_glow, 0.0, 1.0)
    rgba = np.stack([val, val, val, alpha], axis=-1)
    save_rgba("UI_SlotFrame.png", rgba)


def make_slot_selected():
    size = 128
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32) + 0.5 - size * 0.5
    d_out = sd_rounded_box(xx, yy, 60.0, 60.0, 15.0)
    d_in = sd_rounded_box(xx, yy, 54.0, 54.0, 11.0)
    ring_alpha = np.clip(0.5 - d_out, 0.0, 1.0) * np.clip(d_in + 0.5, 0.0, 1.0)
    soft_glow = np.exp(-np.abs(d_out + 2.5) * 0.45) * 0.45 * np.clip(0.5 - (d_out - 4.0), 0.0, 1.0)
    alpha = np.clip(ring_alpha + soft_glow, 0.0, 1.0)
    rgba = np.stack([np.ones_like(alpha), np.ones_like(alpha), np.ones_like(alpha), alpha], axis=-1)
    save_rgba("UI_SlotSelected.png", rgba)


def make_crosshair():
    size = 64
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32) + 0.5 - size * 0.5
    dist = np.sqrt(xx * xx + yy * yy)
    rgba = np.zeros((size, size, 4), dtype=np.float32)

    # Dark outer halo + crisp center dot
    dot_bg = np.clip(5.2 - dist, 0.0, 1.0) * 0.58
    dot_fg = np.clip(2.8 - dist, 0.0, 1.0)

    # 4 precision gap ticks
    ticks_x = (np.abs(yy) < 1.35) & (np.abs(xx) > 7.5) & (np.abs(xx) < 15.5)
    ticks_y = (np.abs(xx) < 1.35) & (np.abs(yy) > 7.5) & (np.abs(yy) < 15.5)
    ticks_bg_x = (np.abs(yy) < 2.6) & (np.abs(xx) > 6.5) & (np.abs(xx) < 16.5)
    ticks_bg_y = (np.abs(xx) < 2.6) & (np.abs(yy) > 6.5) & (np.abs(yy) < 16.5)
    fg = np.maximum(dot_fg, (ticks_x | ticks_y).astype(np.float32) * 0.92)
    bg = np.maximum(dot_bg, (ticks_bg_x | ticks_bg_y).astype(np.float32) * 0.52)

    total_a = np.clip(np.maximum(fg, bg), 0.0, 1.0)
    lum = np.where(total_a > 1e-4, fg / np.maximum(total_a, 1e-4), 1.0)
    rgba[..., 0] = lum
    rgba[..., 1] = lum
    rgba[..., 2] = lum
    rgba[..., 3] = total_a
    save_rgba("UI_Crosshair.png", rgba)


def make_compass_pointer():
    W, H = 96, 64
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dr = ImageDraw.Draw(img)
    dr.polygon([(14, 10), (82, 10), (48, 54)], fill=(255, 255, 255, 255))
    img = img.resize((48, 32), Image.Resampling.LANCZOS)
    img.save(os.path.join(OUT_DIR, "UI_CompassPointer.png"))


def draw_icon(filename: str, draw_fn):
    # Render at 256x256 and downsample to 64x64 LANCZOS for silky-smooth anti-aliased edges
    S = 256
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    dr = ImageDraw.Draw(img)
    draw_fn(dr, S)
    img = img.resize((64, 64), Image.Resampling.LANCZOS)
    img.save(os.path.join(OUT_DIR, filename))


def icon_heart(dr: ImageDraw.ImageDraw, s: int):
    dr.ellipse([36, 44, 134, 142], fill=(255, 255, 255, 255))
    dr.ellipse([122, 44, 220, 142], fill=(255, 255, 255, 255))
    dr.polygon([(40, 106), (128, 220), (216, 106), (128, 128)], fill=(255, 255, 255, 255))


def icon_stamina(dr: ImageDraw.ImageDraw, s: int):
    dr.polygon([(146, 22), (62, 138), (124, 138), (104, 234), (196, 114), (132, 114)], fill=(255, 255, 255, 255))


def icon_thirst(dr: ImageDraw.ImageDraw, s: int):
    dr.ellipse([66, 104, 190, 228], fill=(255, 255, 255, 255))
    dr.polygon([(128, 24), (70, 144), (186, 144)], fill=(255, 255, 255, 255))


def icon_warmth(dr: ImageDraw.ImageDraw, s: int):
    dr.ellipse([60, 96, 196, 226], fill=(255, 255, 255, 255))
    dr.polygon([(128, 20), (68, 148), (188, 148)], fill=(255, 255, 255, 255))
    dr.polygon([(164, 52), (128, 132), (196, 136)], fill=(255, 255, 255, 255))
    dr.ellipse([104, 142, 152, 206], fill=(0, 0, 0, 0))


def icon_food(dr: ImageDraw.ImageDraw, s: int):
    # Steaming bowl silhouette
    dr.pieslice([44, 72, 212, 218], 0, 180, fill=(255, 255, 255, 255))
    dr.rounded_rectangle([88, 208, 168, 226], radius=8, fill=(255, 255, 255, 255))
    dr.ellipse([76, 98, 180, 142], fill=(255, 255, 255, 255))
    dr.line([(96, 42), (86, 78)], fill=(255, 255, 255, 255), width=14)
    dr.line([(132, 30), (122, 74)], fill=(255, 255, 255, 255), width=14)
    dr.line([(168, 44), (158, 78)], fill=(255, 255, 255, 255), width=14)


def icon_sun(dr: ImageDraw.ImageDraw, s: int):
    dr.ellipse([78, 78, 178, 178], fill=(255, 255, 255, 255))
    for k in range(8):
        a = k * math.pi * 0.25
        x0 = 128 + math.cos(a) * 66
        y0 = 128 + math.sin(a) * 66
        x1 = 128 + math.cos(a) * 98
        y1 = 128 + math.sin(a) * 98
        dr.line([(x0, y0), (x1, y1)], fill=(255, 255, 255, 255), width=18)


def icon_moon(dr: ImageDraw.ImageDraw, s: int):
    dr.ellipse([44, 44, 212, 212], fill=(255, 255, 255, 255))
    dr.ellipse([90, 26, 232, 178], fill=(0, 0, 0, 0))


def icon_compass(dr: ImageDraw.ImageDraw, s: int):
    dr.ellipse([36, 36, 220, 220], outline=(255, 255, 255, 255), width=18)
    dr.polygon([(128, 56), (104, 128), (128, 114), (152, 128)], fill=(255, 255, 255, 255))
    dr.polygon([(128, 200), (104, 128), (128, 142), (152, 128)], fill=(255, 255, 255, 190))


def icon_cat_resource(dr: ImageDraw.ImageDraw, s: int):
    # Stacked ore/log crystal block
    dr.polygon([(128, 30), (212, 78), (212, 178), (128, 226), (44, 178), (44, 78)], fill=(255, 255, 255, 255))
    dr.line([(44, 78), (128, 126), (212, 78)], fill=(0, 0, 0, 120), width=12)
    dr.line([(128, 126), (128, 226)], fill=(0, 0, 0, 120), width=12)


def icon_cat_tool(dr: ImageDraw.ImageDraw, s: int):
    # Axe silhouette
    dr.line([(62, 208), (174, 58)], fill=(255, 255, 255, 255), width=26)
    dr.polygon([(130, 56), (212, 42), (206, 124), (144, 110)], fill=(255, 255, 255, 255))


def icon_cat_weapon(dr: ImageDraw.ImageDraw, s: int):
    # Sword silhouette
    dr.polygon([(204, 34), (180, 96), (102, 174), (80, 152), (158, 74)], fill=(255, 255, 255, 255))
    dr.line([(64, 134), (122, 192)], fill=(255, 255, 255, 255), width=22)
    dr.line([(86, 168), (44, 210)], fill=(255, 255, 255, 255), width=22)


def icon_cat_ammo(dr: ImageDraw.ImageDraw, s: int):
    # Diagonal arrow
    dr.line([(46, 210), (194, 62)], fill=(255, 255, 255, 255), width=20)
    dr.polygon([(216, 40), (148, 56), (200, 108)], fill=(255, 255, 255, 255))
    dr.polygon([(46, 210), (36, 164), (72, 184)], fill=(255, 255, 255, 255))
    dr.polygon([(46, 210), (92, 220), (72, 184)], fill=(255, 255, 255, 255))


def icon_cat_consumable(dr: ImageDraw.ImageDraw, s: int):
    # Flask / canteen silhouette
    dr.rounded_rectangle([104, 32, 152, 74], radius=8, fill=(255, 255, 255, 255))
    dr.ellipse([60, 82, 196, 224], fill=(255, 255, 255, 255))
    dr.rounded_rectangle([118, 122, 138, 186], radius=6, fill=(0, 0, 0, 120))
    dr.rounded_rectangle([96, 144, 160, 164], radius=6, fill=(0, 0, 0, 120))


def icon_cat_farming(dr: ImageDraw.ImageDraw, s: int):
    # Two-leaf sprout
    dr.line([(128, 104), (128, 222)], fill=(255, 255, 255, 255), width=20)
    dr.polygon([(128, 142), (48, 72), (62, 144)], fill=(255, 255, 255, 255))
    dr.polygon([(128, 132), (210, 56), (196, 128)], fill=(255, 255, 255, 255))


def icon_cat_relic(dr: ImageDraw.ImageDraw, s: int):
    dr.polygon([(128, 24), (204, 128), (128, 232), (52, 128)], fill=(255, 255, 255, 255))
    dr.polygon([(128, 62), (170, 128), (128, 194), (86, 128)], fill=(0, 0, 0, 90))


def icon_cat_narrative(dr: ImageDraw.ImageDraw, s: int):
    dr.rounded_rectangle([40, 48, 124, 206], radius=12, fill=(255, 255, 255, 255))
    dr.rounded_rectangle([132, 48, 216, 206], radius=12, fill=(255, 255, 255, 255))
    for y in (84, 118, 152):
        dr.line([(58, y), (108, y)], fill=(0, 0, 0, 120), width=10)
        dr.line([(148, y), (198, y)], fill=(0, 0, 0, 120), width=10)


def icon_cat_deployable(dr: ImageDraw.ImageDraw, s: int):
    # A-frame shelter / structure roof + base
    dr.polygon([(128, 38), (34, 142), (222, 142)], fill=(255, 255, 255, 255))
    dr.rounded_rectangle([58, 136, 198, 218], radius=8, fill=(255, 255, 255, 255))
    dr.rounded_rectangle([108, 156, 148, 218], radius=6, fill=(0, 0, 0, 130))


def build_all():
    make_rounded_card()
    make_white_fill()
    make_circle_ring("UI_CircleRing.png")
    make_circle_ring("UI_CircleTrack.png")
    make_bar_track()
    make_bar_fill()
    make_bar_ticks()
    make_slot_frame()
    make_slot_selected()
    make_crosshair()
    make_compass_pointer()

    draw_icon("UI_Icon_Heart.png", icon_heart)
    draw_icon("UI_Icon_Stamina.png", icon_stamina)
    draw_icon("UI_Icon_Thirst.png", icon_thirst)
    draw_icon("UI_Icon_Warmth.png", icon_warmth)
    draw_icon("UI_Icon_Food.png", icon_food)
    draw_icon("UI_Icon_Sun.png", icon_sun)
    draw_icon("UI_Icon_Moon.png", icon_moon)
    draw_icon("UI_Icon_Compass.png", icon_compass)

    draw_icon("UI_Cat_0_Resource.png", icon_cat_resource)
    draw_icon("UI_Cat_1_Tool.png", icon_cat_tool)
    draw_icon("UI_Cat_2_Weapon.png", icon_cat_weapon)
    draw_icon("UI_Cat_3_Ammo.png", icon_cat_ammo)
    draw_icon("UI_Cat_4_Food.png", icon_food)
    draw_icon("UI_Cat_5_Consumable.png", icon_cat_consumable)
    draw_icon("UI_Cat_6_Farming.png", icon_cat_farming)
    draw_icon("UI_Cat_7_Relic.png", icon_cat_relic)
    draw_icon("UI_Cat_8_Narrative.png", icon_cat_narrative)
    draw_icon("UI_Cat_9_Deployable.png", icon_cat_deployable)
    print(f"Generated 29 crisp HUD sprites & icons in {OUT_DIR}")


if __name__ == "__main__":
    build_all()
