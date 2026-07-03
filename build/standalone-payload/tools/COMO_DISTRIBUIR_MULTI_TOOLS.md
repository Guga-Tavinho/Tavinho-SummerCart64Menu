# Como distribuir o Multi Tools SummerCart64

## Arquivo recomendado

Distribua este arquivo:

```text
tools\MultiToolsSummerCart64.exe
```

Ele e um executavel unico para abrir o menu e converter video `.bmv` e audio
`.wav64` sem instalar Python, FFmpeg, Docker, Dev Container ou libdragon.

Na primeira execucao, o programa extrai internamente as ferramentas necessarias
para esta pasta do Windows:

```text
%LOCALAPPDATA%\MultiToolsSummerCart64
```

Depois disso, ele abre automaticamente o menu principal.

## Ferramentas embutidas

O executavel unico contem:

```text
N64BoxartTools.exe
video_to_bmv.exe
ffmpeg.exe
audioconv64.exe
video_audio_to_wav64.ps1
batch_convert_boxart_videos.ps1
organize_converted_metadata.ps1
show_rom_metadata_path.ps1
```

## Padrao de conversao

As opcoes do menu usam sempre:

```text
Video: 320x240
FPS: 30
Duracao: 30 segundos
Frames: 900
Audio recomendado: 32000 Hz, stereo, wav64 VADPCM versao 6
```

## Observacao sobre audio

O backup antigo usava `audioconv64 --wav-compress 1`, gerando VADPCM. Este
pacote agora inclui um `audioconv64.exe` Windows atualizado, compilado a partir
do libdragon do projeto, entao o usuario final nao precisa de Docker para gerar
o audio correto.

## Alternativa para desenvolvimento

Para editar os scripts ou recompilar o pacote, use os arquivos da pasta `tools`.
Para usuarios finais, distribua apenas:

```text
MultiToolsSummerCart64.exe
```
