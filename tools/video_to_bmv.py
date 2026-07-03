#!/usr/bin/env python3
import argparse
import os
import shutil
import struct
import subprocess
import sys

MAGIC = b"SC64VID\0"


def find_ffmpeg():
    base_dirs = []
    if getattr(sys, "frozen", False):
        base_dirs.append(os.path.dirname(sys.executable))
    base_dirs.append(os.path.dirname(os.path.abspath(__file__)))
    base_dirs.append(os.getcwd())

    candidates = []
    for base_dir in base_dirs:
        candidates.append(os.path.join(base_dir, "bin", "ffmpeg.exe"))
        candidates.append(os.path.join(base_dir, "tools", "bin", "ffmpeg.exe"))
        candidates.append(os.path.join(base_dir, "ffmpeg.exe"))

    for candidate in candidates:
        if os.path.isfile(candidate):
            return candidate

    ffmpeg = shutil.which("ffmpeg")
    if ffmpeg:
        return ffmpeg

    candidates = []
    local_app_data = os.environ.get("LOCALAPPDATA")
    if local_app_data:
        candidates.extend([
            os.path.join(local_app_data, "Microsoft", "WinGet", "Links", "ffmpeg.exe"),
            os.path.join(local_app_data, "JDownloader 2", "tools", "Windows", "ffmpeg", "x64", "ffmpeg.exe"),
            os.path.join(local_app_data, "Programs", "Stremio", "ffmpeg.exe"),
        ])

        winget_packages = os.path.join(local_app_data, "Microsoft", "WinGet", "Packages")
        if os.path.isdir(winget_packages):
            for root, _, files in os.walk(winget_packages):
                if "ffmpeg.exe" in files:
                    candidates.append(os.path.join(root, "ffmpeg.exe"))

    for candidate in candidates:
        if os.path.isfile(candidate):
            return candidate

    return None


def rgb_to_rgba16_be(frame):
    out = bytearray((len(frame) // 3) * 2)
    pos = 0
    for i in range(0, len(frame), 3):
        r = frame[i] >> 3
        g = frame[i + 1] >> 3
        b = frame[i + 2] >> 3
        pixel = (r << 11) | (g << 6) | (b << 1) | 1
        out[pos] = (pixel >> 8) & 0xFF
        out[pos + 1] = pixel & 0xFF
        pos += 2
    return out


def main():
    parser = argparse.ArgumentParser(description="Convert a video file to an SC64 menu boxart video (.bmv).")
    parser.add_argument("input", help="Input video file readable by ffmpeg")
    parser.add_argument("output", help="Output .bmv file")
    parser.add_argument("--width", type=int, default=320, help="Output width, max 320")
    parser.add_argument("--height", type=int, default=240, help="Output height, max 240")
    parser.add_argument("--fps", type=int, default=30, help="Output frame rate, max 30")
    parser.add_argument("--max-frames", type=int, default=900, help="Maximum frames to store")
    parser.add_argument("--no-loop", action="store_true", help="Do not loop the video")
    args = parser.parse_args()

    if args.width <= 0 or args.width > 320 or args.height <= 0 or args.height > 240:
        parser.error("width must be between 1 and 320, and height must be between 1 and 240")
    if args.fps <= 0 or args.fps > 30:
        parser.error("fps must be between 1 and 30")
    if args.max_frames <= 0 or args.max_frames > 65535:
        parser.error("max-frames must be between 1 and 65535")
    ffmpeg = find_ffmpeg()
    if ffmpeg is None:
        parser.error("ffmpeg was not found in PATH")

    vf = (
        f"fps={args.fps},"
        f"scale={args.width}:{args.height}:force_original_aspect_ratio=decrease,"
        f"pad={args.width}:{args.height}:(ow-iw)/2:(oh-ih)/2"
    )
    cmd = [
        ffmpeg,
        "-v", "error",
        "-i", args.input,
        "-vf", vf,
        "-frames:v", str(args.max_frames),
        "-pix_fmt", "rgb24",
        "-f", "rawvideo",
        "-",
    ]

    frame_size = args.width * args.height * 3
    frames = []
    proc = subprocess.Popen(cmd, stdout=subprocess.PIPE)
    try:
        while len(frames) < args.max_frames:
            frame = proc.stdout.read(frame_size)
            if not frame:
                break
            if len(frame) != frame_size:
                raise RuntimeError("ffmpeg returned a partial frame")
            frames.append(rgb_to_rgba16_be(frame))
    finally:
        proc.stdout.close()
        proc.wait()

    if proc.returncode != 0:
        return proc.returncode
    if not frames:
        raise RuntimeError("no frames were generated")

    flags = 0 if args.no_loop else 1
    with open(args.output, "wb") as f:
        f.write(MAGIC)
        f.write(struct.pack("<HHBBH", args.width, args.height, args.fps, flags, len(frames)))
        for frame in frames:
            f.write(frame)

    seconds = len(frames) / args.fps
    print(f"Wrote {args.output}: {len(frames)} frames, {args.width}x{args.height}, {args.fps} fps, {seconds:.1f}s")
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except Exception as exc:
        print(f"error: {exc}", file=sys.stderr)
        raise SystemExit(1)
