from collections import deque
from pathlib import Path
import sys

# pyrefly: ignore [missing-import]
from PIL import Image, ImageFilter


def remove_connected_background(source: Path, destination: Path, threshold: int = 18) -> None:
    image = Image.open(source).convert("RGBA")
    width, height = image.size
    pixels = image.load()
    background = bytearray(width * height)
    queue: deque[tuple[int, int]] = deque()

    def add(x: int, y: int) -> None:
        index = y * width + x
        if not background[index]:
            background[index] = 255
            queue.append((x, y))

    for x in range(width):
        add(x, 0)
        add(x, height - 1)
    for y in range(height):
        add(0, y)
        add(width - 1, y)

    limit = threshold * threshold
    while queue:
        x, y = queue.popleft()
        red, green, blue, _ = pixels[x, y]
        for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
            if nx < 0 or nx >= width or ny < 0 or ny >= height:
                continue
            index = ny * width + nx
            if background[index]:
                continue
            nr, ng, nb, _ = pixels[nx, ny]
            distance = (red - nr) ** 2 + (green - ng) ** 2 + (blue - nb) ** 2
            if distance <= limit:
                background[index] = 255
                queue.append((nx, ny))

    mask = Image.frombytes("L", image.size, bytes(background)).filter(ImageFilter.MaxFilter(3))
    alpha = Image.eval(mask, lambda value: 255 - value)
    image.putalpha(alpha)
    destination.parent.mkdir(parents=True, exist_ok=True)
    image.save(destination)


if __name__ == "__main__":
    remove_connected_background(
        Path(sys.argv[1]),
        Path(sys.argv[2]),
        int(sys.argv[3]) if len(sys.argv) > 3 else 18,
    )
