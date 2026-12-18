#!/usr/bin/env python3
"""Draw the Gravekeeper sprite sheet and head icon from hand-placed pixel grids.

Every frame is built from hand-drawn body parts and limb poses in a fixed 29-colour palette, at the
game's native 40x56 frame size. Frames 0 and 1 stand idle, 2-15 walk, 16-20 talk and sit, and 21-24
attack with the shovel. Run from the repository root: python3 scripts/draw_sprites.py
"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
NPC_DIR = ROOT / "GravekeeperNPC" / "Content" / "NPCs"
ITEM_DIR = ROOT / "GravekeeperNPC" / "Content" / "Items"

PAL = {
    ".": None,
    "o": (23, 20, 28),    # outline
    "h": (42, 37, 48),    # hat dark
    "H": (63, 54, 68),    # hat mid
    "i": (93, 79, 94),    # hat light
    "b": (42, 33, 30),    # boot dark
    "B": (69, 52, 44),    # boot mid
    "l": (74, 51, 36),    # leather dark
    "L": (107, 74, 50),   # leather mid
    "g": (143, 106, 44),  # brass dark
    "G": (199, 154, 68),  # brass light
    "c": (30, 42, 43),    # coat dark
    "C": (43, 59, 58),    # coat mid
    "d": (60, 80, 76),    # coat light
    "e": (81, 106, 98),   # coat highlight
    "s": (177, 162, 143), # skin
    "S": (138, 124, 108), # skin shade
    "k": (207, 194, 173), # skin light
    "E": (33, 26, 32),    # eye
    "w": (217, 210, 194), # beard light
    "v": (179, 171, 153), # beard mid
    "u": (136, 129, 115), # beard shade
    "m": (74, 80, 92),    # shovel metal dark
    "M": (116, 125, 139), # shovel metal mid
    "N": (167, 177, 188), # shovel metal light
    "t": (82, 55, 33),    # wood dark
    "T": (122, 86, 52),   # wood mid
    "q": (216, 141, 42),  # lantern amber
    "Q": (255, 208, 112), # lantern light
    "r": (110, 82, 56),   # rust/dirt
    "p": (222, 205, 166), # parchment
    "P": (190, 168, 128), # parchment shade
    "x": (96, 74, 52),    # ink
    "X": (160, 48, 46),   # wax light
    "R": (112, 30, 36),   # wax dark
}


def rows(width, spec):
    """Build a grid from (left padding, visible pixels) rows."""
    out = []
    for left, content in spec:
        assert left >= 0 and left + len(content) <= width, (left, len(content), content)
        out.append("." * left + content + "." * (width - left - len(content)))
    return "\n".join(out)


def stamp(canvas, x0, y0, grid):
    for dy, row in enumerate(grid.strip("\n").split("\n")):
        for dx, ch in enumerate(row):
            if ch == ".":
                continue
            x, y = x0 + dx, y0 + dy
            if 0 <= x < canvas.width and 0 <= y < canvas.height:
                canvas.putpixel((x, y), PAL[ch] + (255,))


HEAD = rows(28, [
    (10, "oooooooo"),
    (8, "oohHHHHHHhoo"),
    (7, "ohHHHiiHHHHHho"),
    (6, "ohHHiiiiHHHHHHho"),
    (6, "ohHHiiiiHHHHHHho"),
    (5, "ohhHHHHHHHHHHHHhho"),
    (3, "oohHHHHHHHHHHHHHHHHhoo"),
    (2, "ohhHHHHHHHHHHHHHHHHHHhho"),
    (1, "ohhHHHHHHHHHHHHHHHHHHHHhho"),
    (1, "ohhhHHHHHHHHHHHHHHHHHHhhho"),
    (2, "oooooooooooooooooooooooo"),
    (7, "uuhussssssssssss"),
    (7, "uuhusssssssssssS"),
    (7, "uuhsskkssssEEsss"),
    (7, "ohussskssssEEssss"),
    (7, "ohussssssssssssss"),
    (7, "ovwssssssssssssssS"),
    (7, "ouwwwwwwwwwwwwwwvo"),
    (7, "ovwwwwwwwwwwwwwwwo"),
    (8, "ouwwwwwwwwwwwwwo"),
    (8, "ovwwwvwwwwwwwwvo"),
    (9, "ouwwvwwwwwwwuo"),
    (9, "ovwwvwwwwwwvo"),
    (10, "ovwvwwwwwwvo"),
    (10, "ouwwvwwwwuo"),
    (11, "ouwwvwwwuo"),
    (12, "ovwwvwwvo"),
    (13, "ouwwvuo"),
    (14, "ouuuo"),
])

BODY = rows(20, [
    (3, "oooooooooooooo"),
    (1, "oohhCCCCCCCCCCchoo"),
    (0, "ohhCCddCCCCCCCCchho"),
    (0, "ohCCddCCCCCCCCCCcho"),
    (0, "ohCCdCCCCCCCCCCCcho"),
    (0, "ohCCdCCCCCCCCCCCcho"),
    (0, "ohCCdCCCCCCCCCCCcho"),
    (0, "ohCCCCCCCCCCCCCCCcho"),
    (0, "ohCCcCCCCCCCCCCCccho"),
    (0, "ohCCcCCCCCCCCCCCccho"),
    (0, "ohCCcCCCCCCCCCCCccho"),
    (0, "ohCCcCCCCCCCCCCCccho"),
    (0, "ohLLLLLLLLLLLLLLLcho"),
    (0, "ohLLGGgLLLLLLLLLLcho"),
    (0, "ohCCcCCCCCCCCCCCccho"),
    (0, "ohCCcCCCCCCCCCCCccho"),
    (0, "ohcCcCCCCCCCCCCCccho"),
    (0, "ohccCCCCCCCCCCCCccho"),
    (1, "ohcccCCCCCCCCCcccho"),
    (2, "ohcccccCCCCCccccho"),
    (3, "ohcccccccccccccho"),
    (4, "ohhhhhhhhhhhho"),
])

# Vertical shovel, T-grip at the top and blade at the bottom.
SHOVEL = rows(12, [
    (3, "oooooo"),
    (2, "oTTTTTTo"),
    (2, "oTTTTTTo"),
    (3, "oTTTTo"),
    (4, "otTo"),
] + [(4, "otTo") if i % 2 else (4, "oTTo") for i in range(35)] + [
    (3, "ooToo"),
    (2, "oNNMMoo"),
    (1, "oNNNMMMoo"),
    (1, "oNNMMMMMMo"),
    (1, "oNNMMMMMmmo"),
    (1, "oNMMMMMmmmo"),
    (1, "oMMMMMmmmro"),
    (1, "oMMMMmmmrrr"),
    (2, "oMMMmmmrrr"),
    (2, "oMMmmmmrro"),
    (3, "oMmmmroo"),
    (4, "oMrmro"),
    (5, "oooo"),
])

LANTERN = rows(11, [
    (4, "ooo"),
    (4, "olo"),
    (4, "olo"),
    (3, "oGGGo"),
    (3, "oGlgGo"),
    (3, "olQQlo"),
    (3, "olQQlo"),
    (3, "olqqlo"),
    (3, "oGlgGo"),
    (3, "oGGGo"),
    (4, "ooo"),
])

HAND = rows(11, [
    (4, "ooooooo"),
    (3, "oLssSo"),
    (3, "oLssSo"),
    (3, "ooSSoo"),
    (4, "oo"),
])

LEG_STRAIGHT = [
    ".oCCCCCo",
    "oCCCCCCCo",
    "oCCCCCCCo",
    "oCccCCCCo",
    "oCCCCCCCo",
    "oBBBBBBBo",
    "oBBBBBBBo",
    "oBbbBBBBo",
    "oBBBBBBBo",
    "oBBBBBBBo",
    "ooBBBBBBo",
    ".ooooooo.",
]

LEG_LIFT = [
    "..oCCCCo.",
    ".oCCCCCCo",
    "oCCCCCCCo",
    "oCccCCCCo",
    "oCCCCCCCo",
    "oBBBBBBBo",
    "oBbbBBBBo",
    "oBBBBBBBo",
    "ooBBBBBBo",
    ".ooooooo.",
]

LEG_BACK = [
    "..oCCCCo.",
    ".oCCCCCCo",
    ".oCCCCCCo",
    ".oCccCCCo",
    ".oBBBBBBo",
    ".oBbbBBBo",
    ".oBBBBBBo",
    "..oBBBBBo",
    "..oooooo.",
]

WALK_PHASES = [
    # (back kind, back x, back y, front kind, front x, front y)
    ("straight", 0, 0, "straight", 14, 0),
    ("straight", 0, 0, "lift", 13, -1),
    ("back", 2, -1, "straight", 12, 0),
    ("back", 4, -1, "straight", 11, 0),
    ("straight", 3, 0, "straight", 12, 0),
    ("straight", 1, 0, "lift", 13, -1),
    ("back", 2, -1, "straight", 12, 0),
]

ARM_RAISED = rows(12, [
    (5, "oooo"),
    (4, "oCCco"),
    (3, "oCCco"),
    (2, "oCCco"),
    (1, "oCCco"),
    (1, "oCCco"),
    (0, "oLsso"),
    (0, "oSsSo"),
    (1, "oooo"),
])

ARM_HIGH = rows(12, [
    (5, "ooooo"),
    (4, "oCCco"),
    (3, "oCCco"),
    (3, "oCCco"),
    (2, "oCCco"),
    (1, "oLsso"),
    (1, "oSsSo"),
    (2, "oooo"),
])

SIT_LEGS = rows(24, [
    (0, "o" + "C" * 18 + "BBBB" + "o"),
    (0, "o" + "C" * 5 + "cc" + "C" * 11 + "BBBB" + "o"),
    (0, "o" + "C" * 18 + "BBBB" + "o"),
    (0, "o" + "C" * 18 + "bbbb" + "o"),
    (0, "o" + "B" * 22 + "o"),
    (0, "oo" + "B" * 20 + "oo"),
    (2, "o" * 20),
])

def legs_grid(x, y, kind):
    art = {"straight": LEG_STRAIGHT, "lift": LEG_LIFT, "back": LEG_BACK}[kind]
    grid = Image.new("RGBA", (26, 16), (0, 0, 0, 0))
    stamp(grid, x - 4, y + 2, "\n".join(art))
    return grid


def draw_legs(canvas, phase):
    grid = Image.new("RGBA", (26, 16), (0, 0, 0, 0))
    back_kind, bx, by, front_kind, fx, fy = WALK_PHASES[phase]
    stamp(grid, bx, 2 + by, "\n".join({"straight": LEG_STRAIGHT, "lift": LEG_LIFT, "back": LEG_BACK}[back_kind]))
    stamp(grid, fx, 2 + fy, "\n".join({"straight": LEG_STRAIGHT, "lift": LEG_LIFT, "back": LEG_BACK}[front_kind]))
    canvas.alpha_composite(grid, (6, 39))


def draw_standing(canvas, phase, bob=0, head_dy=0, lantern_dx=0, arm=None):
    draw_legs(canvas, phase)
    stamp(canvas, 10, 23 + bob, BODY)
    stamp(canvas, 29, 4 + bob, SHOVEL)
    stamp(canvas, 27, 27 + bob, HAND)
    stamp(canvas, 6, 2 + bob + head_dy, HEAD)
    stamp(canvas, 5 + lantern_dx, 31 + bob, LANTERN)
    if arm is not None:
        stamp(canvas, 2, 25 + bob, arm)


def flipped_vertical(grid):
    lines = grid.split("\n")
    return "\n".join(reversed(lines))


def draw_shovel_line(canvas, hand_x, hand_y, tip_x, tip_y, blade):
    """A crisp pixel-art diagonal handle with a stamped spade head."""
    steps = max(abs(tip_x - hand_x), abs(tip_y - hand_y))
    for i in range(steps + 1):
        t = i / steps
        x = round(hand_x + (tip_x - hand_x) * t)
        y = round(hand_y + (tip_y - hand_y) * t)
        for ox, oy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
            px, py = x + ox, y + oy
            if 0 <= px < canvas.width and 0 <= py < canvas.height and canvas.getpixel((px, py))[3] == 0:
                canvas.putpixel((px, py), PAL["o"] + (255,))
        if 0 <= x < canvas.width and 0 <= y < canvas.height:
            canvas.putpixel((x, y), PAL["T" if i % 3 else "t"] + (255,))
        if 0 <= x + 1 < canvas.width and y < canvas.height:
            canvas.putpixel((x + 1, y), PAL["t"] + (255,))
    stamp(canvas, tip_x - blade[1], tip_y - blade[2], blade[0])


BLADE_UP = (rows(11, [
    (4, "ooooo"),
    (2, "oNNNNNo"),
    (1, "oNNMMMMMo"),
    (0, "oNNMMMMMMmo"),
    (0, "oNMMMMMMmmo"),
    (0, "oMMMMMmmmro"),
    (1, "oMMMmmmroo"),
    (2, "oMmmmoo"),
    (3, "omoo"),
    (4, "o"),
]), 5, 9)

BLADE_UP_RIGHT = (rows(12, [
    (5, "oooo"),
    (3, "oNNNNNo"),
    (1, "oNNMMMMMo"),
    (0, "oNNMMMMMMmo"),
    (1, "oMMMMMMmmo"),
    (1, "oMMMMMmmro"),
    (4, "oMMMmmro"),
    (6, "oMMro"),
    (7, "oo"),
]), 8, 8)

BLADE_RIGHT = (rows(14, [
    (1, "oooooo"),
    (0, "oNNNMMMMmoo"),
    (0, "oNMMMMMmmrro"),
    (1, "oMMMMmmrrrro"),
    (3, "oMMmmmrrro"),
    (5, "oMmmroo"),
    (7, "ooo"),
]), 11, 3)

BLADE_DOWN_RIGHT = (rows(12, [
    (4, "ooo"),
    (2, "oNNMMo"),
    (1, "oNNMMMMo"),
    (0, "oNNMMMMMMo"),
    (0, "oNMMMMMMmmo"),
    (1, "oMMMMMmmmro"),
    (2, "oMMMmmmroo"),
    (4, "oMmmroo"),
    (6, "omoo"),
    (7, "o"),
]), 8, 2)


def draw_attack(canvas, frame):
    draw_legs(canvas, 0)
    if frame == 21:
        stamp(canvas, 7, 24, BODY)
        stamp(canvas, 6, 2, HEAD)
        stamp(canvas, 5, 31, LANTERN)
        stamp(canvas, 27, 0, flipped_vertical(SHOVEL))
        stamp(canvas, 27, 27, HAND)
    elif frame == 22:
        stamp(canvas, 8, 23, BODY)
        stamp(canvas, 7, 2, HEAD)
        stamp(canvas, 6, 31, LANTERN)
        draw_shovel_line(canvas, 29, 28, 33, 12, BLADE_UP_RIGHT)
        stamp(canvas, 27, 27, HAND)
    elif frame == 23:
        stamp(canvas, 11, 24, BODY)
        stamp(canvas, 9, 3, HEAD)
        stamp(canvas, 7, 32, LANTERN)
        draw_shovel_line(canvas, 29, 29, 34, 31, BLADE_RIGHT)
        stamp(canvas, 27, 28, HAND)
    else:
        stamp(canvas, 10, 23, BODY)
        stamp(canvas, 7, 2, HEAD)
        stamp(canvas, 6, 31, LANTERN)
        draw_shovel_line(canvas, 29, 30, 33, 39, BLADE_DOWN_RIGHT)
        stamp(canvas, 27, 29, HAND)


def render_frame(index):
    canvas = Image.new("RGBA", (40, 56), (0, 0, 0, 0))
    if index == 0:
        draw_standing(canvas, 0)
    elif index == 1:
        draw_standing(canvas, 4, bob=1, head_dy=-1)
    elif 2 <= index <= 15:
        phase = (index - 2) % 7
        bob = 1 if phase in (2, 3, 6) else 0
        lantern_dx = [0, 1, 1, 0, -1, -1, 0][phase]
        draw_standing(canvas, phase, bob=bob, lantern_dx=lantern_dx)
    elif index == 16:
        draw_standing(canvas, 3, arm=ARM_RAISED)
    elif index == 17:
        draw_standing(canvas, 4, head_dy=-1, arm=ARM_HIGH)
    elif index == 18:
        stamp(canvas, 29, 2, SHOVEL)
        stamp(canvas, 10, 27, BODY)
        stamp(canvas, 14, 43, SIT_LEGS)
        stamp(canvas, 27, 32, HAND)
        stamp(canvas, 6, 6, HEAD)
        stamp(canvas, 5, 36, LANTERN)
    elif index == 19:
        draw_standing(canvas, 0, head_dy=1, arm=ARM_RAISED)
    elif index == 20:
        draw_standing(canvas, 4, head_dy=-1, arm=ARM_HIGH)
    else:
        draw_attack(canvas, index)
    return canvas


HEAD_ICON = rows(24, [
    (6, "oooooooooooo"),
    (4, "oohHHHHHHHHHhoo"),
    (3, "ohHHHiiiiiHHHHho"),
    (2, "ohHHiiiiiiHHHHHho"),
    (2, "ohHHiiiiiiHHHHHho"),
    (1, "ohhHHHHHHHHHHHHHHho"),
    (0, "ohHHHHHHHHHHHHHHHHHHho"),
    (0, "ohhhHHHHHHHHHHHHHHhhho"),
    (1, "oooooooooooooooooooooo"),
    (5, "ohuusskkkkkssssshho"),
    (3, "ohuuusskkkkkssssSsho"),
    (3, "ohuussEEssssEEsssSso"),
    (3, "ohuussEEssssEEsssSso"),
    (3, "ohussssssssssssssSso"),
    (3, "ohussssssssSsssssSso"),
    (3, "ovwssssssssssssssswo"),
    (2, "ouwwwwwwwwwwwwwwwwwwvo"),
    (2, "ovwwwwvvwwwwvvwwwwwwwo"),
    (2, "ovwwwwvwwwwwwvwwwwwwvo"),
    (3, "ouwwwwvwwwwwwvwwwwwwo"),
    (4, "ovwwwwvwwwwvwwwwwwvo"),
    (5, "ouwwwwvwwvwwwwwwuo"),
    (6, "ovwwwwwwwvwwwwwvo"),
    (7, "ouwwwvwwwwwvwwuo"),
])


# Writ of Burial: a parchment scroll on two brass rods with a wax seal, drawn at the game's 22 by 30 item size.
WRIT = rows(22, [
    (3, "oooooooooooooooo"),
    (2, "ogGGGGGGGGGGGGGGggo"),
    (3, "oooooooooooooooo"),
    (4, "oPppppppppppPo"),
    (4, "oppxxxxxxxxxpo"),
    (4, "oppppppppppppo"),
    (4, "oppxxxxxxxppPo"),
    (4, "oppppppppppppo"),
    (4, "oppxxxxxxxxxpo"),
    (4, "oppppppppppppo"),
    (4, "oppxxxxxxppPpo"),
    (4, "oppppppppppppo"),
    (4, "oppxxxxxxxxxpo"),
    (4, "oppppppppppppo"),
    (4, "oppxxxxxppppPo"),
    (4, "oppppppppppppo"),
    (4, "oppxxxxxxxxxpo"),
    (4, "oppppppppppppo"),
    (4, "oppppppppppppo"),
    (4, "oppp" + "oooooo" + "pppo"),
    (4, "opp" + "oXXXXXXo" + "ppo"),
    (4, "opp" + "oXRRRRXo" + "ppo"),
    (4, "opp" + "oXRRRRXo" + "ppo"),
    (4, "opp" + "oXXXXXXo" + "ppo"),
    (4, "oppp" + "oooooo" + "pppo"),
    (4, "oPppppppppppPo"),
    (4, "oxxxxxxxxxxxxo"),
    (3, "oooooooooooooooo"),
    (2, "ogGGGGGGGGGGGGGGggo"),
    (3, "oooooooooooooooo"),
])


def main():
    ITEM_DIR.mkdir(parents=True, exist_ok=True)
    writ = Image.new("RGBA", (22, 30), (0, 0, 0, 0))
    stamp(writ, 0, 0, WRIT)
    writ.save(ITEM_DIR / "WritOfBurial.png")

    NPC_DIR.mkdir(parents=True, exist_ok=True)
    sheet = Image.new("RGBA", (40, 56 * 25), (0, 0, 0, 0))
    for index in range(25):
        sheet.alpha_composite(render_frame(index), (0, index * 56))
    sheet.save(NPC_DIR / "Gravekeeper.png")

    head = Image.new("RGBA", (24, 24), (0, 0, 0, 0))
    stamp(head, 0, 0, HEAD_ICON)
    head.save(NPC_DIR / "Gravekeeper_Head.png")


if __name__ == "__main__":
    main()
