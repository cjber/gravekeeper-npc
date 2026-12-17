#!/usr/bin/env python3
"""Draw the mod icons from the Gravekeeper's hand-placed pixel art on a plain background.

The 40 by 40 portrait grid uses the same palette as scripts/draw_sprites.py and is scaled by whole
numbers only: x2 for the 80 px mod icon and x10 for the 400 px store icon. The 30 px icon is the
24 px head sprite centred on the same flat background. Run from the repository root:
python3 scripts/draw_icon.py
"""
from pathlib import Path

from PIL import Image

from draw_sprites import HEAD_ICON, PAL, ROOT, rows, stamp

BACKGROUND = (158, 146, 118)

PORTRAIT_HEAD = rows(40, [
    (16, "oooooooo"),
    (13, "oohhHHHHHHhhoo"),
    (11, "ohhhHHiiiiiHHHHhho"),
    (10, "ohhHHHiiiiiiHHHHHhho"),
    (9, "ohhHHiiiiiiiiHHHHHHho"),
    (9, "ohhHHiiiiiiiiHHHHHHho"),
    (8, "ohHHHiiiiHHHHiiHHHHHHho"),
    (8, "ohhHHHHHHHHHHHHHHHHHHhho"),
    (5, "ohhHHHHHHHHHHHHHHHHHHHHHHhho"),
    (3, "ohhHHHHHHHHHHHHHHHHHHHHHHHHHHhho"),
    (1, "ohhhHHHHHHHHHHHHHHHHHHHHHHHHHHHHhhho"),
    (2, "oooooooooooooooooooooooooooooooooooo"),
    (10, "ouuuuhhsksssssskkssshhhuuo"),
    (9, "ouuuhhsskkksssssssssskkhhhuo"),
    (9, "ouuuhsssssssssssssssssssshhho"),
    (9, "ohuusskkksssSSSSSSSSSSshhho"),
    (9, "ohuusskkksssSSSSSSSSSSshhho"),
    (9, "ohussssssssssssssssssssssso"),
    (9, "ohussssssssssssssssssssssSo"),
    (9, "ohussEEssssssssssEEssssssSo"),
    (9, "ohussEEssssssssssEEssssssSo"),
    (9, "ohussssssssssssssssssssssSo"),
    (9, "ohusssssssssssSSSssssssssSo"),
    (8, "ovwwssssssssssSSSssssssssswo"),
    (7, "ouwwwsssssssssssssssssssSwwwo"),
    (6, "ouwwwwwwwwwwwwwwwwwwwwwwwwwwwo"),
    (6, "ovwwwwvvvwwwwwwwwwwwwwwvvvvwwo"),
    (6, "ovwwwwvvvwwwwwwwwwwwwwwvvvvwwo"),
    (7, "ovwwwwwwvwwwwwwwwwwwwwwvwwwwwo"),
    (7, "ouwwwwwwvwwwwwwwwwwwwwwvwwwwwo"),
    (8, "ovwwwwwwvwwwwwwwwwwwwwwvwwwwo"),
    (8, "ouwwwwwwvwwwwwwwwwwwwwvwwwwwo"),
    (9, "ovwwwwwwvwwwwwwwwwwwwvwwwwwo"),
    (9, "ouwwwwwwvwwwwwwwwwwwvwwwwwo"),
    (10, "ovwwwwwwwvwwwwwwwwwvwwwwwo"),
    (10, "ouwwwwwwwvwwwwwwwwvwwwwwwo"),
])

def centered(width, content):
    return (width - len(content)) // 2, content


COAT = rows(40, [
    centered(40, "oo" + "C" * 22 + "oo"),
    centered(40, "ooh" + "C" + "dd" + "C" * 23 + "choo"),
    centered(40, "ohh" + "C" + "dd" + "C" * 27 + "cchoo"),
    centered(40, "oh" + "CC" + "dd" + "C" * 29 + "cchoo"),
    centered(40, "oh" + "C" + "dd" + "C" * 30 + "ccho"),
    centered(40, "oh" + "C" * 34 + "cho"),
    centered(40, "oh" + "C" * 34 + "cho"),
    centered(40, "oh" + "L" * 34 + "cho"),
    centered(40, "oh" + "LLGGg" + "L" * 29 + "cho"),
    centered(40, "oh" + "C" * 34 + "cho"),
    centered(40, "ohc" + "C" * 32 + "ccho"),
    centered(40, "ohcc" + "C" * 30 + "cccho"),
])

def on_background(sprite: Image.Image, size: int) -> Image.Image:
    canvas = Image.new("RGBA", (size, size), BACKGROUND + (255,))
    canvas.alpha_composite(sprite, ((size - sprite.width) // 2, (size - sprite.height) // 2))
    return canvas


def main() -> None:
    portrait = Image.new("RGBA", (40, 40), (0, 0, 0, 0))
    stamp(portrait, 0, 28, COAT)
    stamp(portrait, 0, 0, PORTRAIT_HEAD)

    icon = on_background(portrait, 40)
    icon.resize((80, 80), Image.NEAREST).save(ROOT / "GravekeeperNPC" / "icon.png")
    (ROOT / "media").mkdir(exist_ok=True)
    icon.resize((400, 400), Image.NEAREST).save(ROOT / "media" / "icon-400.png")

    head = Image.new("RGBA", (24, 24), (0, 0, 0, 0))
    stamp(head, 0, 0, HEAD_ICON)
    on_background(head, 30).save(ROOT / "GravekeeperNPC" / "icon_small.png")


if __name__ == "__main__":
    main()
