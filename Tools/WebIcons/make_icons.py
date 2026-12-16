"""
Makes the browser and home screen icons of the web build from the existing logo
(Assets/Sprites/Underwhere/Cards/Logo.png): the logo's big "U" in white on black, like the title card.
The logo is hand drawn rather than pixel art, so it is scaled down smoothly; small sizes would lose
its thin lines with nearest-neighbour scaling.

Run from the project folder:  python Tools/WebIcons/make_icons.py
Writes into Assets/WebGLTemplates/Phone, the build copies everything there next to index.html.
"""
import json
import os
from PIL import Image, ImageOps

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
LOGO = os.path.join(ROOT, "Assets", "Sprites", "Underwhere", "Cards", "Logo.png")
CARD = os.path.join(ROOT, "Assets", "Sprites", "Underwhere", "Cards", "Card Logo.png")
OUT = os.path.join(ROOT, "Assets", "WebGLTemplates", "Phone")
BLACK = (0, 0, 0, 255)


def white_on_black(image):
    """The logo is black lines on transparent: make it white lines on black, like the title card."""
    alpha = image.getchannel("A")
    lines = ImageOps.invert(image.convert("RGB").convert("L"))
    mask = Image.composite(lines, Image.new("L", image.size, 0), alpha)
    result = Image.new("RGBA", image.size, BLACK)
    result.paste(Image.new("RGBA", image.size, (255, 255, 255, 255)), (0, 0), mask)
    return result


def square_mark(logo):
    """The big "U" at the start of the logo, on a square with some room around it."""
    u = logo.crop((200, 0, 960, logo.height))  # where the "U" is drawn
    u = u.crop(u.getbbox())
    side = int(max(u.size) * 1.3)
    square = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    square.paste(u, ((side - u.width) // 2, (side - u.height) // 2), u)
    return white_on_black(square)


def main():
    logo = Image.open(LOGO).convert("RGBA")
    mark = square_mark(logo)
    sizes = {"icon-16.png": 16, "icon-32.png": 32, "apple-touch-icon.png": 180, "icon-192.png": 192, "icon-512.png": 512}
    for name, size in sizes.items():
        mark.resize((size, size), Image.LANCZOS).convert("RGB").save(os.path.join(OUT, name))
    mark.convert("RGB").save(os.path.join(OUT, "favicon.ico"), sizes=[(16, 16), (32, 32), (48, 48)])

    # The same icon for Unity's player settings (files in WebGLTemplates aren't imported as textures).
    mark.resize((512, 512), Image.LANCZOS).convert("RGB").save(os.path.join(ROOT, "Assets", "Sprites", "UI", "Game Icon.png"))

    # Shared links show the title card.
    Image.open(CARD).convert("RGB").resize((1200, 960), Image.LANCZOS).crop((0, 165, 1200, 795)).save(os.path.join(OUT, "og-image.png"))

    manifest = {
        "name": "TAPESBOUND",
        "short_name": "TAPESBOUND",
        "start_url": ".",
        "scope": ".",
        "display": "fullscreen",
        "orientation": "any",
        "background_color": "#000000",
        "theme_color": "#000000",
        "icons": [
            {"src": "icon-192.png", "sizes": "192x192", "type": "image/png"},
            {"src": "icon-512.png", "sizes": "512x512", "type": "image/png"},
            {"src": "icon-512.png", "sizes": "512x512", "type": "image/png", "purpose": "maskable"}
        ]
    }
    with open(os.path.join(OUT, "manifest.webmanifest"), "w", encoding="utf-8") as file:
        json.dump(manifest, file, indent=2)
    print("icons written to", OUT)


if __name__ == "__main__":
    main()
