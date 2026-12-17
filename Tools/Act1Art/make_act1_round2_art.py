"""
Draws the placeholder pixel art for Act 1, round 2 of TAPESBOUND: Schleep Studios (floors 5 and 6, the
Banana's room), MBK's room, the new people and things, and the "To be continued" card.
Same style rules as round 1 (see make_act1_art.py): the living room's walls, outlines and floor.

Run from the project folder:  python Tools/Act1Art/make_act1_round2_art.py
Writes to Assets/Sprites/Act1 (and a placeholder saxophone sound to Assets/Audio/SFX/Act1). Needs Pillow.
"""
import math
import os
import random
import struct
import wave

from PIL import Image, ImageDraw, ImageFont

from make_act1_art import (ROOT, OUTLINE, OUTLINE_DARK, WOOD, WOOD_DARK, WOOD_LIGHT, WHITE, WHITE_SHADE, WHITE_DARK,
                           BLUE, BLUE_DARK, BASE_LIGHT, BASE_DARK, CLEAR, Walls, rgba, new, px, rect, box, hline, vline,
                           paste, save, draw_room, floor_marks, doormat, drop_shadow, hatched_rug, polish_room,
                           floor_lamp, wall_shelf, darker, fit)

CHARACTERS = os.path.join(ROOT, "Assets", "Sprites", "Underwhere", "Characters")
CARDS = os.path.join(ROOT, "Assets", "Sprites", "Underwhere", "Cards")
SOUND_DIR = os.path.join(ROOT, "Assets", "Audio", "SFX", "Act1")

STEEL = rgba((168, 176, 184))
STEEL_LIGHT = rgba((208, 216, 224))
STEEL_DARK = rgba((120, 128, 140))
SCREEN = rgba((88, 200, 160))
SCREEN_DARK = rgba((40, 120, 96))


def dithered_floor(base, dots, seed):
    """A carpet: one colour with a regular dither of a darker one, like the SNES carpets."""
    def floor(x, y):
        return dots if (x * 3 + y * 5) % 7 == 0 else base
    return floor


# ---------------------------------------------------------------- a tiny pixel font for signs

GLYPHS = {
    "A": ["010", "101", "111", "101", "101"], "B": ["110", "101", "110", "101", "110"], "C": ["011", "100", "100", "100", "011"],
    "D": ["110", "101", "101", "101", "110"], "E": ["111", "100", "110", "100", "111"], "H": ["101", "101", "111", "101", "101"],
    "I": ["111", "010", "010", "010", "111"], "L": ["100", "100", "100", "100", "111"], "O": ["010", "101", "101", "101", "010"],
    "P": ["110", "101", "110", "100", "100"], "R": ["110", "101", "110", "101", "101"], "S": ["011", "100", "010", "001", "110"],
    "T": ["111", "010", "010", "010", "010"], "U": ["101", "101", "101", "101", "111"], "5": ["111", "100", "110", "001", "110"],
    "6": ["011", "100", "110", "101", "010"], " ": ["000", "000", "000", "000", "000"],
}


def pixel_text(im, x, y, text, color):
    for ch in text:
        glyph = GLYPHS.get(ch.upper(), GLYPHS[" "])
        for j, row in enumerate(glyph):
            for i, bit in enumerate(row):
                if bit == "1":
                    px(im, x + i, y + j, color)
        x += 4
    return x


def text_width(text):
    return len(text) * 4 - 1


# ---------------------------------------------------------------- objects

def elevator_door(floor_number):
    """Steel elevator doors in a frame, with the floor number above them."""
    im = new(28, 40)
    box(im, 0, 4, 27, 39, STEEL_DARK, OUTLINE)
    box(im, 3, 8, 24, 39, STEEL, OUTLINE)
    vline(im, 13, 9, 38, OUTLINE)
    vline(im, 14, 9, 38, STEEL_DARK)
    for x in (5, 16):
        vline(im, x, 9, 37, STEEL_LIGHT)
    # Floor number.
    box(im, 9, 0, 18, 6, rgba((40, 40, 48)), OUTLINE)
    pixel_text(im, 12, 1, str(floor_number), rgba((255, 160, 64)))
    # Call button.
    px(im, 26, 22, rgba((255, 200, 64)))
    return im


def banana_door():
    """A purple door with a banana on it, the Banana's room."""
    im = new(24, 38)
    box(im, 0, 0, 23, 37, rgba((112, 72, 152)), OUTLINE)
    vline(im, 1, 1, 36, rgba((144, 104, 184)))
    hline(im, 1, 22, 1, rgba((144, 104, 184)))
    vline(im, 22, 2, 36, rgba((80, 48, 112)))
    # The banana sign.
    box(im, 5, 6, 18, 16, rgba((240, 232, 200)), OUTLINE)
    for i, (x, y) in enumerate([(8, 13), (9, 13), (10, 13), (11, 12), (12, 12), (13, 11), (14, 10), (15, 9)]):
        px(im, x, y, rgba((248, 208, 48)))
        px(im, x, y - 1, rgba((248, 208, 48)) if i < 6 else rgba((200, 160, 32)))
    px(im, 15, 8, rgba((96, 64, 32)))
    px(im, 19, 22, BASE_LIGHT)
    px(im, 19, 23, OUTLINE)
    return im


def desk_with_pc():
    """An office desk with a computer, seen from the front."""
    im = new(40, 30)
    # Monitor.
    box(im, 12, 0, 27, 11, rgba((64, 64, 72)), OUTLINE)
    rect(im, 14, 2, 25, 9, SCREEN)
    hline(im, 15, 22, 4, SCREEN_DARK)
    hline(im, 15, 20, 6, SCREEN_DARK)
    rect(im, 18, 12, 21, 13, OUTLINE)
    # Desk top and front.
    box(im, 0, 13, 39, 19, WOOD_LIGHT, OUTLINE)
    hline(im, 1, 38, 14, rgba((232, 184, 112)))
    box(im, 6, 15, 18, 17, rgba((64, 64, 72)), OUTLINE)   # keyboard
    box(im, 0, 19, 39, 24, WOOD, OUTLINE)
    hline(im, 1, 38, 23, WOOD_DARK)
    for x in (2, 35):
        box(im, x, 24, x + 2, 29, WOOD_DARK, OUTLINE)
    # Mug.
    box(im, 30, 14, 33, 17, WHITE, OUTLINE)
    return im


def helpdesk():
    """The front desk of the studio, with a little sign."""
    im = new(48, 26)
    box(im, 0, 0, 47, 6, WOOD_LIGHT, OUTLINE)
    hline(im, 1, 46, 1, rgba((232, 184, 112)))
    box(im, 0, 6, 47, 25, WOOD, OUTLINE)
    for x in range(4, 44, 8):
        vline(im, x, 8, 23, WOOD_DARK)
    box(im, 14, 10, 33, 18, rgba((240, 232, 200)), OUTLINE)
    pixel_text(im, 16, 12, "HELP", rgba((96, 64, 32)))
    # A bell on the desk.
    rect(im, 38, 0, 41, 1, rgba((248, 208, 48)))
    return im


def recolor(im, mapping):
    out = im.copy()
    for y in range(out.height):
        for x in range(out.width):
            p = out.getpixel((x, y))
            if p[3] and p[:3] in mapping:
                out.putpixel((x, y), rgba(mapping[p[:3]]))
    return out


def colors_of(im):
    return sorted(set(p[:3] for p in im.getdata() if p[3]), key=lambda c: -sum(c))


def kappert():
    """Kappert the intern: the boy from the train in a green intern shirt, with glasses."""
    boy = fit(Image.open(os.path.join(CHARACTERS, "Boy.png")).convert("RGBA"))
    out = boy.copy()
    # Turn the shirt (the most saturated colours) green.
    for y in range(12, 24):
        for x in range(16):
            p = out.getpixel((x, y))
            if p[3] and max(p[:3]) - min(p[:3]) > 60 and not (p[0] > 180 and p[1] > 100 and p[2] < 140):
                g = (p[0] + p[1] + p[2]) // 3
                out.putpixel((x, y), rgba((max(0, g - 60), min(255, g + 40), max(0, g - 50))))
    # Glasses.
    for x in (5, 6, 9, 10):
        px(out, x, 8, OUTLINE_DARK)
    px(out, 7, 8, OUTLINE_DARK)
    px(out, 8, 8, OUTLINE_DARK)
    return out


def helpdesk_person():
    """The person at the helpdesk: the girl from the train in a purple uniform."""
    girl = fit(Image.open(os.path.join(CHARACTERS, "Girl.png")).convert("RGBA"))
    out = girl.copy()
    for y in range(12, 24):
        for x in range(16):
            p = out.getpixel((x, y))
            if p[3] and max(p[:3]) - min(p[:3]) > 60 and not (p[0] > 180 and p[1] > 100 and p[2] < 140):
                g = (p[0] + p[1] + p[2]) // 3
                out.putpixel((x, y), rgba((min(255, g + 30), max(0, g - 40), min(255, g + 60))))
    return out


def sewer_scanner():
    """The Sewer Scanner: a grey handheld with a green screen and an antenna."""
    im = new(16, 16)
    vline(im, 12, 0, 4, OUTLINE)
    px(im, 12, 0, rgba((255, 64, 48)))
    box(im, 2, 3, 13, 15, STEEL, OUTLINE)
    hline(im, 3, 12, 4, STEEL_LIGHT)
    box(im, 4, 5, 11, 10, SCREEN_DARK, OUTLINE)
    rect(im, 5, 6, 10, 9, SCREEN)
    px(im, 7, 7, WHITE)
    px(im, 8, 8, SCREEN_DARK)
    for x in (5, 8, 11):
        px(im, x, 12, rgba((255, 200, 64)) if x != 8 else rgba((255, 64, 48)))
    return im


def studio_sign():
    """A sign that covers TOWN HALL on the town's big building: SCHLEEP STUDIOS."""
    text = "SCHLEEP STUDIOS"
    w = text_width(text) + 6
    im = new(w, 11)
    box(im, 0, 0, w - 1, 10, rgba((240, 232, 200)), OUTLINE)
    hline(im, 1, w - 2, 1, WHITE)
    pixel_text(im, 3, 3, text, rgba((112, 72, 152)))
    return im


# ---------------------------------------------------------------- rooms

def studio_walls(back, side, trim=WOOD):
    return Walls(back=rgba(back), side=rgba(side), wainscot_back=trim, wainscot_side=darker(trim, 0.8),
                 wainscot_line=WOOD_DARK)


def gold_record(im, x, y):
    box(im, x, y, x + 17, y + 21, rgba((40, 40, 48)), WOOD)
    box(im, x + 1, y + 1, x + 16, y + 20, rgba((40, 40, 48)), OUTLINE)
    for dy in range(-5, 6):
        for dx in range(-5, 6):
            if dx * dx + dy * dy <= 25:
                px(im, x + 9 + dx, y + 9 + dy, rgba((248, 208, 48)) if dx * dx + dy * dy > 4 else rgba((200, 160, 32)))
    px(im, x + 9, y + 9, OUTLINE)
    hline(im, x + 4, x + 13, y + 17, WHITE_SHADE)


def plant(im, x, y):
    """A potted plant, the kind every office has."""
    leaves = rgba((72, 152, 72))
    dark = rgba((40, 104, 48))
    for dy, (x0, x1) in enumerate([(4, 7), (2, 9), (1, 10), (0, 11), (1, 10), (2, 9)]):
        for dx in range(x0, x1 + 1):
            px(im, x + dx, y + dy, dark if (dx + dy) % 3 == 0 else leaves)
    box(im, x + 3, y + 6, x + 8, y + 12, rgba((184, 96, 64)), OUTLINE)
    hline(im, x + 4, x + 7, y + 7, rgba((216, 128, 88)))


def studio_floor(number):
    walls = studio_walls((222, 222, 212), (196, 196, 186))
    carpet = dithered_floor(rgba((104, 120, 136)), rgba((88, 104, 120)), number)
    im = draw_room(320, walls, carpet)
    rnd = random.Random(number)
    # A strip of windows high on the back wall, the city outside.
    for x0 in range(140, 240, 34):
        box(im, x0, 6, x0 + 28, 24, rgba((168, 208, 240)), OUTLINE)
        rect(im, x0 + 1, 19, x0 + 27, 23, rgba((152, 160, 176)))
        for b in range(x0 + 2, x0 + 26, 5):
            rect(im, b, 15 + rnd.randint(0, 3), b + 3, 23, rgba((128, 136, 160)))
        vline(im, x0 + 14, 7, 23, WHITE_SHADE)
    if number == 5:
        gold_record(im, 112, 12)
        plant(im, 250, 50)
    else:
        gold_record(im, 250, 12)
        plant(im, 114, 50)
    hatched_rug(im, 190, 92, 250, 116, rgba((136, 96, 128)), rgba((112, 76, 104)))
    if number == 5:
        doormat(im, 248, 127)
    return polish_room(im, walls)


def banana_room():
    walls = Walls(back=rgba((88, 64, 128)), side=rgba((72, 52, 108)), wainscot_back=rgba((48, 36, 72)),
                  wainscot_side=rgba((40, 28, 60)), wainscot_line=rgba((32, 24, 48)),
                  base_light=rgba((112, 88, 152)), base_dark=rgba((72, 52, 108)))
    wood = rgba((104, 72, 56))

    def floor(x, y):
        # A spotlight on the floor where the Banana plays.
        dx, dy = (x - 112) / 34.0, (y - 92) / 14.0
        if dx * dx + dy * dy < 1.0:
            return rgba((168, 128, 96)) if (x + y) % 2 == 0 or dx * dx + dy * dy < 0.6 else wood
        return wood if (x // 16 + (y // 4)) % 7 else rgba((88, 60, 48))

    im = draw_room(224, walls, floor)
    # Speakers in the corners of the back wall, a light from above.
    for x0 in (68, 138):
        box(im, x0, 30, x0 + 17, 62, rgba((40, 40, 48)), OUTLINE)
        for cy in (38, 52):
            for dy in range(-4, 5):
                for dx in range(-4, 5):
                    if dx * dx + dy * dy <= 16:
                        px(im, x0 + 8 + dx, cy + dy, rgba((72, 72, 84)) if dx * dx + dy * dy > 4 else rgba((24, 24, 28)))
    for y in range(0, 40):
        half = 3 + y // 4
        for x in range(112 - half, 112 + half):
            if (x + y) % 3 == 0 and im.getpixel((x, y)) == walls.back:
                im.putpixel((x, y), rgba((120, 96, 160)))
    # A small stage.
    box(im, 82, 76, 142, 84, rgba((136, 96, 72)), OUTLINE)
    hline(im, 83, 141, 77, rgba((168, 128, 96)))
    doormat(im, 112, 127)
    return polish_room(im, walls, lamps=False)


def mbk_room():
    """MBK's room as in the script: light blue walls, a blue floor, bookcase, desk with a computer, bed."""
    walls = Walls(back=rgba((168, 208, 240)), side=rgba((136, 184, 228)), wainscot_back=rgba((96, 152, 216)),
                  wainscot_side=rgba((72, 128, 200)), wainscot_line=rgba((56, 104, 176)))
    im = draw_room(256, walls, dithered_floor(rgba((64, 112, 200)), rgba((56, 96, 176)), 3))
    floor_marks(im, 0, 1)
    # Desk with a computer at the back left.
    desk = desk_with_pc()
    paste(im, desk, 70, 38)
    drop_shadow(im, 70, 109, 68)
    # Bookcase in the middle.
    box(im, 116, 22, 147, 63, WOOD, OUTLINE)
    for shelf in (32, 42, 52):
        hline(im, 117, 146, shelf, WOOD_DARK)
    rnd = random.Random(5)
    for shelf in (23, 33, 43, 53):
        x = 118
        while x < 144:
            w = rnd.randint(2, 3)
            color = rnd.choice([rgba((199, 79, 43)), rgba((72, 152, 72)), BLUE, rgba((248, 208, 48)), WHITE_SHADE])
            rect(im, x, shelf + 2, x + w - 1, shelf + 8, color)
            x += w + 1
    paste(im, floor_lamp(), 150, 44)
    # Bed at the back right, green blanket, white pillow (the pillow is checked in the game).
    x, y = 166, 46
    box(im, x + 2, y, x + 37, y + 8, WOOD, OUTLINE)
    box(im, x, y + 6, x + 39, y + 30, WHITE, OUTLINE)
    box(im, x, y + 14, x + 39, y + 30, rgba((72, 152, 72)), OUTLINE)
    rect(im, x + 1, y + 26, x + 38, y + 29, rgba((48, 112, 56)))
    for i in range(4, 34, 6):
        px(im, x + i, y + 19, rgba((48, 112, 56)))
    vline(im, x + 1, y + 31, y + 32, OUTLINE)
    vline(im, x + 38, y + 31, y + 32, OUTLINE)
    drop_shadow(im, x + 1, x + 38, y + 31)
    hatched_rug(im, 96, 86, 160, 110, rgba((240, 224, 160)), rgba((216, 192, 128)))
    doormat(im, 128, 127)
    return polish_room(im, walls)


def mbk_pillow():
    """The pillow on MBK's bed, a separate sprite so it can be checked."""
    im = new(16, 8)
    box(im, 0, 0, 15, 7, WHITE, OUTLINE)
    hline(im, 2, 13, 5, WHITE_SHADE)
    px(im, 12, 2, WHITE_DARK)
    return im


# ---------------------------------------------------------------- card and sound

def to_be_continued_card():
    """The end card, like the train chapter's: white on black with the little dad figures."""
    card = Image.new("RGB", (1350, 1080), (0, 0, 0))
    chapter = Image.open(os.path.join(CARDS, "Card Chapter 1.png")).convert("RGB")
    left = chapter.crop((129, 450, 300, 691))
    right = chapter.crop((1050, 450, 1221, 691))
    card.paste(left, (129, 450))
    card.paste(right, (1050, 450))
    draw = ImageDraw.Draw(card)
    font_path = os.path.join(os.environ.get("WINDIR", "C:/Windows"), "Fonts", "bahnschrift.ttf")
    big = ImageFont.truetype(font_path, 70) if os.path.exists(font_path) else ImageFont.load_default()
    small = ImageFont.truetype(font_path, 52) if os.path.exists(font_path) else ImageFont.load_default()
    for text, font, y in (("act 1", small, 440), ("TO BE CONTINUED", big, 560)):
        w = draw.textlength(text, font=font)
        draw.text(((1350 - w) / 2, y), text, fill=(255, 255, 255), font=font)
    return card


def saxophone_sound(path):
    """A short placeholder saxophone lick: a reedy tone with a few notes and some vibrato."""
    rate = 22050
    notes = [(392, 0.18), (440, 0.18), (523, 0.28), (494, 0.16), (440, 0.16), (392, 0.5)]
    samples = []
    t_total = 0.0
    for freq, dur in notes:
        n = int(rate * dur)
        for i in range(n):
            t = i / rate
            vib = 1.0 + 0.006 * math.sin(2 * math.pi * 5.5 * (t_total + t))
            f = freq * vib
            env = min(1.0, t / 0.03) * min(1.0, (dur - t) / 0.05)
            s = (math.sin(2 * math.pi * f * t) + 0.55 * math.sin(4 * math.pi * f * t) + 0.35 * math.sin(6 * math.pi * f * t)
                 + 0.2 * math.sin(8 * math.pi * f * t))
            s = math.tanh(s * 1.4) * 0.45 * env
            samples.append(int(max(-1.0, min(1.0, s)) * 32767))
        t_total += dur
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with wave.open(path, "wb") as out:
        out.setnchannels(1)
        out.setsampwidth(2)
        out.setframerate(rate)
        out.writeframes(b"".join(struct.pack("<h", s) for s in samples))
    print("wrote", os.path.relpath(path, ROOT))


def main():
    save(studio_floor(5), "Rooms", "Studio Floor 5.png")
    save(studio_floor(6), "Rooms", "Studio Floor 6.png")
    save(banana_room(), "Rooms", "Banana Room.png")
    save(mbk_room(), "Rooms", "MBK Room.png")
    save(elevator_door(5), "Objects", "Elevator Door 5.png")
    save(elevator_door(6), "Objects", "Elevator Door 6.png")
    save(banana_door(), "Objects", "Banana Door.png")
    save(desk_with_pc(), "Objects", "Desk With PC.png")
    save(helpdesk(), "Objects", "Helpdesk.png")
    save(mbk_pillow(), "Objects", "MBK Pillow.png")
    save(sewer_scanner(), "Objects", "Sewer Scanner.png")
    save(studio_sign(), "Objects", "Schleep Studios Sign.png")
    save(kappert(), "Characters", "Kappert.png")
    save(helpdesk_person(), "Characters", "Helpdesk Person.png")
    card = to_be_continued_card()
    path = os.path.join(ROOT, "Assets", "Sprites", "Act1", "Cards", "Card To Be Continued.png")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    card.save(path)
    print("wrote", os.path.relpath(path, ROOT))
    saxophone_sound(os.path.join(SOUND_DIR, "Saxophone.wav"))


if __name__ == "__main__":
    main()
