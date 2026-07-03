## Game Art Images
To use N64 game art images or videos, place your PNG or BMV files within the `sd:/menu/metadata/` folder.

> [!WARNING]
> Older menu versions may not show boxart anymore. Game boxart is now stored in `sd:/menu/metadata/`, rather than the previous `sd:/menu/boxart/` folder. Please update your folder name and structure/content to ensure compatibility.

> [!TIP]
> As a starting point, here is a link to the latest, menu metadata: [Metadata link](https://github.com/n64-tools/n64-flashcart-menu-metadata/releases), which requires regular and independent updates.

#### Supported file names
- `boxart_front.png` or `boxart_front.bmv` (DEFAULT)
- `boxart_back.png` or `boxart_back.bmv`
- `boxart_top.png` or `boxart_top.bmv`
- `boxart_bottom.png` or `boxart_bottom.bmv`
- `boxart_left.png` or `boxart_left.bmv`
- `boxart_right.png` or `boxart_right.bmv`
- `gamepak_front.png` or `gamepak_front.bmv`
- `gamepak_back.png` or `gamepak_back.bmv`

If both files exist for the same image slot, the `.bmv` video is used first and the `.png` image is used as a fallback.

#### Supported image sizes
Files must be in `PNG` format and use the following dimensions:
* American/European N64 boxart sprites: 158x112
* Japanese N64 boxart sprites: 112x158
* 64DD boxart sprites: 129x112
* GamePak front and back sprites: 158x112
* Boxart top/bottom spines: 158x22
* Boxart left/right spines: 112x22

#### Supported video format
Animated game art uses the menu-specific `.bmv` format. This is not MP4 playback; videos must be converted before they are copied to the SD card.

`.bmv` files support:
* Maximum dimensions: 320x240
* Recommended dimensions: 158x112 for standard box art, 112x158 for Japanese box art, 129x112 for 64DD art
* Large preview dimensions: 320x240
* Recommended frame rate: 5-15 fps
* Pixel format: N64 RGBA16

To convert a video with `ffmpeg` installed:

```sh
python tools/video_to_bmv.py trailer.mp4 boxart_front.bmv --width 158 --height 112 --fps 10 --max-frames 180
```

For a larger 320x240 preview:

```sh
python tools/video_to_bmv.py trailer.mp4 boxart_front.bmv --width 320 --height 240 --fps 15 --max-frames 450
```

Then copy the output to the same metadata path used by PNG art, for example:

```text
sd:/menu/metadata/N/G/E/E/boxart_front.bmv
```

To add audio to an animated preview, place a `.wav64` file with the same base name next to the `.bmv` file:

```text
sd:/menu/metadata/N/G/E/E/boxart_front.bmv
sd:/menu/metadata/N/G/E/E/boxart_front.wav64
```

When audio is present, the menu stops the MP3/music channel before playing the preview audio.

To extract audio from the same source video and convert it to `.wav64`:

```powershell
powershell -ExecutionPolicy Bypass -File tools/video_audio_to_wav64.ps1 C:\Users\Guga\Downloads\trailer.mp4 boxart_front.wav64
```

Images will be loaded by directories using each character (case-sensitive) of the full 4-character Game Code (as identified in the menu ROM information):  
i.e. for GoldenEye NTSC USA (NGEE), this would be `sd:/menu/metadata/N/G/E/E/boxart_front.png`.  
i.e. for GoldenEye PAL (NGEP), this would be `sd:/menu/metadata/N/G/E/P/boxart_front.png`.

To improve compatibility between regions (as a fallback), you may exclude the region ID (last matched directory) for GamePaks to match with 3-character IDs instead:  
i.e. for GoldenEye, this would be `sd:/menu/metadata/N/G/E/boxart_front.png`.

ROMs that use the ["Advanced Homebrew ROM Header"](https://n64brew.dev/wiki/ROM_Header) Game ID (`xEDx`) are matched using the "Game Title" (not the Game Code):
e.g. `sd:/menu/metadata/homebrew/{game title}/boxart_front.png`

**Warning**: Excluding the region ID may show a box art of the wrong region.

#### Iterating through game art images
When added, extra images will be used if available to iterate:
- `boxart_back.png` or `boxart_back.bmv`
- `boxart_top.png` or `boxart_top.bmv`
- `boxart_bottom.png` or `boxart_bottom.bmv`
- `boxart_left.png` or `boxart_left.bmv`
- `boxart_right.png` or `boxart_right.bmv`
- `gamepak_front.png` or `gamepak_front.bmv`
- `gamepak_back.png` or `gamepak_back.bmv`

On the ROM load screen, you can cycle through available images using the **D-pad left**/**C-pad left** and **D-pad right**/**C-pad right** buttons. The menu will display any available images from the list above, skipping images that don't exist.
