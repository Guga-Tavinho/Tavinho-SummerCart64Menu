#!/usr/bin/env python3
import argparse
import shutil
import subprocess
import sys
from pathlib import Path


def rgba_to_rgba5551(raw: bytes) -> bytes:
    out = bytearray((len(raw) // 4) * 2)
    j = 0

    for i in range(0, len(raw), 4):
        r = raw[i] >> 3
        g = raw[i + 1] >> 3
        b = raw[i + 2] >> 3
        a = 1 if raw[i + 3] >= 128 else 0
        value = (r << 11) | (g << 6) | (b << 1) | a
        out[j] = (value >> 8) & 0xFF
        out[j + 1] = value & 0xFF
        j += 2

    return bytes(out)


def convert_image(input_path: Path, output_path: Path, width: int, height: int, ffmpeg: str) -> None:
    vf = (
        f"scale={width}:{height}:force_original_aspect_ratio=decrease,"
        f"pad={width}:{height}:(ow-iw)/2:(oh-ih)/2"
    )

    cmd = [
        ffmpeg,
        "-y",
        "-i",
        str(input_path),
        "-vf",
        vf,
        "-frames:v",
        "1",
        "-f",
        "rawvideo",
        "-pix_fmt",
        "rgba",
        "-",
    ]

    proc = subprocess.run(cmd, stdout=subprocess.PIPE, stderr=subprocess.PIPE)
    if proc.returncode != 0:
        sys.stderr.write(proc.stderr.decode("utf-8", errors="replace"))
        raise RuntimeError(f"ffmpeg falhou ao converter: {input_path}")

    expected_size = width * height * 4
    if len(proc.stdout) != expected_size:
        raise RuntimeError(
            f"saida inesperada do ffmpeg: {len(proc.stdout)} bytes, esperado {expected_size}"
        )

    output_path.parent.mkdir(parents=True, exist_ok=True)
    pixels = rgba_to_rgba5551(proc.stdout)

    with output_path.open("wb") as f:
        f.write(b"SCIM")
        f.write(width.to_bytes(2, "big"))
        f.write(height.to_bytes(2, "big"))
        f.write((1).to_bytes(2, "big"))
        f.write((0).to_bytes(2, "big"))
        f.write(len(pixels).to_bytes(4, "big"))
        f.write(pixels)


def main() -> int:
    parser = argparse.ArgumentParser(
        description="Converte uma imagem para .scimg, formato RGBA16 pronto para o screensaver do N64."
    )
    parser.add_argument("input", type=Path, help="Imagem de entrada (.png, .jpg, .jpeg, etc.)")
    parser.add_argument("output", nargs="?", type=Path, help="Arquivo .scimg de saida")
    parser.add_argument("--width", type=int, default=640, help="Largura final. Padrao: 640")
    parser.add_argument("--height", type=int, default=480, help="Altura final. Padrao: 480")
    parser.add_argument("--ffmpeg", default="ffmpeg", help="Caminho do ffmpeg. Padrao: ffmpeg no PATH")
    args = parser.parse_args()

    if not args.input.exists():
        parser.error(f"imagem nao encontrada: {args.input}")

    ffmpeg = shutil.which(args.ffmpeg) or args.ffmpeg
    output = args.output or args.input.with_suffix(".scimg")

    convert_image(args.input, output, args.width, args.height, ffmpeg)
    print(f"Wrote {output}: {args.width}x{args.height}, RGBA16, {output.stat().st_size / 1024:.1f} KiB")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
