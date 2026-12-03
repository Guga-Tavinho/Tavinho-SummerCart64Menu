using System;
using System.Collections.Generic;
using System.Globalization;

// ---------------------------------------------------------------------------
// Idiomas da interface: português (o texto do código), inglês e espanhol.
//
//   L.T("Texto em português")            -> texto no idioma escolhido
//   L.F("{0} jogos no cartão", n)        -> idem, com String.Format
//
// Para traduzir um texto novo, acrescente uma linha A(pt, en, es) abaixo.
// Texto sem tradução aparece em português.
// ---------------------------------------------------------------------------

internal static class L
{
    public static string Code = "pt";
    public static readonly HashSet<string> Missing = new HashSet<string>();
    private static readonly Dictionary<string, string[]> map = new Dictionary<string, string[]>(StringComparer.Ordinal);

    // Idioma salvo nas configurações; sem nada salvo, segue o idioma do Windows.
    public static void Init(string saved)
    {
        string c = (saved ?? "").Trim().ToLowerInvariant();
        if (c != "pt" && c != "en" && c != "es")
        {
            string sys = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            c = sys == "pt" ? "pt" : sys == "es" ? "es" : "en";
        }
        Code = c;
    }

    public static string T(string pt)
    {
        if (pt == null || Code == "pt") return pt;
        string[] v;
        if (map.TryGetValue(pt, out v)) return Code == "es" ? v[1] : v[0];
        lock (Missing) Missing.Add(pt);
        return pt;
    }

    public static string F(string pt, params object[] args)
    {
        return String.Format(T(pt), args);
    }

    private static void A(string pt, string en, string es)
    {
        map[pt] = new string[] { en, es };
    }

    static L()
    {
        // ----- janela principal -----
        A("Meus jogos", "My games", "Mis juegos");
        A("Descanso de tela", "Screensaver", "Salvapantallas");
        A("Instalar firmware", "Install firmware", "Instalar firmware");
        A("Como funciona", "How it works", "Cómo funciona");
        A("Idioma", "Language", "Idioma");
        A("Cartão SD:", "SD card:", "Tarjeta SD:");
        A("Procurar...", "Browse...", "Examinar...");
        A("Escolha a raiz do cartão SD (onde fica o sc64menu.n64)", "Choose the root of the SD card (where sc64menu.n64 is)", "Elija la raíz de la tarjeta SD (donde está el sc64menu.n64)");
        A("Raiz do cartão SD. Usada para preencher as pastas menu\\metadata e menu\\images.", "Root of the SD card. Used for the menu\\metadata and menu\\images folders.", "Raíz de la tarjeta SD. Se usa para las carpetas menu\\metadata y menu\\images.");
        A("Pronto.", "Ready.", "Listo.");
        A("Abrir pasta de saída", "Open output folder", "Abrir carpeta de salida");
        A("Cancelar", "Cancel", "Cancelar");
        A("Limpar registro", "Clear log", "Borrar registro");
        A("Nenhum cartão escolhido", "No card selected", "Ninguna tarjeta elegida");
        A("Pasta não encontrada", "Folder not found", "Carpeta no encontrada");
        A("✓ sc64menu.n64 encontrado", "✓ sc64menu.n64 found", "✓ sc64menu.n64 encontrado");
        A("Sem sc64menu.n64 nesta pasta", "No sc64menu.n64 in this folder", "No hay sc64menu.n64 en esta carpeta");
        A("Vídeos", "Videos", "Vídeos");
        A("Imagens", "Images", "Imágenes");
        A("Todos os arquivos", "All files", "Todos los archivos");
        A("Arquivo da ferramenta não encontrado: ", "Tool file not found: ", "Archivo de la herramienta no encontrado: ");
        A("Saída inesperada do ffmpeg: {0} bytes, esperado {1}.", "Unexpected ffmpeg output: {0} bytes, expected {1}.", "Salida inesperada de ffmpeg: {0} bytes, se esperaban {1}.");
        A("Arquivo muito pequeno para ser uma ROM de N64.", "File too small to be an N64 ROM.", "Archivo demasiado pequeño para ser una ROM de N64.");
        A("Este arquivo não parece ser uma ROM de N64 (magic {0}).", "This file does not look like an N64 ROM (magic {0}).", "Este archivo no parece una ROM de N64 (magic {0}).");
        A("Código interno inválido no header da ROM.", "Invalid internal code in the ROM header.", "Código interno no válido en la cabecera de la ROM.");

        // ----- como funciona -----
        A("Esta ferramenta coloca vídeos, capas e imagens no cartão SD do SummerCart64, já no formato que o firmware lê.",
          "This tool puts videos, covers and images on the SummerCart64 SD card, already in the format the firmware reads.",
          "Esta herramienta pone vídeos, portadas e imágenes en la tarjeta SD del SummerCart64, ya en el formato que lee el firmware.");
        A("Passo a passo", "Step by step", "Paso a paso");
        A("1.  Coloque o cartão SD no computador. Ele aparece sozinho em \"Cartão SD\", no topo da janela. " +
          "Cartão novo ou firmware desatualizada? Use \"Instalar firmware\", no menu ao lado.\n" +
          "2.  Em \"Meus jogos\" aparecem todas as ROMs do cartão, com a capa, o vídeo e o áudio que cada uma já tem.\n" +
          "3.  Escolha um jogo e clique em \"Buscar vídeo local\" (ou arraste o .mp4 até o jogo). " +
          "O vídeo é convertido e gravado direto na pasta certa do cartão.\n" +
          "4.  Tem muitos jogos? Marque os jogos na lista (ou \"Todos\") e clique em \"Buscar vídeos online\" para baixar do GitHub do projeto os vídeos deles.\n" +
          "5.  Em \"Descanso de tela\", adicione as imagens que aparecem quando o console fica parado.\n" +
          "6.  Ejete o cartão com segurança e coloque de volta no SummerCart64.\n\n" +
          "Você não precisa converter nada antes: a ferramenta converte vídeos, áudios e imagens sozinha, " +
          "no formato e no tamanho que o firmware usa.",

          "1.  Insert the SD card into the computer. It shows up by itself under \"SD card\", at the top of the window. " +
          "New card or outdated firmware? Use \"Install firmware\", in the side menu.\n" +
          "2.  \"My games\" lists every ROM on the card, with the cover, video and audio each one already has.\n" +
          "3.  Pick a game and click \"Find local video\" (or drag the .mp4 onto the game). " +
          "The video is converted and saved straight into the right folder on the card.\n" +
          "4.  Lots of games? Check the games in the list (or \"All\") and click \"Find videos online\" to download their videos from the project's GitHub.\n" +
          "5.  In \"Screensaver\", add the images shown when the console is idle.\n" +
          "6.  Safely eject the card and put it back in the SummerCart64.\n\n" +
          "You don't need to convert anything first: the tool converts videos, audio and images by itself, " +
          "to the format and size the firmware uses.",

          "1.  Ponga la tarjeta SD en el ordenador. Aparece sola en \"Tarjeta SD\", arriba en la ventana. " +
          "¿Tarjeta nueva o firmware desactualizado? Use \"Instalar firmware\", en el menú lateral.\n" +
          "2.  En \"Mis juegos\" aparecen todas las ROMs de la tarjeta, con la portada, el vídeo y el audio que ya tiene cada una.\n" +
          "3.  Elija un juego y haga clic en \"Buscar vídeo local\" (o arrastre el .mp4 hasta el juego). " +
          "El vídeo se convierte y se graba directamente en la carpeta correcta de la tarjeta.\n" +
          "4.  ¿Tiene muchos juegos? Marque los juegos en la lista (o \"Todos\") y haga clic en \"Buscar vídeos online\" para descargar sus vídeos del GitHub del proyecto.\n" +
          "5.  En \"Salvapantallas\", añada las imágenes que aparecen cuando la consola está inactiva.\n" +
          "6.  Expulse la tarjeta de forma segura y vuelva a ponerla en el SummerCart64.\n\n" +
          "No necesita convertir nada antes: la herramienta convierte vídeos, audios e imágenes sola, " +
          "en el formato y el tamaño que usa el firmware.");
        A("Onde cada arquivo fica no cartão SD", "Where each file goes on the SD card", "Dónde va cada archivo en la tarjeta SD");
        A("SD:\\\n" +
          "├── sc64menu.n64                 firmware\n" +
          "└── menu\\\n" +
          "    ├── cache\\background.data    plano de fundo\n" +
          "    ├── images\\                  descanso de tela (.scimg)\n" +
          "    └── metadata\\N\\G\\E\\E\\        código interno da ROM\n" +
          "        ├── boxart_front.png     capa\n" +
          "        ├── boxart_front.bmv     vídeo 320x240, 30 fps, 30 s\n" +
          "        ├── boxart_front_small.bmv vídeo 160x120 da lista\n" +
          "        └── boxart_front.wav64   áudio do vídeo",

          "SD:\\\n" +
          "├── sc64menu.n64                 firmware\n" +
          "└── menu\\\n" +
          "    ├── cache\\background.data    background\n" +
          "    ├── images\\                  screensaver (.scimg)\n" +
          "    └── metadata\\N\\G\\E\\E\\        ROM internal code\n" +
          "        ├── boxart_front.png     cover\n" +
          "        ├── boxart_front.bmv     video 320x240, 30 fps, 30 s\n" +
          "        ├── boxart_front_small.bmv 160x120 video for the list\n" +
          "        └── boxart_front.wav64   video audio",

          "SD:\\\n" +
          "├── sc64menu.n64                 firmware\n" +
          "└── menu\\\n" +
          "    ├── cache\\background.data    fondo de pantalla\n" +
          "    ├── images\\                  salvapantallas (.scimg)\n" +
          "    └── metadata\\N\\G\\E\\E\\        código interno de la ROM\n" +
          "        ├── boxart_front.png     portada\n" +
          "        ├── boxart_front.bmv     vídeo 320x240, 30 fps, 30 s\n" +
          "        ├── boxart_front_small.bmv vídeo 160x120 de la lista\n" +
          "        └── boxart_front.wav64   audio del vídeo");
        A("Formatos", "Formats", "Formatos");
        A(".bmv  vídeo pré-convertido para o N64      .wav64  áudio VADPCM, 32000 Hz, estéreo\n" +
          ".scimg  imagem 640x480 pré-tratada para o descanso de tela",
          ".bmv  video pre-converted for the N64      .wav64  VADPCM audio, 32000 Hz, stereo\n" +
          ".scimg  640x480 image pre-processed for the screensaver",
          ".bmv  vídeo preconvertido para la N64      .wav64  audio VADPCM, 32000 Hz, estéreo\n" +
          ".scimg  imagen 640x480 pretratada para el salvapantallas");

        // ----- execução de tarefas -----
        A("Áudio", "Audio", "Audio");
        A("ffmpeg não conseguiu ler a imagem {0}: {1}", "ffmpeg could not read the image {0}: {1}", "ffmpeg no pudo leer la imagen {0}: {1}");
        A("Não foi possível iniciar {0}. Verifique se a pasta tools está completa.", "Could not start {0}. Check that the tools folder is complete.", "No se pudo iniciar {0}. Compruebe que la carpeta tools está completa.");
        A("{0} falhou.", "{0} failed.", "{0} falló.");
        A("\n\nVeja o registro para mais detalhes.", "\n\nSee the log for details.", "\n\nVea el registro para más detalles.");
        A("Cancelando...", "Cancelling...", "Cancelando...");
        A("Aviso: ", "Warning: ", "Aviso: ");
        A("Cancelado pelo usuário.", "Cancelled by the user.", "Cancelado por el usuario.");
        A("{0}: cancelado.", "{0}: cancelled.", "{0}: cancelado.");
        A("ERRO: ", "ERROR: ", "ERROR: ");
        A("{0}: erro.", "{0}: error.", "{0}: error.");
        A("Erro - ", "Error - ", "Error - ");
        A("Concluído em {0}.", "Done in {0}.", "Terminado en {0}.");
        A("{0}: concluído em {1}.", "{0}: done in {1}.", "{0}: terminado en {1}.");
        A("{0} de {1}", "{0} of {1}", "{0} de {1}");
        A("Atenção: arquivos não encontrados ao lado do programa ({0}):", "Warning: files missing next to the program ({0}):", "Atención: faltan archivos junto al programa ({0}):");
        A("Algumas conversões podem falhar. Use o MultiToolsSummerCart64Gui.exe completo.", "Some conversions may fail. Use the full MultiToolsSummerCart64Gui.exe.", "Algunas conversiones pueden fallar. Use el MultiToolsSummerCart64Gui.exe completo.");
        A("Faltam arquivos da ferramenta. Veja o registro.", "Some tool files are missing. See the log.", "Faltan archivos de la herramienta. Vea el registro.");
        A("Uma conversão está em andamento. Cancelar e sair?", "A conversion is in progress. Cancel and exit?", "Hay una conversión en curso. ¿Cancelar y salir?");
        A("Espere a tarefa atual terminar (ou cancele-a).", "Wait for the current task to finish (or cancel it).", "Espere a que termine la tarea actual (o cancélela).");

        // ----- leitura de arquivos -----
        A("Não é um arquivo .scimg válido.", "Not a valid .scimg file.", "No es un archivo .scimg válido.");
        A("Arquivo .scimg incompleto.", "Incomplete .scimg file.", "Archivo .scimg incompleto.");
        A("Não é um vídeo .bmv válido.", "Not a valid .bmv video.", "No es un vídeo .bmv válido.");
        A("Header do .bmv inválido.", "Invalid .bmv header.", "Cabecera del .bmv no válida.");
        A("O .bmv não tem quadros (arquivo incompleto).", "The .bmv has no frames (incomplete file).", "El .bmv no tiene fotogramas (archivo incompleto).");
        A("não é um arquivo .wav64", "not a .wav64 file", "no es un archivo .wav64");
        A("versão {0} do .wav64 não suportada na prévia", ".wav64 version {0} not supported in the preview", "versión {0} del .wav64 no admitida en la vista previa");
        A("header do .wav64 inválido", "invalid .wav64 header", "cabecera del .wav64 no válida");
        A("formato de áudio {0} não suportado na prévia", "audio format {0} not supported in the preview", "formato de audio {0} no admitido en la vista previa");
        A("codebook VADPCM inválido", "invalid VADPCM codebook", "codebook VADPCM no válido");

        // ----- meus jogos -----
        A("Buscar por nome ou código", "Search by name or code", "Buscar por nombre o código");
        A("Todos os jogos", "All games", "Todos los juegos");
        A("Sem vídeo", "No video", "Sin vídeo");
        A("Com vídeo", "With video", "Con vídeo");
        A("Sem capa", "No cover", "Sin portada");
        A("Com capa", "With cover", "Con portada");
        A("Atualizar", "Refresh", "Actualizar");
        A("Jogo", "Game", "Juego");
        A("Código", "Code", "Código");
        A("Capa", "Cover", "Portada");
        A("Vídeo", "Video", "Vídeo");
        A("Pasta da ROM", "ROM folder", "Carpeta ROM");
        A("Tocar o som na prévia", "Play sound in the preview", "Reproducir sonido en la vista previa");
        A("sem capa", "no cover", "sin portada");
        A("Buscar vídeo local", "Find local video", "Buscar vídeo local");
        A("Buscar vídeo online", "Find video online", "Buscar vídeo online");
        A("Abrir pasta", "Open folder", "Abrir carpeta");
        A("Dica: arraste um vídeo ou uma imagem até o jogo na lista (ou até aqui), ou use \"Buscar vídeo online\" " +
          "para baixar do GitHub do projeto. A conversão (vídeo, áudio e tamanho da capa) é feita automaticamente.",
          "Tip: drag a video or an image onto the game in the list (or here), or use \"Find video online\" " +
          "to download it from the project's GitHub. The conversion (video, audio and cover size) is automatic.",
          "Consejo: arrastre un vídeo o una imagen hasta el juego en la lista (o hasta aquí), o use \"Buscar vídeo online\" " +
          "para descargarlo del GitHub del proyecto. La conversión (vídeo, audio y tamaño de la portada) es automática.");
        A("Abrir pasta da mídia", "Open media folder", "Abrir carpeta de medios");
        A("Mostrar a ROM no Explorer", "Show the ROM in Explorer", "Mostrar la ROM en el Explorador");
        A("Copiar caminho da pasta da mídia", "Copy media folder path", "Copiar ruta de la carpeta de medios");
        A("Caminho copiado.", "Path copied.", "Ruta copiada.");
        A("{0} jogo no cartão  ·  {1} com vídeo  ·  {2} com capa", "{0} game on the card  ·  {1} with video  ·  {2} with cover", "{0} juego en la tarjeta  ·  {1} con vídeo  ·  {2} con portada");
        A("{0} jogos no cartão  ·  {1} com vídeo  ·  {2} com capa", "{0} games on the card  ·  {1} with video  ·  {2} with cover", "{0} juegos en la tarjeta  ·  {1} con vídeo  ·  {2} con portada");
        A("Escolha o cartão SD no topo da janela para ver os seus jogos.", "Choose the SD card at the top of the window to see your games.", "Elija la tarjeta SD arriba en la ventana para ver sus juegos.");
        A("Procurando jogos no cartão...", "Looking for games on the card...", "Buscando juegos en la tarjeta...");
        A("Nenhuma ROM (.z64, .n64, .v64) foi encontrada neste cartão.", "No ROM (.z64, .n64, .v64) was found on this card.", "No se encontró ninguna ROM (.z64, .n64, .v64) en esta tarjeta.");
        A("Nenhum jogo corresponde à busca ou ao filtro.", "No game matches the search or filter.", "Ningún juego coincide con la búsqueda o el filtro.");
        A("(raiz)", "(root)", "(raíz)");
        A("Nenhum jogo selecionado", "No game selected", "Ningún juego seleccionado");
        A("Escolha um jogo na lista para ver a capa e o vídeo.", "Pick a game in the list to see its cover and video.", "Elija un juego de la lista para ver la portada y el vídeo.");
        A("Não foi possível ler esta ROM: ", "Could not read this ROM: ", "No se pudo leer esta ROM: ");
        A("ROM ilegível", "Unreadable ROM", "ROM ilegible");
        A("sem título no header", "no title in the header", "sin título en la cabecera");
        A("Código {0}", "Code {0}", "Código {0}");
        A("Pasta no cartão: ", "Folder on the card: ", "Carpeta en la tarjeta: ");
        A("  (será criada)", "  (will be created)", "  (se creará)");
        A("Capa inválida (não abre)", "Invalid cover (won't open)", "Portada no válida (no se abre)");
        A("Sem áudio", "No audio", "Sin audio");
        A("Vídeo com problema", "Broken video", "Vídeo con problemas");
        A("Este jogo ainda não tem vídeo. Mostrando a capa.", "This game has no video yet. Showing the cover.", "Este juego aún no tiene vídeo. Se muestra la portada.");
        A("Este jogo ainda não tem vídeo nem capa. Use \"Buscar vídeo local\" ou arraste um vídeo para cá.",
          "This game has no video or cover yet. Use \"Find local video\" or drag a video here.",
          "Este juego aún no tiene vídeo ni portada. Use \"Buscar vídeo local\" o arrastre un vídeo hasta aquí.");
        A("Gravando no cartão...", "Writing to the card...", "Grabando en la tarjeta...");
        A("A mídia deste jogo está sendo gravada agora.", "This game's media is being written right now.", "Los medios de este juego se están grabando ahora.");
        A("Não foi possível abrir o vídeo", "Could not open the video", "No se pudo abrir el vídeo");
        A("Não foi possível ler o boxart_front.bmv: ", "Could not read boxart_front.bmv: ", "No se pudo leer el boxart_front.bmv: ");
        A("Cartão sendo ejetado", "Card being ejected", "Expulsando la tarjeta");
        A("A prévia parou para o Windows poder ejetar o cartão.", "The preview stopped so Windows can eject the card.", "La vista previa se detuvo para que Windows pueda expulsar la tarjeta.");
        A("Prévia como aparece no N64. Este jogo não tem áudio. Clique para pausar.", "Preview as shown on the N64. This game has no audio. Click to pause.", "Vista previa como aparece en la N64. Este juego no tiene audio. Haga clic para pausar.");
        A("Prévia como aparece no N64, com som. Clique para pausar.", "Preview as shown on the N64, with sound. Click to pause.", "Vista previa como aparece en la N64, con sonido. Haga clic para pausar.");
        A("Prévia como aparece no N64 (som desligado). Clique para pausar.", "Preview as shown on the N64 (sound off). Click to pause.", "Vista previa como aparece en la N64 (sonido apagado). Haga clic para pausar.");
        A("Prévia sem som: não deu para ler o áudio ({0}).", "Preview without sound: could not read the audio ({0}).", "Vista previa sin sonido: no se pudo leer el audio ({0}).");
        A("Pausado. Clique no vídeo para continuar.", "Paused. Click the video to continue.", "En pausa. Haga clic en el vídeo para continuar.");
        A("O cartão SD não está acessível. Confira o cartão no topo da janela.", "The SD card is not accessible. Check the card at the top of the window.", "La tarjeta SD no está accesible. Revise la tarjeta arriba en la ventana.");
        A("Vídeo para {0}", "Video for {0}", "Vídeo para {0}");
        A("\"{0}\" já tem vídeo. Substituir pelo novo?", "\"{0}\" already has a video. Replace it with the new one?", "\"{0}\" ya tiene vídeo. ¿Sustituirlo por el nuevo?");
        A("\"{0}\" já tem capa. Substituir pela nova?", "\"{0}\" already has a cover. Replace it with the new one?", "\"{0}\" ya tiene portada. ¿Sustituirla por la nueva?");
        A("Aplicando vídeo em {0}", "Applying video to {0}", "Aplicando vídeo en {0}");
        A("Vídeo: ", "Video: ", "Vídeo: ");
        A("  Vídeo: 320x240, 30 fps, até 30 s...", "  Video: 320x240, 30 fps, up to 30 s...", "  Vídeo: 320x240, 30 fps, hasta 30 s...");
        A("  Áudio: 32000 Hz, estéreo...", "  Audio: 32000 Hz, stereo...", "  Audio: 32000 Hz, estéreo...");
        A("Convertendo o áudio...", "Converting the audio...", "Convirtiendo el audio...");
        A("  Aviso: não foi possível tirar o áudio deste vídeo ({0}). O vídeo vai sem som.", "  Warning: could not extract the audio from this video ({0}). The video will have no sound.", "  Aviso: no se pudo extraer el audio de este vídeo ({0}). El vídeo irá sin sonido.");
        A("Convertendo o vídeo...", "Converting the video...", "Convirtiendo el vídeo...");
        A("Convertendo o vídeo...  {0} de {1} s", "Converting the video...  {0} of {1} s", "Convirtiendo el vídeo...  {0} de {1} s");
        A("Não foi possível iniciar o ffmpeg. Verifique se a pasta tools\\bin está completa.", "Could not start ffmpeg. Check that the tools\\bin folder is complete.", "No se pudo iniciar ffmpeg. Compruebe que la carpeta tools\\bin está completa.");
        A("O ffmpeg entregou um quadro incompleto.", "ffmpeg returned an incomplete frame.", "ffmpeg devolvió un fotograma incompleto.");
        A("O ffmpeg não conseguiu ler este vídeo.", "ffmpeg could not read this video.", "ffmpeg no pudo leer este vídeo.");
        A("O vídeo não tem nenhum quadro.", "The video has no frames.", "El vídeo no tiene ningún fotograma.");
        A("  {0} quadros ({1} s).", "  {0} frames ({1} s).", "  {0} fotogramas ({1} s).");
        A("Ajustando o tamanho da capa...", "Resizing the cover...", "Ajustando el tamaño de la portada...");
        A("Aplicando capa em {0}", "Applying cover to {0}", "Aplicando portada en {0}");
        A("Gravando no cartão...  {0} de {1}", "Writing to the card...  {0} of {1}", "Grabando en la tarjeta...  {0} de {1}");
        A("  Copiado: ", "  Copied: ", "  Copiado: ");
        A("  Apagado (era do vídeo antigo): ", "  Deleted (from the old video): ", "  Borrado (era del vídeo antiguo): ");
        A("Apagar o vídeo e o áudio de \"{0}\" do cartão?", "Delete the video and audio of \"{0}\" from the card?", "¿Borrar el vídeo y el audio de \"{0}\" de la tarjeta?");
        A("Apagar o vídeo de \"{0}\" do cartão?", "Delete the video of \"{0}\" from the card?", "¿Borrar el vídeo de \"{0}\" de la tarjeta?");
        A("Apagar o áudio de \"{0}\" do cartão?", "Delete the audio of \"{0}\" from the card?", "¿Borrar el audio de \"{0}\" de la tarjeta?");
        A("\n\nOs arquivos são apagados de vez (cartões SD não têm Lixeira).", "\n\nThe files are deleted permanently (SD cards have no Recycle Bin).", "\n\nLos archivos se borran definitivamente (las tarjetas SD no tienen Papelera).");
        A("Vídeo removido de {0}.", "Video removed from {0}.", "Vídeo quitado de {0}.");
        A("Apagar a capa de \"{0}\" do cartão?\n\nO arquivo é apagado de vez (cartões SD não têm Lixeira).",
          "Delete the cover of \"{0}\" from the card?\n\nThe file is deleted permanently (SD cards have no Recycle Bin).",
          "¿Borrar la portada de \"{0}\" de la tarjeta?\n\nEl archivo se borra definitivamente (las tarjetas SD no tienen Papelera).");
        A("Capa removida de {0}.", "Cover removed from {0}.", "Portada quitada de {0}.");
        A("Apagado: ", "Deleted: ", "Borrado: ");
        // Metadados
        A("Metadados", "Metadata", "Metadatos");
        A("Editar metadados...", "Edit metadata...", "Editar metadatos...");
        A("Metadados dos jogos", "Game metadata", "Metadatos de los juegos");
        A("Nome, autor, data de lançamento, classificação e descrições de cada jogo. Ficam no arquivo metadata.ini do jogo, que o menu do N64 mostra na tela do jogo.",
          "Name, author, release date, age rating and descriptions of each game. They are stored in the game's metadata.ini file, which the N64 menu shows on the game screen.",
          "Nombre, autor, fecha de lanzamiento, clasificación y descripciones de cada juego. Se guardan en el archivo metadata.ini del juego, que el menú de la N64 muestra en la pantalla del juego.");
        A("Com metadados", "With metadata", "Con metadatos");
        A("Sem metadados", "Without metadata", "Sin metadatos");
        A("Nome do jogo", "Game name", "Nombre del juego");
        A("Autor (desenvolvedora, editora...)", "Author (developer, publisher...)", "Autor (desarrolladora, editora...)");
        A("Data de lançamento", "Release date", "Fecha de lanzamiento");
        A("Formato AAAA-MM-DD, por exemplo 1997-08-25. Sem o dia, use AAAA-MM ou só AAAA.",
          "Format YYYY-MM-DD, for example 1997-08-25. Without the day, use YYYY-MM or just YYYY.",
          "Formato AAAA-MM-DD, por ejemplo 1997-08-25. Sin el día, use AAAA-MM o solo AAAA.");
        A("AAAA-MM-DD", "YYYY-MM-DD", "AAAA-MM-DD");
        A("Classificação etária", "Age rating", "Clasificación por edad");
        A("Site", "Website", "Sitio web");
        A("Licença open source (código SPDX)", "Open source license (SPDX code)", "Licencia de código abierto (código SPDX)");
        A("Só para jogos open source (homebrew), por exemplo MIT ou GPL-3.0. Nos jogos comerciais, deixe vazio.",
          "Only for open source (homebrew) games, for example MIT or GPL-3.0. Leave it empty for commercial games.",
          "Solo para juegos de código abierto (homebrew), por ejemplo MIT o GPL-3.0. En los juegos comerciales, déjelo vacío.");
        A("Descrição curta", "Short description", "Descripción corta");
        A("Descrição longa", "Long description", "Descripción larga");
        A("Gravada no arquivo description.txt, na mesma pasta. O menu do N64 ainda não mostra este texto; ele fica guardado para outros programas.",
          "Saved in the description.txt file, in the same folder. The N64 menu does not show this text yet; it is kept for other programs.",
          "Se guarda en el archivo description.txt, en la misma carpeta. El menú de la N64 aún no muestra este texto; queda guardado para otros programas.");
        A("Salvar", "Save", "Guardar");
        A("Desfazer alterações", "Undo changes", "Deshacer cambios");
        A("No N64: a descrição curta aparece na tela do jogo; classificação, data, autor, site e licença aparecem em \"Info extra\" (botão L ou Z).",
          "On the N64: the short description appears on the game screen; age rating, date, author, website and license appear under \"Info extra\" (L or Z button).",
          "En la N64: la descripción corta aparece en la pantalla del juego; clasificación, fecha, autor, sitio web y licencia aparecen en \"Info extra\" (botón L o Z).");
        A("{0} jogo no cartão  ·  {1} com metadados", "{0} game on the card  ·  {1} with metadata", "{0} juego en la tarjeta  ·  {1} con metadatos");
        A("{0} jogos no cartão  ·  {1} com metadados", "{0} games on the card  ·  {1} with metadata", "{0} juegos en la tarjeta  ·  {1} con metadatos");
        A("Escolha um jogo na lista para editar os metadados.", "Pick a game in the list to edit its metadata.", "Elija un juego de la lista para editar sus metadatos.");
        A("Código: ", "Code: ", "Código: ");
        A("Este jogo usa o arquivo {0}, ao lado da ROM, que o menu lê antes do metadata.ini. Ele é um .zip e não pode ser editado aqui.",
          "This game uses the file {0}, next to the ROM, which the menu reads before metadata.ini. It is a .zip and cannot be edited here.",
          "Este juego usa el archivo {0}, junto a la ROM, que el menú lee antes que metadata.ini. Es un .zip y no se puede editar aquí.");
        A("O código desta ROM ({0}) não pode virar nome de pasta, então não dá para criar o metadata.ini dela.",
          "This ROM's code ({0}) cannot be used as a folder name, so its metadata.ini cannot be created.",
          "El código de esta ROM ({0}) no puede usarse como nombre de carpeta, así que no se puede crear su metadata.ini.");
        A("Arquivo: ", "File: ", "Archivo: ");
        A("Este jogo ainda não tem metadata.ini. Ao salvar, ele será criado em: ", "This game has no metadata.ini yet. When you save, it will be created at: ", "Este juego aún no tiene metadata.ini. Al guardar, se creará en: ");
        A("Não foi possível ler o metadata.ini: ", "Could not read metadata.ini: ", "No se pudo leer metadata.ini: ");
        A("Não informada", "Not specified", "No indicada");
        A("Livre (todas as idades)", "Everyone (all ages)", "Todas las edades");
        A("10 anos ou mais", "10 and older", "10 años o más");
        A("13 anos ou mais (adolescente)", "13 and older (teen)", "13 años o más (adolescente)");
        A("17 anos ou mais (maduro)", "17 and older (mature)", "17 años o más (maduro)");
        A("18 anos ou mais (adulto)", "18 and older (adults only)", "18 años o más (adulto)");
        A("Não informada (0)", "Not specified (0)", "No indicada (0)");
        A("{0} anos ou mais", "{0} and older", "{0} años o más");
        A("{0} de {1} caracteres. Aparece na tela do jogo no menu do N64.", "{0} of {1} characters. Shown on the game screen in the N64 menu.", "{0} de {1} caracteres. Aparece en la pantalla del juego en el menú de la N64.");
        A("Salvar as alterações nos metadados de \"{0}\"?", "Save the changes to the metadata of \"{0}\"?", "¿Guardar los cambios en los metadatos de \"{0}\"?");
        A("A data de lançamento precisa estar no formato AAAA-MM-DD (ou AAAA-MM, ou AAAA), por exemplo 1997-08-25.",
          "The release date must use the YYYY-MM-DD format (or YYYY-MM, or YYYY), for example 1997-08-25.",
          "La fecha de lanzamiento debe tener el formato AAAA-MM-DD (o AAAA-MM, o AAAA), por ejemplo 1997-08-25.");
        A("A descrição curta pode ter até {0} caracteres.", "The short description can have up to {0} characters.", "La descripción corta puede tener hasta {0} caracteres.");
        A("Este texto é longo demais para o menu do N64 (no máximo 255 bytes; letras com acento contam 2).",
          "This text is too long for the N64 menu (at most 255 bytes; accented letters count as 2).",
          "Este texto es demasiado largo para el menú de la N64 (como máximo 255 bytes; las letras con tilde cuentan 2).");
        A("Metadados gravados: ", "Metadata saved: ", "Metadatos guardados: ");
        A("Descrição longa gravada: ", "Long description saved: ", "Descripción larga guardada: ");
        A("Metadados de {0} gravados.", "Metadata of {0} saved.", "Metadatos de {0} guardados.");
        A("Não foi possível gravar os metadados: ", "Could not save the metadata: ", "No se pudieron guardar los metadatos: ");
        A("Canal no YouTube","YouTube channel", "Canal de YouTube");
        A("Redes sociais", "Social media", "Redes sociales");
        A("Não foi possível abrir o link: ", "Could not open the link: ", "No se pudo abrir el enlace: ");
        A("Remover todos os vídeos...","Remove all videos...", "Quitar todos los vídeos...");
        A("Nenhum jogo do cartão tem vídeo ou áudio.", "No game on the card has a video or audio.", "Ningún juego de la tarjeta tiene vídeo ni audio.");
        A("Apagar o vídeo e o áudio de {0} jogo do cartão?", "Delete the video and audio of {0} game from the card?", "¿Borrar el vídeo y el audio de {0} juego de la tarjeta?");
        A("Apagar o vídeo e o áudio de TODOS os {0} jogos do cartão que têm vídeo?",
          "Delete the video and audio of ALL {0} games on the card that have a video?",
          "¿Borrar el vídeo y el audio de TODOS los {0} juegos de la tarjeta que tienen vídeo?");
        A("\n\nAs capas não são apagadas. Os vídeos e áudios são apagados de vez (cartões SD não têm Lixeira).",
          "\n\nCovers are not deleted. Videos and audio are deleted permanently (SD cards have no Recycle Bin).",
          "\n\nLas portadas no se borran. Los vídeos y audios se borran definitivamente (las tarjetas SD no tienen Papelera).");
        A("Removendo vídeos", "Removing videos", "Quitando vídeos");
        A("Remover vídeos", "Remove videos", "Quitar vídeos");
        A("Removendo vídeos...  jogo {0} de {1}:  ", "Removing videos...  game {0} of {1}:  ", "Quitando vídeos...  juego {0} de {1}:  ");
        A("Removendo vídeos...", "Removing videos...", "Quitando vídeos...");
        A("Vídeo removido de {0} jogo.", "Video removed from {0} game.", "Vídeo quitado de {0} juego.");
        A("Vídeos removidos de {0} jogos.", "Videos removed from {0} games.", "Vídeos quitados de {0} juegos.");
        A("{0} de {1} jogos ficaram sem vídeo. Não deu certo em:\n\n", "{0} of {1} games had their video removed. It failed for:\n\n", "Se quitó el vídeo de {0} de {1} juegos. Falló en:\n\n");
        A("Não foi possível apagar: ", "Could not delete: ", "No se pudo borrar: ");
        A("Aplicando vídeos", "Applying videos", "Aplicando vídeos");
        A("Aplicar vídeos", "Apply videos", "Aplicar vídeos");
        A("Jogo {0} de {1}:  ", "Game {0} of {1}:  ", "Juego {0} de {1}:  ");
        A("  ERRO: ", "  ERROR: ", "  ERROR: ");
        A("{0} de {1} vídeos foram aplicados. Não deu certo em:\n\n", "{0} of {1} videos were applied. It failed for:\n\n", "Se aplicaron {0} de {1} vídeos. Falló en:\n\n");

        // ----- descanso de tela -----
        A("O firmware mostra as imagens de menu\\images uma depois da outra, na ordem do nome do arquivo. " +
          "Qualquer imagem é ajustada para 640x480.",
          "The firmware shows the images in menu\\images one after another, in file name order. " +
          "Any image is fitted to 640x480.",
          "El firmware muestra las imágenes de menu\\images una tras otra, en el orden del nombre del archivo. " +
          "Cualquier imagen se ajusta a 640x480.");
        A("Adicionar imagens...", "Add images...", "Añadir imágenes...");
        A("Remover selecionadas", "Remove selected", "Quitar seleccionadas");
        A("Dica: arraste imagens (.png, .jpg, .bmp, .webp) para a lista para adicioná-las. " +
          "Para mudar a ordem, renomeie os arquivos (ex.: 01, 02, 03...).",
          "Tip: drag images (.png, .jpg, .bmp, .webp) onto the list to add them. " +
          "To change the order, rename the files (e.g. 01, 02, 03...).",
          "Consejo: arrastre imágenes (.png, .jpg, .bmp, .webp) a la lista para añadirlas. " +
          "Para cambiar el orden, cambie el nombre de los archivos (p. ej.: 01, 02, 03...).");
        A("Escolha o cartão SD no topo da janela para ver as imagens do descanso de tela.", "Choose the SD card at the top of the window to see the screensaver images.", "Elija la tarjeta SD arriba en la ventana para ver las imágenes del salvapantallas.");
        A("{0} imagem em menu\\images", "{0} image in menu\\images", "{0} imagen en menu\\images");
        A("{0} imagens em menu\\images", "{0} images in menu\\images", "{0} imágenes en menu\\images");
        A("Nenhuma imagem no descanso de tela ainda.\n\nClique em \"Adicionar imagens...\" ou arraste imagens para cá.",
          "No screensaver images yet.\n\nClick \"Add images...\" or drag images here.",
          "Aún no hay imágenes en el salvapantallas.\n\nHaga clic en \"Añadir imágenes...\" o arrastre imágenes hasta aquí.");
        A("inválida", "invalid", "no válida");
        A("Nenhuma imagem selecionada", "No image selected", "Ninguna imagen seleccionada");
        A("Clique numa imagem para ver em tamanho maior.", "Click an image to see it bigger.", "Haga clic en una imagen para verla más grande.");
        A("{0} imagens selecionadas", "{0} images selected", "{0} imágenes seleccionadas");
        A("posição {0} de {1}", "position {0} of {1}", "posición {0} de {1}");
        A("Não foi possível abrir: ", "Could not open: ", "No se pudo abrir: ");
        A("Escolha o cartão SD no topo da janela.", "Choose the SD card at the top of the window.", "Elija la tarjeta SD arriba en la ventana.");
        A("Imagens para o descanso de tela", "Images for the screensaver", "Imágenes para el salvapantallas");
        A("Nenhuma imagem (.png, .jpg, .bmp, .webp) entre os arquivos escolhidos.", "No image (.png, .jpg, .bmp, .webp) among the chosen files.", "Ninguna imagen (.png, .jpg, .bmp, .webp) entre los archivos elegidos.");
        A("{0} imagem com o mesmo nome já existe no cartão e será substituída. Continuar?", "{0} image with the same name already exists on the card and will be replaced. Continue?", "{0} imagen con el mismo nombre ya existe en la tarjeta y se sustituirá. ¿Continuar?");
        A("{0} imagens com o mesmo nome já existem no cartão e serão substituídas. Continuar?", "{0} images with the same name already exist on the card and will be replaced. Continue?", "{0} imágenes con el mismo nombre ya existen en la tarjeta y se sustituirán. ¿Continuar?");
        A("Adicionando imagens ao descanso de tela", "Adding images to the screensaver", "Añadiendo imágenes al salvapantallas");
        A("Converter imagens", "Convert images", "Convertir imágenes");
        A("Apagar a imagem \"{0}\" do cartão?", "Delete the image \"{0}\" from the card?", "¿Borrar la imagen \"{0}\" de la tarjeta?");
        A("Apagar as {0} imagens selecionadas do cartão?", "Delete the {0} selected images from the card?", "¿Borrar las {0} imágenes seleccionadas de la tarjeta?");
        A("Não foi possível apagar {0}: {1}", "Could not delete {0}: {1}", "No se pudo borrar {0}: {1}");
        A("{0} imagem removida.", "{0} image removed.", "{0} imagen quitada.");
        A("{0} imagens removidas.", "{0} images removed.", "{0} imágenes quitadas.");

        // ----- vídeos online -----
        A("jsDelivr (espelho do GitHub)", "jsDelivr (GitHub mirror)", "jsDelivr (espejo de GitHub)");
        A("lista salva neste computador", "list saved on this computer", "lista guardada en este ordenador");
        A("jsDelivr sem lista de arquivos.", "jsDelivr returned no file list.", "jsDelivr no devolvió la lista de archivos.");
        A("jsDelivr sem vídeos.", "jsDelivr returned no videos.", "jsDelivr no devolvió vídeos.");
        A("O GitHub limitou as consultas deste computador por enquanto (limite por hora). Tente de novo daqui a pouco.",
          "GitHub has limited requests from this computer for now (hourly limit). Try again in a little while.",
          "GitHub ha limitado las consultas de este ordenador por ahora (límite por hora). Vuelva a intentarlo en un rato.");
        A("A pasta de vídeos não foi encontrada no GitHub:\n", "The videos folder was not found on GitHub:\n", "No se encontró la carpeta de vídeos en GitHub:\n");
        A("Não foi possível falar com o GitHub. Confira a internet.", "Could not reach GitHub. Check your internet connection.", "No se pudo conectar con GitHub. Revise la conexión a internet.");
        A("O GitHub respondeu algo inesperado ao listar os vídeos.", "GitHub returned something unexpected when listing the videos.", "GitHub respondió algo inesperado al listar los vídeos.");
        A("Buscando a lista de vídeos online no GitHub...", "Fetching the list of online videos from GitHub...", "Buscando la lista de vídeos online en GitHub...");
        A("Não foi possível buscar os vídeos online.", "Could not fetch the online videos.", "No se pudieron buscar los vídeos online.");
        A("{0} vídeos online disponíveis (lista: {1}).", "{0} online videos available (list: {1}).", "{0} vídeos online disponibles (lista: {1}).");
        A("Vídeo online para {0}", "Online video for {0}", "Vídeo online para {0}");
        A("{0} vídeos no GitHub ({1}). ", "{0} videos on GitHub ({1}). ", "{0} vídeos en GitHub ({1}). ");
        A("O vídeo com o nome deste jogo já está selecionado.", "The video with this game's name is already selected.", "El vídeo con el nombre de este juego ya está seleccionado.");
        A("Nenhum vídeo tem o nome exato deste jogo: procure pelo nome abaixo.", "No video has this game's exact name: search by name below.", "Ningún vídeo tiene el nombre exacto de este juego: busque por nombre abajo.");
        A(" O vídeo é baixado e convertido sozinho.", " The video is downloaded and converted automatically.", " El vídeo se descarga y se convierte automáticamente.");
        A("Baixar e aplicar", "Download and apply", "Descargar y aplicar");
        A("Abrir no GitHub", "Open on GitHub", "Abrir en GitHub");
        A("   (sugestão)", "   (suggested)", "   (sugerido)");
        A("Baixando o vídeo...", "Downloading the video...", "Descargando el vídeo...");
        A(" de {0}", " of {0}", " de {0}");
        A("o download parou no meio ({0} de {1}).", "the download stopped halfway ({0} of {1}).", "la descarga se detuvo a medias ({0} de {1}).");
        A("o arquivo baixado está vazio ou não é um vídeo.", "the downloaded file is empty or not a video.", "el archivo descargado está vacío o no es un vídeo.");
        A("  Baixado: ", "  Downloaded: ", "  Descargado: ");
        A("Vídeo não encontrado no GitHub: ", "Video not found on GitHub: ", "Vídeo no encontrado en GitHub: ");
        A("Não foi possível baixar {0}: {1}", "Could not download {0}: {1}", "No se pudo descargar {0}: {1}");
        A("  Baixando do GitHub: ", "  Downloading from GitHub: ", "  Descargando de GitHub: ");

        // ----- instalar firmware -----
        A("o arquivo é pequeno demais para ser uma firmware.", "the file is too small to be a firmware.", "el archivo es demasiado pequeño para ser un firmware.");
        A("o arquivo está no formato .v64 (bytes trocados). A firmware precisa estar no formato .z64.", "the file is in .v64 format (byte-swapped). The firmware must be in .z64 format.", "el archivo está en formato .v64 (bytes intercambiados). El firmware debe estar en formato .z64.");
        A("o arquivo está no formato .n64 little-endian. A firmware precisa estar no formato .z64.", "the file is in little-endian .n64 format. The firmware must be in .z64 format.", "el archivo está en formato .n64 little-endian. El firmware debe estar en formato .z64.");
        A("o arquivo não é uma ROM de Nintendo 64.", "the file is not a Nintendo 64 ROM.", "el archivo no es una ROM de Nintendo 64.");
        A("sem título", "untitled", "sin título");
        A("dd/MM/yyyy HH:mm", "yyyy-MM-dd HH:mm", "dd/MM/yyyy HH:mm");
        A("  ·  código ", "  ·  code ", "  ·  código ");
        A("Coloca a firmware do SummerCart64 ({0}) na raiz do cartão SD. Se o cartão já tiver uma, ela é substituída.",
          "Puts the SummerCart64 firmware ({0}) in the root of the SD card. If the card already has one, it is replaced.",
          "Pone el firmware del SummerCart64 ({0}) en la raíz de la tarjeta SD. Si la tarjeta ya tiene uno, se sustituye.");
        A("Firmware que será instalada", "Firmware to be installed", "Firmware que se instalará");
        A("Usar outro arquivo .n64...", "Use another .n64 file...", "Usar otro archivo .n64...");
        A("Voltar para a firmware da ferramenta", "Back to the tool's firmware", "Volver al firmware de la herramienta");
        A("No cartão SD", "On the SD card", "En la tarjeta SD");
        A("Guardar uma cópia da firmware atual do cartão (em menu\\backup)", "Keep a copy of the card's current firmware (in menu\\backup)", "Guardar una copia del firmware actual de la tarjeta (en menu\\backup)");
        A("Instalar no cartão", "Install on the card", "Instalar en la tarjeta");
        A("Depois de instalar", "After installing", "Después de instalar");
        A("Ejete o cartão com segurança, coloque no SummerCart64 e ligue o console. " +
          "Se quiser voltar à firmware anterior, use \"Usar outro arquivo .n64...\" e escolha a cópia em menu\\backup " +
          "(o arquivo termina em .n64.bak).",
          "Safely eject the card, put it in the SummerCart64 and turn on the console. " +
          "To go back to the previous firmware, use \"Use another .n64 file...\" and pick the copy in menu\\backup " +
          "(the file ends in .n64.bak).",
          "Expulse la tarjeta de forma segura, póngala en el SummerCart64 y encienda la consola. " +
          "Para volver al firmware anterior, use \"Usar otro archivo .n64...\" y elija la copia en menu\\backup " +
          "(el archivo termina en .n64.bak).");
        A("Escolha a firmware ({0})", "Choose the firmware ({0})", "Elija el firmware ({0})");
        A("Firmware do SummerCart64", "SummerCart64 firmware", "Firmware del SummerCart64");
        A("Este arquivo não pode ser usado como firmware: ", "This file cannot be used as firmware: ", "Este archivo no se puede usar como firmware: ");
        A("A firmware não veio junto da ferramenta (falta tools\\firmware\\{0}). Use \"Usar outro arquivo .n64...\".",
          "The firmware did not come with the tool (tools\\firmware\\{0} is missing). Use \"Use another .n64 file...\".",
          "El firmware no vino con la herramienta (falta tools\\firmware\\{0}). Use \"Usar otro archivo .n64...\".");
        A("Firmware da ferramenta (Tavinho.games)", "The tool's firmware (Tavinho.games)", "Firmware de la herramienta (Tavinho.games)");
        A("Arquivo escolhido: ", "Chosen file: ", "Archivo elegido: ");
        A("O cartão ainda não tem firmware ({0}). Ela será instalada.", "The card has no firmware yet ({0}). It will be installed.", "La tarjeta aún no tiene firmware ({0}). Se instalará.");
        A("✓  O cartão já tem esta mesma firmware.\n", "✓  The card already has this same firmware.\n", "✓  La tarjeta ya tiene este mismo firmware.\n");
        A("Instalar de novo não muda nada, mas pode ser feito (por exemplo, se o arquivo do cartão estiver corrompido).",
          "Installing again changes nothing, but you can do it (for example, if the file on the card is corrupted).",
          "Instalar de nuevo no cambia nada, pero se puede hacer (por ejemplo, si el archivo de la tarjeta está dañado).");
        A("O cartão tem outra firmware, que será substituída:\n", "The card has a different firmware, which will be replaced:\n", "La tarjeta tiene otro firmware, que se sustituirá:\n");
        A("Substituir a firmware do cartão ({0}) por esta?\n\n", "Replace the firmware on the card ({0}) with this one?\n\n", "¿Sustituir el firmware de la tarjeta ({0}) por este?\n\n");
        A("Atual:  ", "Current:  ", "Actual:  ");
        A("Nova:   ", "New:      ", "Nuevo:  ");
        A("\n\nUma cópia da atual fica em menu\\backup.", "\n\nA copy of the current one is kept in menu\\backup.", "\n\nSe guarda una copia del actual en menu\\backup.");
        A("\n\nA atual NÃO será guardada.", "\n\nThe current one will NOT be kept.", "\n\nEl actual NO se guardará.");
        A("O cartão já tem esta mesma firmware. Gravar de novo mesmo assim?", "The card already has this same firmware. Write it again anyway?", "La tarjeta ya tiene este mismo firmware. ¿Grabarlo de nuevo de todos modos?");
        A("Instalando a firmware", "Installing the firmware", "Instalando el firmware");
        A("Guardando a firmware atual...", "Saving the current firmware...", "Guardando el firmware actual...");
        A("  Cópia da firmware antiga: ", "  Copy of the old firmware: ", "  Copia del firmware antiguo: ");
        A("Gravando a firmware no cartão...", "Writing the firmware to the card...", "Grabando el firmware en la tarjeta...");
        A("Conferindo...", "Verifying...", "Verificando...");
        A("A firmware gravada no cartão não confere com o arquivo original. Tente de novo (ou troque o cartão).",
          "The firmware written to the card does not match the original file. Try again (or use another card).",
          "El firmware grabado en la tarjeta no coincide con el archivo original. Inténtelo de nuevo (o cambie la tarjeta).");
        A("  Firmware instalada e conferida: {0} ({1})", "  Firmware installed and verified: {0} ({1})", "  Firmware instalado y verificado: {0} ({1})");
        A("Firmware instalada.", "Firmware installed.", "Firmware instalado.");
        A("Firmware instalada no cartão.\n\nEjete o cartão com segurança e coloque no SummerCart64.",
          "Firmware installed on the card.\n\nSafely eject the card and put it in the SummerCart64.",
          "Firmware instalado en la tarjeta.\n\nExpulse la tarjeta de forma segura y póngala en el SummerCart64.");

        // Metadados online
        A("Buscar metadados online", "Fetch metadata online", "Buscar metadatos en línea");
        A("Não foi possível acessar o GitHub: ", "Could not reach GitHub: ", "No se pudo acceder a GitHub: ");
        A("Buscar online", "Fetch online", "Buscar en línea");
        A("Busca os metadados deste jogo no GitHub do projeto, pelo código da ROM, e preenche os campos. Confira e clique em Salvar.", "Looks up this game's metadata on the project's GitHub by the ROM code and fills in the fields. Check them and click Save.", "Busca los metadatos de este juego en el GitHub del proyecto, por el código de la ROM, y rellena los campos. Revíselos y haga clic en Guardar.");
        A("O código desta ROM ({0}) não tem metadados online.", "This ROM's code ({0}) has no online metadata.", "El código de esta ROM ({0}) no tiene metadatos en línea.");
        A("Buscando os metadados de {0} no GitHub...", "Fetching the metadata for {0} from GitHub...", "Buscando los metadatos de {0} en GitHub...");
        A("Não foi possível buscar os metadados online.", "Could not fetch the online metadata.", "No se pudieron buscar los metadatos en línea.");
        A("Não há metadados online para {0}.", "There is no online metadata for {0}.", "No hay metadatos en línea para {0}.");
        A("Não há metadados online para este jogo (código {0}).", "There is no online metadata for this game (code {0}).", "No hay metadatos en línea para este juego (código {0}).");
        A("Metadados online de {0} preenchidos. Confira e clique em Salvar.", "Online metadata for {0} filled in. Check it and click Save.", "Metadatos en línea de {0} rellenados. Revíselos y haga clic en Guardar.");
        A("Metadados online ({0}) de {1}: ", "Online metadata ({0}) for {1}: ", "Metadatos en línea ({0}) de {1}: ");
        A("Baixando metadados online", "Downloading metadata online", "Descargando metadatos en línea");
        A("Metadados online", "Online metadata", "Metadatos en línea");
        A("Baixando metadados...  jogo {0} de {1}:  ", "Downloading metadata...  game {0} of {1}:  ", "Descargando metadatos...  juego {0} de {1}:  ");
        A("{0} jogos já tinham sido gravados.", "{0} games had already been written.", "{0} juegos ya se habían grabado.");
        A("  Sem metadados online: ", "  No online metadata: ", "  Sin metadatos en línea: ");
        A("Baixando metadados...", "Downloading metadata...", "Descargando metadatos...");
        A("Metadados online gravados em {0} de {1} jogos.", "Online metadata written for {0} of {1} games.", "Metadatos en línea grabados en {0} de {1} juegos.");
        A("{0} de {1} jogos receberam os metadados. Não deu certo em:\n\n", "{0} of {1} games got the metadata. It failed for:\n\n", "{0} de {1} juegos recibieron los metadatos. Falló en:\n\n");
        A("Metadados gravados em {0} de {1} jogos.", "Metadata written for {0} of {1} games.", "Metadatos grabados en {0} de {1} juegos.");
        A("{0} jogo não tem metadados online:", "{0} game has no online metadata:", "{0} juego no tiene metadatos en línea:");
        A("{0} jogos não têm metadados online:", "{0} games have no online metadata:", "{0} juegos no tienen metadatos en línea:");

        // Galeria da prévia
        A("Anterior: vídeo, capa e outras imagens do jogo", "Previous: video, cover and the game's other images", "Anterior: vídeo, portada y otras imágenes del juego");
        A("Próxima: vídeo, capa e outras imagens do jogo", "Next: video, cover and the game's other images", "Siguiente: vídeo, portada y otras imágenes del juego");
        A("Capa (frente)", "Box (front)", "Caja (frente)");
        A("Capa (verso)", "Box (back)", "Caja (reverso)");
        A("Lateral de cima", "Box (top side)", "Lateral superior");
        A("Lateral de baixo", "Box (bottom side)", "Lateral inferior");
        A("Lateral esquerda", "Box (left side)", "Lateral izquierdo");
        A("Lateral direita", "Box (right side)", "Lateral derecho");
        A("Cartucho (frente)", "Cartridge (front)", "Cartucho (frente)");
        A("Cartucho (verso)", "Cartridge (back)", "Cartucho (reverso)");
        A("Imagem", "Image", "Imagen");
        A("Não foi possível abrir a imagem", "Could not open the image", "No se pudo abrir la imagen");
        A("Use < e > para ver o vídeo, a capa e as outras imagens.", "Use < and > to see the video, the cover and the other images.", "Use < y > para ver el vídeo, la portada y las otras imágenes.");

        // Remover a imagem exibida
        A("Apagar a imagem {0} de \"{1}\" do cartão?\n\nO arquivo é apagado de vez (cartões SD não têm Lixeira).", "Delete the image {0} of \"{1}\" from the card?\n\nThe file is deleted for good (SD cards have no Recycle Bin).", "¿Borrar la imagen {0} de \"{1}\" de la tarjeta?\n\nEl archivo se borra definitivamente (las tarjetas SD no tienen Papelera).");
        A("Imagem {0} removida de {1}.", "Image {0} removed from {1}.", "Imagen {0} quitada de {1}.");

        // Espaços vazios da galeria
        A("Sem imagem: {0}", "No image: {0}", "Sin imagen: {0}");
        A("Clique aqui para adicionar", "Click here to add one", "Haga clic aquí para añadirla");
        A("sem imagem", "no image", "sin imagen");
        A("Este jogo ainda não tem vídeo nem capa. Clique na prévia para adicionar a capa, ou use \"Buscar vídeo local\".", "This game has no video or cover yet. Click the preview to add the cover, or use \"Find local video\".", "Este juego aún no tiene vídeo ni portada. Haga clic en la vista previa para añadir la portada, o use \"Buscar vídeo local\".");
        A("Clique na prévia para escolher uma imagem. Ela é ajustada para o tamanho do menu do N64 (até 158x158).", "Click the preview to choose an image. It is resized to fit the N64 menu (up to 158x158).", "Haga clic en la vista previa para elegir una imagen. Se ajusta al tamaño del menú de la N64 (hasta 158x158).");
        A("\"{0}\" já tem a imagem {1}. Substituir pela nova?", "\"{0}\" already has the image {1}. Replace it with the new one?", "\"{0}\" ya tiene la imagen {1}. ¿Sustituirla por la nueva?");
        A("Ajustando o tamanho da imagem...", "Resizing the image...", "Ajustando el tamaño de la imagen...");
        A("Aplicando a imagem {0} em {1}", "Applying the image {0} to {1}", "Aplicando la imagen {0} en {1}");

        // Trocar imagem pela prévia
        A("Clique na imagem para trocar por outra.", "Click the image to replace it.", "Haga clic en la imagen para cambiarla por otra.");

        // Botão Remover
        A("Remover", "Remove", "Quitar");
        A("Apaga do cartão a mídia que está na prévia.", "Deletes the media shown in the preview from the card.", "Borra de la tarjeta el medio que está en la vista previa.");
        A("Apaga do cartão: {0}", "Deletes from the card: {0}", "Borra de la tarjeta: {0}");
        A("vídeo e áudio", "video and audio", "vídeo y audio");

        // Jogos marcados
        A("Todos", "All", "Todos");
        A("Marca ou desmarca todos os jogos da lista.", "Checks or unchecks every game in the list.", "Marca o desmarca todos los juegos de la lista.");
        A("Baixa do GitHub do projeto o vídeo de cada jogo marcado, converte e grava no cartão.", "Downloads the video of each checked game from the project's GitHub, converts it and writes it to the card.", "Descarga del GitHub del proyecto el vídeo de cada juego marcado, lo convierte y lo graba en la tarjeta.");
        A("Marque os jogos na lista (ou \"Todos\") para baixar os vídeos deles.", "Check the games in the list (or \"All\") to download their videos.", "Marque los juegos en la lista (o \"Todos\") para descargar sus vídeos.");
        A("O jogo marcado não tem vídeo online.", "The checked game has no online video.", "El juego marcado no tiene vídeo online.");
        A("Nenhum dos {0} jogos marcados tem vídeo online.", "None of the {0} checked games has an online video.", "Ninguno de los {0} juegos marcados tiene vídeo online.");
        A("{0} dos jogos marcados já tem vídeo, que será substituído pelo do GitHub. Continuar?", "{0} of the checked games already has a video, which will be replaced by the one from GitHub. Continue?", "{0} de los juegos marcados ya tiene vídeo, que se sustituirá por el de GitHub. ¿Continuar?");
        A("{0} dos jogos marcados já têm vídeo, que será substituído pelo do GitHub. Continuar?", "{0} of the checked games already have a video, which will be replaced by the one from GitHub. Continue?", "{0} de los juegos marcados ya tienen vídeo, que se sustituirá por el de GitHub. ¿Continuar?");
        A("  Sem vídeo online: ", "  No online video: ", "  Sin vídeo online: ");
        A("Vídeos aplicados em {0} de {1} jogos marcados.", "Videos applied to {0} of {1} checked games.", "Vídeos aplicados en {0} de {1} juegos marcados.");
        A("{0} jogo não tem vídeo online:", "{0} game has no online video:", "{0} juego no tiene vídeo online:");
        A("{0} jogos não têm vídeo online:", "{0} games have no online video:", "{0} juegos no tienen vídeo online:");

        // Descanso de tela marcado e firmware online
        A("Marca ou desmarca todas as imagens da lista.", "Checks or unchecks every image in the list.", "Marca o desmarca todas las imágenes de la lista.");
        A("Remover marcadas ({0})", "Remove checked ({0})", "Quitar marcadas ({0})");
        A("Aperte a tecla Delete para apagá-las do cartão, ou marque as caixas e use \"Remover marcadas\".", "Press the Delete key to delete them from the card, or check the boxes and use \"Remove checked\".", "Pulse la tecla Supr para borrarlas de la tarjeta, o marque las casillas y use \"Quitar marcadas\".");
        A("Apagar as {0} imagens marcadas do cartão?", "Delete the {0} checked images from the card?", "¿Borrar las {0} imágenes marcadas de la tarjeta?");
        A("Firmware baixada do GitHub (Tavinho.games)", "Firmware downloaded from GitHub (Tavinho.games)", "Firmware descargado de GitHub (Tavinho.games)");
        A("dd/MM/yyyy", "MM/dd/yyyy", "dd/MM/yyyy");
        A("sem conexão com o GitHub (", "no connection to GitHub (", "sin conexión con GitHub (");
        A("nenhuma release do GitHub tem o arquivo {0}.", "no GitHub release has the file {0}.", "ninguna release de GitHub tiene el archivo {0}.");
        A("Procurar atualização online", "Check for update online", "Buscar actualización online");
        A("Procura nas releases do projeto no GitHub uma firmware mais nova e, se houver, baixa e instala no cartão.", "Looks for a newer firmware in the project's GitHub releases and, if there is one, downloads it and installs it on the card.", "Busca en las releases del proyecto en GitHub un firmware más nuevo y, si lo hay, lo descarga y lo instala en la tarjeta.");
        A("Procurando atualização da firmware no GitHub...", "Checking GitHub for a firmware update...", "Buscando actualización del firmware en GitHub...");
        A("Não foi possível procurar a firmware online.", "Could not check for the firmware online.", "No se pudo buscar el firmware online.");
        A("Não foi possível procurar a firmware online: ", "Could not check for the firmware online: ", "No se pudo buscar el firmware online: ");
        A("No GitHub: firmware de {0}  ·  {1} KB  ·  código {2}", "On GitHub: firmware from {0}  ·  {1} KB  ·  code {2}", "En GitHub: firmware del {0}  ·  {1} KB  ·  código {2}");
        A("Há uma firmware nova no GitHub.", "There is a new firmware on GitHub.", "Hay un firmware nuevo en GitHub.");
        A("Há uma firmware nova no GitHub (de {0}, {1} KB).\n\nBaixar agora?", "There is a new firmware on GitHub (from {0}, {1} KB).\n\nDownload it now?", "Hay un firmware nuevo en GitHub (del {0}, {1} KB).\n\n¿Descargarlo ahora?");
        A("O GitHub não informou a versão da firmware; ela será baixada para comparar.", "GitHub didn't report the firmware version; it will be downloaded to compare.", "GitHub no informó la versión del firmware; se descargará para comparar.");
        A("Não deu para consultar a versão da firmware no GitHub agora.\n\nBaixar a firmware da release ({0}) para comparar com a do cartão?", "Couldn't check the firmware version on GitHub right now.\n\nDownload the release firmware ({0}) to compare it with the one on the card?", "No se pudo consultar ahora la versión del firmware en GitHub.\n\n¿Descargar el firmware de la release ({0}) para compararlo con el de la tarjeta?");
        A("O cartão já tem a firmware mais recente.", "The card already has the latest firmware.", "La tarjeta ya tiene el firmware más reciente.");
        A("✓  O cartão já tem a firmware mais recente do GitHub (de {0}).", "✓  The card already has the latest firmware from GitHub (from {0}).", "✓  La tarjeta ya tiene el firmware más reciente de GitHub (del {0}).");
        A("O cartão já tem a firmware mais recente do GitHub. Não há o que atualizar.", "The card already has the latest firmware from GitHub. There is nothing to update.", "La tarjeta ya tiene el firmware más reciente de GitHub. No hay nada que actualizar.");
        A("A firmware que será instalada já é a mais recente do GitHub (de {0}).", "The firmware that will be installed is already the latest from GitHub (from {0}).", "El firmware que se instalará ya es el más reciente de GitHub (del {0}).");
        A("A firmware que será instalada já é a mais recente do GitHub, mas o cartão tem outra.", "The firmware that will be installed is already the latest from GitHub, but the card has a different one.", "El firmware que se instalará ya es el más reciente de GitHub, pero la tarjeta tiene otro.");
        A("Escolha o cartão SD no topo da janela e clique em \"Instalar no cartão\".", "Choose the SD card at the top of the window and click \"Install on the card\".", "Elija la tarjeta SD en la parte superior de la ventana y haga clic en \"Instalar en la tarjeta\".");
        A("Firmware nova baixada do GitHub (de {0}). Ela é a que será instalada.", "New firmware downloaded from GitHub (from {0}). It is the one that will be installed.", "Firmware nuevo descargado de GitHub (del {0}). Es el que se instalará.");
        A("A firmware nova do GitHub está pronta para instalar.", "The new firmware from GitHub is ready to install.", "El firmware nuevo de GitHub está listo para instalar.");
        A("Baixando a firmware do GitHub", "Downloading the firmware from GitHub", "Descargando el firmware de GitHub");
        A("O arquivo baixado não é uma firmware válida: ", "The downloaded file is not a valid firmware: ", "El archivo descargado no es un firmware válido: ");
        A("O arquivo baixado não confere com o do GitHub (SHA-256). Tente de novo.", "The downloaded file doesn't match the one on GitHub (SHA-256). Try again.", "El archivo descargado no coincide con el de GitHub (SHA-256). Inténtelo de nuevo.");
        A("  Firmware baixada e conferida: {0} ({1})", "  Firmware downloaded and verified: {0} ({1})", "  Firmware descargado y verificado: {0} ({1})");
        A("Firmware baixada.", "Firmware downloaded.", "Firmware descargado.");
        A("Baixando a firmware...", "Downloading the firmware...", "Descargando el firmware...");
        A("o download parou no meio. Tente de novo.", "the download stopped halfway. Try again.", "la descarga se detuvo a la mitad. Inténtelo de nuevo.");
        A("A firmware ({0}) não foi encontrada nas releases do GitHub: {1}", "The firmware ({0}) was not found in the GitHub releases: {1}", "El firmware ({0}) no se encontró en las releases de GitHub: {1}");

        // Metadados marcados
        A("Buscar vídeos online", "Find videos online", "Buscar vídeos online");
        A("Buscar vídeos online ({0})", "Find videos online ({0})", "Buscar vídeos online ({0})");
        A("Buscar metadados online ({0})", "Fetch metadata online ({0})", "Buscar metadatos en línea ({0})");
        A("Baixa do GitHub do projeto os metadados de cada jogo marcado e grava direto no cartão.", "Downloads the metadata of each checked game from the project's GitHub and writes it straight to the card.", "Descarga del GitHub del proyecto los metadatos de cada juego marcado y los graba directamente en la tarjeta.");
        A("Marque os jogos na lista (ou \"Todos\") para buscar os metadados deles.", "Check the games in the list (or \"All\") to fetch their metadata.", "Marque los juegos en la lista (o \"Todos\") para buscar sus metadatos.");
        A("{0} dos jogos marcados já tem metadados. Os campos que vierem do GitHub substituem os do cartão. Continuar?", "{0} of the checked games already has metadata. The fields that come from GitHub replace the ones on the card. Continue?", "{0} de los juegos marcados ya tiene metadatos. Los campos que vengan de GitHub sustituyen a los de la tarjeta. ¿Continuar?");
        A("{0} dos jogos marcados já têm metadados. Os campos que vierem do GitHub substituem os do cartão. Continuar?", "{0} of the checked games already have metadata. The fields that come from GitHub replace the ones on the card. Continue?", "{0} de los juegos marcados ya tienen metadatos. Los campos que vengan de GitHub sustituyen a los de la tarjeta. ¿Continuar?");

        // Plano de fundo
        A("O arquivo não é um plano de fundo do SummerCart64 (cabeçalho BKG1).", "The file is not a SummerCart64 background (BKG1 header).", "El archivo no es un fondo de pantalla del SummerCart64 (cabecera BKG1).");
        A("O plano de fundo do cartão está incompleto ou com tamanho inválido.", "The background on the card is incomplete or has an invalid size.", "El fondo de pantalla de la tarjeta está incompleto o tiene un tamaño no válido.");
        A("Plano de fundo", "Background", "Fondo de pantalla");
        A("A imagem que aparece atrás do menu do SummerCart64. Fica no cartão em menu\\cache\\background.data. Qualquer imagem é ajustada para 640x480.", "The image shown behind the SummerCart64 menu. It is stored on the card in menu\\cache\\background.data. Any image is fitted to 640x480.", "La imagen que aparece detrás del menú del SummerCart64. Está en la tarjeta en menu\\cache\\background.data. Cualquier imagen se ajusta a 640x480.");
        A("Plano de fundo atual", "Current background", "Fondo de pantalla actual");
        A("Clique (ou arraste uma imagem até aqui) para trocar o plano de fundo.", "Click (or drag an image here) to change the background.", "Haga clic (o arrastre una imagen aquí) para cambiar el fondo de pantalla.");
        A("Mostrar escurecido, como aparece no console", "Show it darkened, as it looks on the console", "Mostrarlo oscurecido, como aparece en la consola");
        A("Escolher novo plano de fundo...", "Choose a new background...", "Elegir un fondo de pantalla nuevo...");
        A("Guardar uma cópia do plano de fundo atual (em menu\\backup)", "Keep a copy of the current background (in menu\\backup)", "Guardar una copia del fondo de pantalla actual (en menu\\backup)");
        A("Use uma imagem .png, .jpg, .bmp ou .webp. Imagens que não são 4:3 ganham faixas pretas para caber em 640x480. O menu escurece o plano de fundo para o texto ficar legível. Para voltar a um plano de fundo antigo, abra menu\\backup e copie o arquivo de volta para menu\\cache com o nome background.data.", "Use a .png, .jpg, .bmp or .webp image. Images that are not 4:3 get black bars to fit 640x480. The menu darkens the background so the text stays readable. To go back to an old background, open menu\\backup and copy the file back to menu\\cache with the name background.data.", "Use una imagen .png, .jpg, .bmp o .webp. Las imágenes que no son 4:3 reciben franjas negras para caber en 640x480. El menú oscurece el fondo para que el texto se lea bien. Para volver a un fondo anterior, abra menu\\backup y copie el archivo de vuelta a menu\\cache con el nombre background.data.");
        A("Sem plano de fundo\n\nClique aqui para escolher uma imagem", "No background\n\nClick here to choose an image", "Sin fondo de pantalla\n\nHaga clic aquí para elegir una imagen");
        A("O cartão ainda não tem plano de fundo: o menu usa um fundo escuro liso.", "The card doesn't have a background yet: the menu uses a plain dark background.", "La tarjeta todavía no tiene fondo de pantalla: el menú usa un fondo oscuro liso.");
        A("Não foi possível ler o plano de fundo do cartão: ", "Could not read the background on the card: ", "No se pudo leer el fondo de pantalla de la tarjeta: ");
        A("Imagem para o plano de fundo", "Image for the background", "Imagen para el fondo de pantalla");
        A("Escolha uma imagem (.png, .jpg, .bmp, .webp).", "Choose an image (.png, .jpg, .bmp, .webp).", "Elija una imagen (.png, .jpg, .bmp, .webp).");
        A("Trocar o plano de fundo do cartão por \"{0}\"?", "Replace the background on the card with \"{0}\"?", "¿Cambiar el fondo de pantalla de la tarjeta por \"{0}\"?");
        A("\n\nUma cópia do atual fica em menu\\backup.", "\n\nA copy of the current one is kept in menu\\backup.", "\n\nSe guarda una copia del actual en menu\\backup.");
        A("\n\nO atual NÃO será guardado.", "\n\nThe current one will NOT be kept.", "\n\nEl actual NO se guardará.");
        A("Trocando o plano de fundo", "Changing the background", "Cambiando el fondo de pantalla");
        A("Convertendo a imagem para 640x480...", "Converting the image to 640x480...", "Convirtiendo la imagen a 640x480...");
        A("  Cópia do plano de fundo antigo: ", "  Copy of the old background: ", "  Copia del fondo de pantalla anterior: ");
        A("  Plano de fundo gravado: {0} (de {1})", "  Background written: {0} (from {1})", "  Fondo de pantalla grabado: {0} (de {1})");
        A("Plano de fundo trocado.", "Background changed.", "Fondo de pantalla cambiado.");

        // Vídeo da lista (160x120)
        A("  Vídeo da lista: 160x120...", "  List video: 160x120...", "  Vídeo de la lista: 160x120...");
        A("Criando o vídeo da lista...", "Creating the list video...", "Creando el vídeo de la lista...");
    }
}
