from pathlib import Path
import sys

import cv2
import numpy as np


def extract_atlas(source: Path, destination: Path, columns: int, rows: int) -> None:
    source_image = cv2.imread(str(source), cv2.IMREAD_COLOR)
    height, width = source_image.shape[:2]
    cell_width, cell_height = width // columns, height // rows
    output = cv2.cvtColor(source_image, cv2.COLOR_BGR2BGRA)
    output[:, :, 3] = 0

    for row in range(rows):
        for column in range(columns):
            x0, y0 = column * cell_width, row * cell_height
            cell = source_image[y0:y0 + cell_height, x0:x0 + cell_width]
            mask = np.zeros(cell.shape[:2], np.uint8)
            background_model = np.zeros((1, 65), np.float64)
            foreground_model = np.zeros((1, 65), np.float64)
            rectangle = (12, 8, cell_width - 24, cell_height - 16)
            cv2.grabCut(cell, mask, rectangle, background_model, foreground_model, 8, cv2.GC_INIT_WITH_RECT)
            foreground = np.where((mask == cv2.GC_FGD) | (mask == cv2.GC_PR_FGD), 255, 0).astype("uint8")
            foreground = cv2.morphologyEx(foreground, cv2.MORPH_OPEN, np.ones((2, 2), np.uint8))
            foreground = cv2.GaussianBlur(foreground, (3, 3), 0)
            output[y0:y0 + cell_height, x0:x0 + cell_width, 3] = foreground

    destination.parent.mkdir(parents=True, exist_ok=True)
    cv2.imwrite(str(destination), output)


if __name__ == "__main__":
    extract_atlas(Path(sys.argv[1]), Path(sys.argv[2]), int(sys.argv[3]), int(sys.argv[4]))
