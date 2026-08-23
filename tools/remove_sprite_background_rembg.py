from pathlib import Path

# pyrefly: ignore [missing-import]
from PIL import Image
# pyrefly: ignore [missing-import]
from rembg import new_session, remove


SOURCE = Path("Assets/CoffeeTown/Resources/Art/Characters/barista-animation-source-v4.png")
TARGET = Path("Assets/CoffeeTown/Resources/Art/Characters/barista-animation-v4.png")
COLS = 4
ROWS = 2


def main() -> None:
    source = Image.open(SOURCE).convert("RGBA")
    cell_width = source.width // COLS
    cell_height = source.height // ROWS
    output = Image.new("RGBA", source.size, (0, 0, 0, 0))
    session = new_session("u2netp")

    for row in range(ROWS):
        for column in range(COLS):
            bounds = (
                column * cell_width,
                row * cell_height,
                (column + 1) * cell_width,
                (row + 1) * cell_height,
            )
            cell = source.crop(bounds)
            cleaned = remove(
                cell,
                session=session,
                alpha_matting=True,
                alpha_matting_foreground_threshold=235,
                alpha_matting_background_threshold=18,
                alpha_matting_erode_size=5,
            )
            output.alpha_composite(cleaned, (bounds[0], bounds[1]))

    output.save(TARGET)


if __name__ == "__main__":
    main()
