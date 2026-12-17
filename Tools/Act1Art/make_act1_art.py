"""
Draws the placeholder pixel art for Act 1, round 1 (the house) of TAPESBOUND.

Everything is drawn in the style of the living room (Assets/Sprites/Spritesheets/World/Valencia/MC House):
the same 45 degree side walls, wall bands, outline greys and floor colours, 32 pixels per unit.
The files are simple on purpose, so they are easy to paint over or replace later.

Run from the project folder:  python Tools/Act1Art/make_act1_art.py
Writes to Assets/Sprites/Act1. Needs Pillow.
"""
import os
import random
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_DIR = os.path.join(ROOT, "Assets", "Sprites", "Act1")
MBK_FRONT = os.path.join(ROOT, "Assets", "Sprites", "Underwhere", "Characters", "MBK.png")
MBK_SIDE = os.path.join(ROOT, "Assets", "Sprites", "Underwhere", "Characters", "MBK Side.png")
LIVING_ROOM = os.path.join(ROOT, "Assets", "Sprites", "Spritesheets", "World", "Valencia", "MC House", "mc-house-livingroom.png")

CLEAR = (0, 0, 0, 0)

# Taken from the living room.
OUTLINE = (64, 64, 64, 255)
OUTLINE_DARK = (48, 48, 48, 255)
FLOOR = (145, 108, 83, 255)
FLOOR_MARK = (87, 65, 50, 255)
FLOOR_MARK_LIGHT = (115, 100, 75, 255)
BASE_LIGHT = (200, 160, 72, 255)
BASE_DARK = (152, 112, 40, 255)
WOOD = (152, 112, 56, 255)
WOOD_DARK = (104, 72, 32, 255)
WOOD_LIGHT = (208, 152, 80, 255)
WOOD_DEEP = (96, 32, 0, 255)
WHITE = (251, 236, 251, 255)
WHITE_SHADE = (216, 216, 232, 255)
WHITE_DARK = (157, 128, 160, 255)
LAVENDER = (176, 160, 192, 255)
BLUE = (49, 162, 242, 255)
BLUE_DARK = (0, 87, 132, 255)
BLUE_DEEP = (0, 61, 105, 255)
RUG = (199, 79, 43, 255)
RUG_DARK = (136, 47, 39, 255)
SHADOW = (80, 113, 97, 255)


def rgba(rgb, a=255):
    return (rgb[0], rgb[1], rgb[2], a)


def new(w, h, color=CLEAR):
    return Image.new("RGBA", (w, h), color)


def px(im, x, y, c):
    if 0 <= x < im.width and 0 <= y < im.height:
        im.putpixel((x, y), c)


def rect(im, x0, y0, x1, y1, c):
    """Fill x0..x1, y0..y1 (inclusive)."""
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            px(im, x, y, c)


def box(im, x0, y0, x1, y1, fill, line=OUTLINE):
    rect(im, x0, y0, x1, y1, line)
    if x1 - x0 >= 2 and y1 - y0 >= 2:
        rect(im, x0 + 1, y0 + 1, x1 - 1, y1 - 1, fill)


def hline(im, x0, x1, y, c):
    rect(im, x0, y, x1, y, c)


def vline(im, x, y0, y1, c):
    rect(im, x, y0, x, y1, c)


def outline_sprite(im, line=OUTLINE):
    """Put a 1 pixel outline around every opaque pixel (the sprite needs a free border)."""
    out = im.copy()
    for y in range(im.height):
        for x in range(im.width):
            if im.getpixel((x, y))[3] != 0:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < im.width and 0 <= ny < im.height and im.getpixel((nx, ny))[3] != 0:
                    out.putpixel((x, y), line)
                    break
    return out


def paste(dst, src, x, y):
    dst.alpha_composite(src, (x, y))


def save(im, *path):
    full = os.path.join(OUT_DIR, *path)
    os.makedirs(os.path.dirname(full), exist_ok=True)
    im.save(full)
    print("wrote", os.path.relpath(full, ROOT))


# ---------------------------------------------------------------- pieces of the living room

def living_room_piece(box, background):
    """A piece of the hand-made living room with its wall or floor taken out, e.g. a wall lamp."""
    im = Image.open(LIVING_ROOM).convert("RGBA").crop(box)
    keep = set(c[:3] for c in background)
    for y in range(im.height):
        for x in range(im.width):
            if im.getpixel((x, y))[:3] in keep:
                im.putpixel((x, y), CLEAR)
    return im


LIVING_WALLS = [(234, 206, 165), (217, 192, 118), (136, 136, 61), (86, 96, 42), (200, 160, 72), (152, 112, 40), (145, 108, 83), (64, 64, 64)]


def wall_lamp():
    return living_room_piece((48, 6, 63, 32), [(217, 192, 118), (234, 206, 165)])


def wall_shelf():
    return living_room_piece((206, 14, 274, 34), [(234, 206, 165)])


def floor_lamp():
    return living_room_piece((64, 48, 80, 72), [(136, 136, 61), (86, 96, 42), (200, 160, 72), (152, 112, 40), (145, 108, 83), (64, 64, 64)])


def darker(c, amount=0.82):
    return (int(c[0] * amount), int(c[1] * amount), int(c[2] * amount), 255)


def lighter(c, amount=1.08):
    return (min(255, int(c[0] * amount)), min(255, int(c[1] * amount)), min(255, int(c[2] * amount)), 255)


def polish_room(im, walls, lamps=True):
    """The finishing touches the living room has: a shadow under the ceiling, light along the
    corners, a soft shadow where the floor meets the walls, and wall lamps on the side walls."""
    w = im.width
    right_corner = w - 64
    # Ceiling shadow: two dithered rows at the top of every wall.
    for x in range(w):
        for y in (0, 1):
            c = im.getpixel((x, y))
            if c in (walls.back, walls.side) and (x + y) % 2 == 0:
                im.putpixel((x, y), darker(c))
        if im.getpixel((x, 2)) in (walls.back, walls.side) and x % 4 == 0:
            im.putpixel((x, 2), darker(im.getpixel((x, 2))))
    # Light catching the corners next to the corner lines.
    for y in range(0, 44):
        for x in (64, right_corner - 1):
            if im.getpixel((x, y)) == walls.back:
                im.putpixel((x, y), lighter(walls.back, 1.04))
        for x in (62, right_corner + 1):
            if im.getpixel((x, y)) == walls.side:
                im.putpixel((x, y), lighter(walls.side, 1.06))
    # Shadow on the floor along the walls, dithered like the SNES did it.
    for x in range(64, right_corner):
        for y, step in ((64, 2), (65, 4)):
            if (x // 1) % step == 0:
                c = im.getpixel((x, y))
                if c[3]:
                    im.putpixel((x, y), darker(c, 0.85))
    for x in range(0, 63):
        k = 62 - x
        for y in (66 + k, 67 + k):
            if y < 128 and (x + y) % 2 == 0:
                c = im.getpixel((x, y))
                im.putpixel((x, y), darker(c, 0.85))
            xr = w - 1 - x
            if y < 128 and (xr + y) % 2 == 0:
                c = im.getpixel((xr, y))
                im.putpixel((xr, y), darker(c, 0.85))
    if lamps:
        lamp = recolor_to_wall(wall_lamp(), walls)
        paste(im, lamp, 36, 8)
        paste(im, lamp.transpose(Image.FLIP_LEFT_RIGHT), w - 36 - lamp.width, 8)
    return im


def recolor_to_wall(piece, walls):
    """Wall lamps keep their metal, only drop-shadow pixels take the wall's darker tone."""
    return piece


def drop_shadow(im, x0, x1, y):
    """A dithered shadow line under furniture standing on the floor."""
    for x in range(x0, x1 + 1):
        for dy in (0, 1):
            if (x + dy) % 2 == 0:
                c = im.getpixel((x, y + dy))
                if c[3]:
                    im.putpixel((x, y + dy), darker(c, 0.78))


def hatched_rug(im, x0, y0, x1, y1, base, line, edge=OUTLINE_DARK):
    """A rug with the diagonal weave of the living room's carpet."""
    box(im, x0, y0, x1, y1, base, edge)
    for y in range(y0 + 1, y1):
        for x in range(x0 + 1, x1):
            if (x - y) % 4 == 0:
                im.putpixel((x, y), line)


# ---------------------------------------------------------------- rooms

class Walls:
    """Wall colours of a room. The bands are laid out exactly like the living room."""

    def __init__(self, back, side, wainscot_back, wainscot_side, wainscot_line, base_light=BASE_LIGHT, base_dark=BASE_DARK):
        self.back = back
        self.side = side
        self.wainscot_back = wainscot_back
        self.wainscot_side = wainscot_side
        self.wainscot_line = wainscot_line
        self.base_light = base_light
        self.base_dark = base_dark


def draw_room(width, walls, floor):
    """
    An empty room in the living room's perspective: a back wall in the middle, 45 degree side walls of
    64 pixels on both sides and the floor in between. 128 pixels high, the back wall meets the floor at y 64.
    floor(x, y) gives the floor colour.
    """
    im = new(width, 128)
    right_corner = width - 64
    for x in range(width):
        if x == 63 or x == right_corner:
            for y in range(128):
                im.putpixel((x, y), OUTLINE if y <= 64 else floor(x, y))
            continue

        if 64 <= x < right_corner:
            bands = [(0, 43, walls.back), (44, 44, walls.wainscot_line), (45, 57, walls.wainscot_back), (58, 58, OUTLINE),
                     (59, 60, walls.base_light), (61, 62, walls.base_dark), (63, 63, OUTLINE)]
            top_of_floor = 64
        else:
            k = 62 - x if x < 63 else x - (width - 63)
            bands = [(0, 44 + k, walls.side), (45 + k, 58 + k, walls.wainscot_side), (59 + k, 59 + k, OUTLINE),
                     (60 + k, 61 + k, walls.base_light), (62 + k, 64 + k, walls.base_dark), (65 + k, 65 + k, OUTLINE)]
            top_of_floor = 66 + k

        for y0, y1, c in bands:
            for y in range(max(0, y0), min(127, y1) + 1):
                im.putpixel((x, y), c)
        for y in range(top_of_floor, 128):
            im.putpixel((x, y), floor(x, y))
    return im


def floor_marks(im, count, seed, left=8, top=70):
    """The little scuffs the living room floor has."""
    rnd = random.Random(seed)
    for _ in range(count):
        x = rnd.randint(left, im.width - left - 4)
        y = rnd.randint(top, 124)
        if im.getpixel((x, y)) != FLOOR or im.getpixel((x + 2, y + 1)) != FLOOR:
            continue
        shape = rnd.choice([[(0, 0), (1, 1)], [(0, 1), (1, 0), (2, 1)], [(0, 0), (0, 1)], [(1, 0), (0, 1), (2, 1)]])
        color = rnd.choice([FLOOR_MARK, FLOOR_MARK_LIGHT])
        for dx, dy in shape:
            px(im, x + dx, y + dy, color)


def doormat(im, cx, bottom):
    """The way out at the bottom of a room, a rug like the one in front of the bedroom door."""
    x0, x1 = cx - 12, cx + 11
    y0, y1 = bottom - 8, bottom - 1
    box(im, x0, y0, x1, y1, RUG, OUTLINE_DARK)
    rect(im, x0 + 2, y0 + 2, x1 - 2, y1 - 2, RUG_DARK)
    rect(im, x0 + 3, y0 + 3, x1 - 3, y1 - 3, RUG)


def shadow_under(im, x0, x1, y):
    for x in range(x0, x1 + 1):
        if im.getpixel((x, y))[3] != 0:
            px(im, x, y, FLOOR_MARK)


def clothes_pile(im, x, y, top, bottom):
    """A heap of clothes on the floor: a shirt over a pair of trousers."""
    shape = [
        "...aaaa.....",
        "..abbbbaa...",
        ".abbbbbbbaa.",
        "abbccbbbbbba",
        "abddddddbbba",
        ".addddddda..",
        "..aaaaaaa...",
    ]
    colors = {"a": OUTLINE, "b": top, "c": rgba((255, 255, 255)), "d": bottom}
    for j, row in enumerate(shape):
        for i, ch in enumerate(row):
            if ch in colors:
                px(im, x + i, y + j, colors[ch])


def sock(im, x, y, color):
    for i, row in enumerate(["aa..", "aba.", ".aba", ".abba", "..aa"]):
        for j, ch in enumerate(row):
            if ch == "a":
                px(im, x + j, y + i, OUTLINE)
            elif ch == "b":
                px(im, x + j, y + i, color)


def paper(im, x, y):
    box(im, x, y, x + 6, y + 4, WHITE, OUTLINE)
    hline(im, x + 2, x + 4, y + 2, WHITE_SHADE)


def pizza_box(im, x, y):
    # An open, empty pizza box.
    box(im, x, y, x + 13, y + 6, (220, 190, 140, 255), OUTLINE)
    box(im, x, y + 6, x + 13, y + 11, (196, 160, 104, 255), OUTLINE)
    rect(im, x + 3, y + 8, x + 5, y + 9, (199, 79, 43, 255))
    px(im, x + 9, y + 8, (199, 79, 43, 255))


def can(im, x, y):
    box(im, x, y, x + 3, y + 5, (136, 136, 61, 255), OUTLINE)
    hline(im, x + 1, x + 2, y + 1, WHITE_SHADE)


def bed(im, x, y):
    """An unmade bed against the back wall, seen from the front like the bedroom's."""
    w, h = 40, 30
    # Headboard against the wall.
    box(im, x + 2, y, x + w - 3, y + 8, WOOD, OUTLINE)
    hline(im, x + 3, x + w - 4, y + 1, WOOD_LIGHT)
    # Mattress and messy blanket.
    box(im, x, y + 6, x + w - 1, y + h - 1, WHITE, OUTLINE)
    box(im, x + 4, y + 8, x + 16, y + 12, WHITE, OUTLINE)            # pillow
    box(im, x, y + 13, x + w - 1, y + h - 1, BLUE, OUTLINE)            # blanket
    rect(im, x + 1, y + h - 4, x + w - 2, y + h - 2, BLUE_DARK)
    for i in range(0, w - 8, 6):                                     # wrinkles
        px(im, x + 4 + i, y + 17, BLUE_DARK)
        px(im, x + 5 + i, y + 18, BLUE_DARK)
    # Blanket thrown back over one corner.
    rect(im, x + w - 14, y + 13, x + w - 2, y + 16, WHITE_SHADE)
    hline(im, x + w - 14, x + w - 2, y + 17, OUTLINE)
    # Legs.
    vline(im, x + 1, y + h, y + h + 1, OUTLINE)
    vline(im, x + w - 2, y + h, y + h + 1, OUTLINE)


def dresser(im, x, y):
    """A chest of drawers against the back wall, a drawer hanging open with a shirt."""
    w, h = 28, 24
    box(im, x, y, x + w - 1, y + h - 1, WOOD, OUTLINE)
    hline(im, x + 1, x + w - 2, y + 1, WOOD_LIGHT)
    for i in range(3):
        top = y + 4 + i * 6
        box(im, x + 2, top, x + w - 3, top + 4, WOOD, WOOD_DARK)
        px(im, x + w // 2, top + 2, BASE_LIGHT)
    # The open middle drawer with a sleeve hanging out.
    box(im, x + 1, y + 10, x + w - 2, y + 15, WOOD_LIGHT, OUTLINE)
    rect(im, x + 6, y + 13, x + 9, y + 18, WHITE)
    vline(im, x + 5, y + 13, y + 18, OUTLINE)
    vline(im, x + 10, y + 14, y + 18, OUTLINE)
    hline(im, x + 6, x + 9, y + 19, OUTLINE)


def dad_room():
    walls = Walls(back=rgba((206, 212, 226)), side=rgba((176, 186, 208)), wainscot_back=rgba((108, 120, 160)),
                  wainscot_side=rgba((72, 82, 124)), wainscot_line=rgba((72, 82, 124)))
    im = draw_room(256, walls, lambda x, y: FLOOR)
    floor_marks(im, 18, 7)
    hatched_rug(im, 78, 74, 180, 112, rgba((112, 120, 150)), rgba((92, 100, 130)))

    # A poster on the back wall and a clock, so the wall isn't empty.
    box(im, 104, 10, 125, 36, rgba((240, 232, 200)), OUTLINE)
    rect(im, 107, 13, 122, 26, rgba((120, 168, 200)))
    rect(im, 107, 22, 122, 26, rgba((96, 144, 72)))
    hline(im, 107, 120, 30, OUTLINE)
    hline(im, 107, 116, 33, OUTLINE)
    box(im, 132, 14, 141, 23, WHITE, OUTLINE)
    px(im, 136, 17, OUTLINE)
    px(im, 136, 18, OUTLINE)
    px(im, 137, 18, OUTLINE)

    dresser(im, 70, 40)
    bed(im, 146, 44)
    drop_shadow(im, 147, 185, 76)
    paste(im, floor_lamp(), 128, 44)

    # The mess.
    clothes_pile(im, 30, 98, WHITE, BLUE_DARK)
    clothes_pile(im, 182, 100, rgba((199, 79, 43)), BLUE_DARK)
    clothes_pile(im, 156, 86, WHITE, rgba((64, 64, 96)))
    sock(im, 100, 112, WHITE)
    sock(im, 210, 86, WHITE_SHADE)
    sock(im, 60, 84, BLUE)
    paper(im, 66, 100)
    paper(im, 150, 110)
    paper(im, 205, 114)
    pizza_box(im, 216, 98)
    can(im, 140, 98)
    can(im, 52, 112)
    can(im, 196, 80)

    doormat(im, 128, 127)
    return polish_room(im, walls)


def bathroom():
    tile = rgba((232, 238, 236))
    tile_line = rgba((200, 214, 212))
    walls = Walls(back=tile, side=rgba((208, 220, 218)), wainscot_back=rgba((120, 178, 178)),
                  wainscot_side=rgba((88, 144, 148)), wainscot_line=rgba((88, 144, 148)),
                  base_light=rgba((168, 204, 204)), base_dark=rgba((120, 160, 164)))

    light, dark = rgba((236, 236, 228)), rgba((176, 196, 204))

    def checker(x, y):
        return light if ((x // 8) + (y // 8)) % 2 == 0 else dark

    im = draw_room(224, walls, checker)

    # Tile joints on the back wall.
    for y in range(0, 44):
        for x in range(64, 160):
            if y % 8 == 7 or x % 8 == 7:
                im.putpixel((x, y), tile_line)
    for y in range(45, 58):
        for x in range(64, 160):
            if (x % 8 == 7) and im.getpixel((x, y)) == walls.wainscot_back:
                im.putpixel((x, y), walls.wainscot_side)

    # Bathtub along the back wall, under the window.
    x0, x1 = 66, 106
    box(im, x0, 46, x1, 76, WHITE, OUTLINE)
    box(im, x0 + 3, 49, x1 - 3, 58, rgba((152, 208, 240)), OUTLINE)    # the water seen from above
    hline(im, x0 + 5, x0 + 12, 52, rgba((216, 240, 255)))
    rect(im, x0 + 1, 60, x1 - 1, 75, WHITE_SHADE)
    hline(im, x0 + 1, x1 - 1, 59, WHITE)
    hline(im, x0 + 2, x1 - 2, 74, WHITE_DARK)
    vline(im, x0 + 3, 77, 78, OUTLINE)
    vline(im, x1 - 3, 77, 78, OUTLINE)
    # Tap.
    rect(im, 85, 44, 87, 46, rgba((200, 200, 200)))
    px(im, 86, 47, OUTLINE)

    # Sink on the back wall with a mirror above.
    box(im, 134, 8, 152, 32, rgba((200, 232, 240)), OUTLINE)
    hline(im, 137, 141, 12, WHITE)
    hline(im, 137, 139, 14, WHITE)
    box(im, 132, 46, 154, 54, WHITE, OUTLINE)
    rect(im, 136, 48, 150, 50, WHITE_SHADE)
    box(im, 139, 54, 147, 70, WHITE_SHADE, OUTLINE)
    vline(im, 141, 55, 69, WHITE)

    # Shadows under the tub and the sink.
    drop_shadow(im, 67, 105, 79)
    drop_shadow(im, 139, 147, 71)

    # A bath mat in front of the tub, and the way out.
    hatched_rug(im, 72, 84, 98, 92, rgba((120, 178, 178)), rgba((96, 152, 156)))
    doormat(im, 112, 127)
    return polish_room(im, walls)


# ---------------------------------------------------------------- objects

def door_front(width, height):
    """A closed wooden door seen from the front, for the living room's back wall. The bottom row stands on the floor."""
    im = new(width, height)
    box(im, 0, 0, width - 1, height - 1, WOOD, OUTLINE)
    vline(im, 1, 1, height - 2, WOOD_LIGHT)
    hline(im, 1, width - 2, 1, WOOD_LIGHT)
    vline(im, width - 2, 2, height - 2, WOOD_DARK)
    # Two panels.
    box(im, 3, 4, width - 4, height // 2 - 2, WOOD, WOOD_DARK)
    box(im, 3, height // 2 + 1, width - 4, height - 5, WOOD, WOOD_DARK)
    hline(im, 4, width - 5, 5, WOOD_LIGHT)
    hline(im, 4, width - 5, height // 2 + 2, WOOD_LIGHT)
    # Knob.
    px(im, width - 5, height // 2, BASE_LIGHT)
    px(im, width - 5, height // 2 + 1, OUTLINE)
    return im


def toilet():
    im = new(18, 26)
    tank = WHITE
    box(im, 2, 0, 15, 10, tank, OUTLINE)                 # tank
    hline(im, 3, 14, 1, WHITE)
    rect(im, 3, 8, 14, 9, WHITE_SHADE)
    rect(im, 12, 3, 13, 3, rgba((200, 200, 200)))         # flush handle
    box(im, 0, 10, 17, 17, WHITE, OUTLINE)               # seat seen from above
    box(im, 3, 11, 14, 16, rgba((152, 208, 240)), OUTLINE)
    hline(im, 5, 9, 13, rgba((216, 240, 255)))
    box(im, 3, 17, 14, 24, WHITE_SHADE, OUTLINE)         # bowl
    vline(im, 5, 18, 23, WHITE)
    hline(im, 4, 13, 23, WHITE_DARK)
    hline(im, 2, 15, 25, CLEAR)
    return im


def window(with_kid=False):
    im = new(26, 26)
    box(im, 0, 0, 25, 25, WHITE, OUTLINE)
    box(im, 2, 2, 23, 21, rgba((152, 208, 240)), OUTLINE)
    # Sky with a cloud and a hedge outside.
    rect(im, 3, 3, 22, 20, rgba((152, 208, 240)))
    rect(im, 5, 6, 9, 7, WHITE)
    rect(im, 4, 7, 11, 8, WHITE)
    rect(im, 3, 16, 22, 20, rgba((96, 160, 72)))
    for x in range(3, 23, 3):
        px(im, x, 15, rgba((96, 160, 72)))

    if with_kid:
        kid = Image.open(MBK_FRONT).convert("RGBA").crop((0, 0, 16, 17))
        layer = new(26, 26)
        paste(layer, kid, 5, 4)
        # Only what is behind the glass shows.
        for y in range(26):
            for x in range(26):
                if not (3 <= x <= 22 and 3 <= y <= 20):
                    layer.putpixel((x, y), CLEAR)
        im.alpha_composite(layer)

    # The window sill.
    # A shine on the glass.
    px(im, 19, 4, rgba((230, 248, 255)))
    px(im, 18, 5, rgba((230, 248, 255)))
    box(im, 0, 22, 25, 25, WHITE_SHADE, OUTLINE)
    return im


def dad_table():
    """A small side table, seen from the front with its top in perspective."""
    im = new(30, 22)
    box(im, 0, 0, 29, 9, WOOD_LIGHT, OUTLINE)     # top
    hline(im, 1, 28, 1, rgba((232, 184, 112)))
    box(im, 0, 9, 29, 13, WOOD, OUTLINE)         # front edge
    hline(im, 1, 28, 12, WOOD_DARK)
    for x in (2, 26):                             # legs
        box(im, x, 13, x + 2, 21, WOOD_DARK, OUTLINE)
    return im


def dad_badge():
    """Dad's employee badge, lying on the table: a white card with a blue band and a red lanyard."""
    im = new(12, 9)
    # Lanyard.
    for x, y in ((0, 2), (1, 1), (2, 0), (3, 0), (4, 1)):
        px(im, x, y, RUG)
    box(im, 3, 1, 11, 8, WHITE, OUTLINE)
    rect(im, 4, 2, 10, 3, BLUE)
    rect(im, 5, 5, 6, 6, rgba((226, 142, 98)))   # the photo, a bald head
    hline(im, 8, 10, 5, OUTLINE)
    hline(im, 8, 9, 7, WHITE_DARK)
    return im


def exclamation():
    im = new(7, 12)
    shape = [
        ".aaaaa.",
        ".abbba.",
        ".abbba.",
        ".abbba.",
        "..aba..",
        "..aba..",
        "..aba..",
        "..aaa..",
        "..aaa..",
        ".abbba.",
        ".abbba.",
        ".aaaaa.",
    ]
    for y, row in enumerate(shape):
        for x, ch in enumerate(row):
            if ch == "a":
                px(im, x, y, OUTLINE_DARK)
            elif ch == "b":
                px(im, x, y, rgba((255, 64, 48)))
    return im


def head_flames():
    """Three frames of a flame for Dad's head, 16x16 each, side by side."""
    frames = [
        [
            "................",
            ".......a........",
            "......aba.......",
            "...a..abba...a..",
            "..aba.abcba.aba.",
            "..abba.abcbaba..",
            ".abcba.abccba...",
            ".abccbaabccbba..",
            "..abccbbcdccba..",
            ".abcccddddcccba.",
            ".abccddeedddcba.",
            "abccdddeeeddccba",
            "abccdddeeeddccba",
            ".abcddeeeeddcba.",
            "..aaaaaaaaaaaa..",
            "................",
        ],
        [
            "................",
            "...a............",
            "..aba.....a.....",
            "..abba...aba..a.",
            "...abba.abba.aba",
            "...abcbaabcbaba.",
            "..abccbabccbba..",
            "..abcccbbcccba..",
            ".abcccdccdccba..",
            ".abccdddddccba..",
            "abccdddeeddccba.",
            "abccddeeeedccba.",
            "abcdddeeeedccba.",
            ".abcddeeeddcba..",
            "..aaaaaaaaaaaa..",
            "................",
        ],
        [
            "................",
            ".........a......",
            "........aba.....",
            ".a.....abba.....",
            "aba...abcba..a..",
            ".aba..abcba.aba.",
            ".abbaabccbaabba.",
            "..abbbbcccbbcba.",
            "..abccbcdccbcba.",
            ".abccddddddcba..",
            ".abccdddeedccba.",
            "abccddeeeeddcba.",
            "abccddeeeeddccba",
            ".abcdddeeeddcba.",
            "..aaaaaaaaaaaa..",
            "................",
        ],
    ]
    colors = {
        "a": rgba((96, 32, 0)),
        "b": rgba((199, 79, 43)),
        "c": rgba((240, 128, 40)),
        "d": rgba((255, 200, 64)),
        "e": rgba((255, 248, 200)),
    }
    sheet = new(16 * len(frames), 16)
    for i, frame in enumerate(frames):
        for y, row in enumerate(frame):
            for x, ch in enumerate(row):
                if ch in colors:
                    sheet.putpixel((i * 16 + x, y), colors[ch])
        # The bottom row is hidden behind his head.
        for x in range(16):
            sheet.putpixel((i * 16 + x, 14), CLEAR)
    return sheet


# ---------------------------------------------------------------- MBK

HAIR = (48, 32, 32, 255)
HAIR_SHINE = (88, 64, 64, 255)
SKIN = [(208, 122, 82, 255), (226, 142, 98, 255)]


def fit(im, w=16, h=24):
    """Put a character on a w x h cell, centred and standing on the bottom row."""
    bbox = im.getbbox()
    im = im.crop(bbox)
    if im.width > w:
        # Drop the emptiest outer column.
        left = sum(1 for y in range(im.height) if im.getpixel((0, y))[3])
        right = sum(1 for y in range(im.height) if im.getpixel((im.width - 1, y))[3])
        im = im.crop((1, 0, im.width, im.height)) if left <= right else im.crop((0, 0, im.width - 1, im.height))
    cell = new(w, h)
    paste(cell, im, (w - im.width) // 2, h - im.height)
    return cell


def step(frame, raise_left=True):
    """A walking frame: one foot lifted a pixel. The legs are the rows above the shadow."""
    out = frame.copy()
    half = range(0, 8) if raise_left else range(8, 16)
    feet_top, feet_bottom = 18, 22
    for x in half:
        for y in range(feet_top, feet_bottom + 1):
            out.putpixel((x, y - 1), frame.getpixel((x, y)))
        # Fill the gap the lifted foot leaves with the shadow, or nothing.
        below = frame.getpixel((x, 23))
        out.putpixel((x, feet_bottom), below if below[3] else CLEAR)
    return out


def back_view(front):
    """MBK from behind: the face becomes the back of his head, the rest stays."""
    out = front.copy()
    for y in range(0, 12):
        for x in range(16):
            p = out.getpixel((x, y))
            if p[3] == 0:
                continue
            out.putpixel((x, y), HAIR)
    # A little shine so the head reads as hair, and his ears.
    for x, y in ((6, 3), (7, 3), (5, 4), (9, 2)):
        out.putpixel((x, y), HAIR_SHINE)
    for x, y in ((1, 7), (14, 7)):
        if out.getpixel((x, y))[3]:
            out.putpixel((x, y), SKIN[0])
    return out


def mbk_sheet():
    """
    MBK's walk sheet in the same layout as the other characters (Peniswise.png): 16x24 frames,
    top row Down 1, Down 2, Up 1, Left 1, Left 2; bottom row DownLeft 1, DownLeft 2, UpLeft 1, UpLeft 2, Up 2.
    The diagonals reuse the side and back views, there are no 3/4 drawings of him.
    """
    front = fit(Image.open(MBK_FRONT).convert("RGBA"))
    # MBK Side.png faces left like the sheet's Left frames, the game flips them for right.
    side = fit(Image.open(MBK_SIDE).convert("RGBA"))
    back = back_view(front)

    down = [front, step(front, True)]
    up = [back, step(back, False)]
    left = [side, step(side, True)]

    sheet = new(80, 48)
    top = [down[0], down[1], up[0], left[0], left[1]]
    bottom = [left[0], left[1], up[0], up[1], up[1]]
    for i, frame in enumerate(top):
        paste(sheet, frame, i * 16, 0)
    for i, frame in enumerate(bottom):
        paste(sheet, frame, i * 16, 24)
    return sheet


# ---------------------------------------------------------------- living room doors

def check_living_room_slots():
    """The back wall of the living room has room for the two new doors at these spots (x from, x to)."""
    im = Image.open(LIVING_ROOM).convert("RGBA")
    wall = im.getpixel((100, 20))
    for x0, x1 in ((77, 95), (274, 289)):
        for x in range(x0, x1 + 1):
            for y in (40, 50):
                if im.getpixel((x, y))[:3] not in (wall[:3], (86, 96, 42), (136, 136, 61)):
                    print("warning: something is drawn behind the door at", x, y, im.getpixel((x, y)))
                    return


def main():
    save(dad_room(), "Rooms", "Dad Room.png")
    save(bathroom(), "Rooms", "Bathroom.png")
    save(door_front(19, 34), "Objects", "Door Dad Room.png")
    save(door_front(16, 34), "Objects", "Door Bathroom.png")
    save(toilet(), "Objects", "Toilet.png")
    save(window(False), "Objects", "Bathroom Window.png")
    save(window(True), "Objects", "Bathroom Window MBK.png")
    save(dad_table(), "Objects", "Dad Table.png")
    save(dad_badge(), "Objects", "Dad Badge.png")
    save(exclamation(), "Effects", "Exclamation.png")
    flames = head_flames()
    for i in range(flames.width // 16):
        save(flames.crop((i * 16, 0, i * 16 + 16, 16)), "Effects", "Dad Head Flame %d.png" % (i + 1))
    save(mbk_sheet(), "Characters", "MBK Walk.png")
    check_living_room_slots()


if __name__ == "__main__":
    main()
