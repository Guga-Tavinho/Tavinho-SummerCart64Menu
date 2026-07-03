#include <stdio.h>
#include <string.h>

#include "i18n.h"

typedef struct {
    const char *pt;
    const char *en;
    const char *es;
} i18n_entry_t;

static menu_language_t current_language = MENU_LANGUAGE_PORTUGUESE;

static const i18n_entry_t entries[] = {
    { "Ligado", "On", "Activado" },
    { "Deslig.", "Off", "Desact." },
    { "Imagem", "Image", "Imagen" },
    { "Video", "Video", "Video" },
    { "Portugues", "Portuguese", "Portugues" },
    { "English", "English", "English" },
    { "Espanol", "Spanish", "Espanol" },

    { "Arquivos", "Files", "Archivos" },
    { "Historico", "History", "Historial" },
    { "Favoritos", "Favorites", "Favoritos" },

    { "A: Entrar", "A: Enter", "A: Entrar" },
    { "A: Carregar", "A: Load", "A: Cargar" },
    { "A: Mostrar", "A: Show", "A: Mostrar" },
    { "A: Ver", "A: View", "A: Ver" },
    { "A: Tocar", "A: Play", "A: Reproducir" },
    { "A: Abrir", "A: Open", "A: Abrir" },
    { "A: Info", "A: Info", "A: Info" },
    { "A: Alterar\nB: Voltar", "A: Change\nB: Back", "A: Cambiar\nB: Volver" },
    { "B: Voltar", "B: Back", "B: Volver" },
    { "Start: Ajustes", "Start: Settings", "Start: Ajustes" },
    { "R:  Opcoes", "R: Options", "R: Opciones" },
    { "R: Opcoes\n", "R: Options\n", "R: Opciones\n" },
    { "R: Opcoes avanc.\n", "R: Advanced options\n", "R: Opciones avanz.\n" },
    { "%s\n^%02XB: Voltar^00", "%s\n^%02XB: Back^00", "%s\n^%02XB: Volver^00" },
    { "^%02XStart: Ajustes^00\n^%02XR:  Opcoes^00",
      "^%02XStart: Settings^00\n^%02XR:  Options^00",
      "^%02XStart: Ajustes^00\n^%02XR:  Opciones^00" },
    { "R: Redefinir ajustes\n\n", "R: Reset settings\n\n", "R: Restablecer ajustes\n\n" },
    { "C-\xE2\x96\xBC\xE2\x96\xB2 Rolagem rapida | \xE2\x97\x80\xE2\x96\xB6 Abas \n%s",
      "C-\xE2\x96\xBC\xE2\x96\xB2 Fast scroll | \xE2\x97\x80\xE2\x96\xB6 Tabs \n%s",
      "C-\xE2\x96\xBC\xE2\x96\xB2 Desplaz. rapido | \xE2\x97\x80\xE2\x96\xB6 Pestas \n%s" },
    { "C-\xE2\x96\xBC\xE2\x96\xB2 Rolagem rapida | \xE2\x97\x80\xE2\x96\xB6 Abas \n\n",
      "C-\xE2\x96\xBC\xE2\x96\xB2 Fast scroll | \xE2\x97\x80\xE2\x96\xB6 Tabs \n\n",
      "C-\xE2\x96\xBC\xE2\x96\xB2 Desplaz. rapido | \xE2\x97\x80\xE2\x96\xB6 Pestas \n\n" },

    { "Ver propriedades", "Show properties", "Ver propiedades" },
    { "Excluir item selecionado", "Delete selected item", "Eliminar elemento" },
    { "Definir pasta atual como padrao", "Set current directory as default", "Usar carpeta actual por defecto" },
    { "Extrair item selecionado", "Extract selected item", "Extraer elemento" },
    { "Gerenciador Controller Pak", "Controller Pak manager", "Gestor Controller Pak" },
    { "Configuracoes do menu", "Menu settings", "Ajustes del menu" },
    { "Configuracoes de hora (RTC)", "Time settings (RTC)", "Ajustes de hora (RTC)" },
    { "Informacoes do menu", "Menu information", "Informacion del menu" },
    { "Informacoes do flashcart", "Flashcart information", "Informacion del flashcart" },
    { "Informacoes do N64", "N64 information", "Informacion del N64" },

    { "Adicionar aos favoritos", "Add to favorites", "Agregar a favoritos" },
    { "Automatico", "Automatic", "Automatico" },
    { "Nenhum", "None", "Ninguno" },
    { "Ativar", "Enable", "Activar" },
    { "Desativar", "Disable", "Desactivar" },
    { "Definir tipo CIC", "Set CIC type", "Definir tipo CIC" },
    { "Definir tipo save", "Set save type", "Definir tipo save" },
    { "Definir tipo TV", "Set TV type", "Definir tipo TV" },
    { "Definir ROM autoload", "Set autoload ROM", "Definir ROM autoload" },
    { "Usar cheats", "Use cheats", "Usar cheats" },
    { "Editor de codigos Datel", "Datel code editor", "Editor de codigos Datel" },
    { "Usar patches", "Use patches", "Usar parches" },
    { "Alternar ativo", "Toggle enabled", "Alternar activo" },
    { "Editar endereco", "Edit address", "Editar direccion" },
    { "Editar valor", "Edit value", "Editar valor" },
    { "Editar item selecionado", "Edit selected item", "Editar elemento" },
    { "Resetar item selecionado", "Reset selected item", "Reiniciar elemento" },

    { "Formatar Controller Pak", "Format Controller Pak", "Formatear Controller Pak" },
    { "Excluir uma nota", "Delete a note", "Eliminar una nota" },
    { "Restaurar dump para o Pak", "Restore dump to Pak", "Restaurar dump al Pak" },
    { "Restaurar nota para o Pak", "Restore note to Pak", "Restaurar nota al Pak" },

    { "Mostrar arquivos ocultos", "Show hidden files", "Mostrar archivos ocultos" },
    { "Efeitos sonoros", "Sound effects", "Efectos de sonido" },
    { "Musica de fundo", "Background music", "Musica de fondo" },
    { "Preview dos jogos", "Game previews", "Previews de juegos" },
    { "Audio da preview", "Preview audio", "Audio de preview" },
    { "Fallback preview", "Preview fallback", "Fallback preview" },
    { "Idioma", "Language", "Idioma" },
    { "Descanso de tela", "Screensaver", "Salvapantallas" },
    { "Desligado", "Off", "Desactivado" },
    { "60 segundos", "60 seconds", "60 segundos" },
    { "90 segundos", "90 seconds", "90 segundos" },
    { "120 segundos", "120 seconds", "120 segundos" },
    { "Usar pasta saves", "Use saves folder", "Usar carpeta saves" },
    { "Mostrar pasta saves", "Show saves folder", "Mostrar carpeta saves" },
    { "Mostrar saves", "Show saves", "Mostrar saves" },
    { "Mostrar cheats", "Show cheats", "Mostrar cheats" },
    { "Modo PAL60", "PAL60 mode", "Modo PAL60" },
    { "Barra de carga ROM", "ROM loading bar", "Barra de carga ROM" },
    { "Reinicio rapido ROM", "Fast ROM reboot", "Reinicio rapido ROM" },
    { "Ocultar extensoes ROM", "Hide ROM extensions", "Ocultar extensiones ROM" },
    { "Ocultar tags ROM", "Hide ROM tags", "Ocultar tags ROM" },
    { "Vibracao", "Rumble", "Vibracion" },

    { "CONFIGURACOES DO MENU\n\n", "MENU SETTINGS\n\n", "AJUSTES DEL MENU\n\n" },
    { "\n\n"
      "  Pasta padrao     : %s\n\n"
      "Pressione 'A' para alterar:\n"
      "     Mostrar ocultos : %s\n"
      "     Efeitos sonoros : %s\n"
      "     Musica de fundo : %s\n"
      "     Preview lista   : %s\n"
      "     Audio preview   : %s\n"
      "     Fallback preview: %s\n"
      "     Idioma          : %s\n"
      "     Descanso de tela: %s\n"
      "     Usar pasta saves: %s\n"
      "     Mostrar p. saves: %s\n"
      "     Mostrar saves   : %s\n"
      "     Mostrar cheats  : %s\n"
      "*    Modo PAL60      : %s\n"
      "     Reinicio rapido : %s\n"
      "\n\n"
      "* NOTA: esta opcao pode deixar a tela escura. Se der errado, edite manualmente menu/config.ini no SD para desativar.\n",
      "\n\n"
      "  Default folder   : %s\n\n"
      "Press 'A' to change:\n"
      "     Show hidden    : %s\n"
      "     Sound effects  : %s\n"
      "     Background mus.: %s\n"
      "     Game preview   : %s\n"
      "     Preview audio  : %s\n"
      "     Preview fallback:%s\n"
      "     Language       : %s\n"
      "     Screensaver    : %s\n"
      "     Use saves dir  : %s\n"
      "     Show saves dir : %s\n"
      "     Show saves     : %s\n"
      "     Show cheats    : %s\n"
      "*    PAL60 mode     : %s\n"
      "     Fast reboot    : %s\n"
      "\n\n"
      "* NOTE: this option can make the screen dark. If it fails, edit menu/config.ini on the SD card to disable it.\n",
      "\n\n"
      "  Carpeta defecto : %s\n\n"
      "Presione 'A' para cambiar:\n"
      "     Mostrar ocultos: %s\n"
      "     Efectos sonido : %s\n"
      "     Musica fondo   : %s\n"
      "     Preview juego  : %s\n"
      "     Audio preview  : %s\n"
      "     Fallback prev. : %s\n"
      "     Idioma         : %s\n"
      "     Salvapantallas : %s\n"
      "     Usar saves dir : %s\n"
      "     Mostrar saves d: %s\n"
      "     Mostrar saves  : %s\n"
      "     Mostrar cheats : %s\n"
      "*    Modo PAL60     : %s\n"
      "     Reinicio rapido: %s\n"
      "\n\n"
      "* NOTA: esta opcion puede dejar la pantalla oscura. Si falla, edite menu/config.ini en la SD para desactivarla.\n" },
    { "Redefinir ajustes?\n\nA: Sim, B: Voltar", "Reset settings?\n\nA: Yes, B: Back", "Restablecer ajustes?\n\nA: Si, B: Volver" },
    { "Reinicie o N64 para aplicar!", "Restart the N64 to apply!", "Reinicie el N64 para aplicar!" },
    { "Pressione A para continuar.", "Press A to continue.", "Presione A para continuar." },
    { "A: Sim, B: Voltar", "A: Yes, B: Back", "A: Si, B: Volver" },
    { "Preparando fundo...", "Preparing background...", "Preparando fondo..." },

    { "INFORMACOES DE ENTRADA\n\n%s", "ENTRY INFORMATION\n\n%s", "INFORMACION DE ENTRADA\n\n%s" },
    { "Diretorio", "Directory", "Directorio" },
    { "Arquivo", "File", "Archivo" },
    { " Tamanho: %llu bytes\n Atributos: %s %s\n%s Modificado: %s",
      " Size: %llu bytes\n Attributes: %s %s\n%s Modified: %s",
      " Tamano: %llu bytes\n Atributos: %s %s\n%s Modificado: %s" },
    { " Atributos: %s %s\n%s Modificado: %s",
      " Attributes: %s %s\n%s Modified: %s",
      " Atributos: %s %s\n%s Modificado: %s" },
    { " Type: N64 ROM\n", " Type: N64 ROM\n", " Tipo: ROM N64\n" },
    { " Type: Text file\n", " Type: Text file\n", " Tipo: archivo de texto\n" },
    { " Type: Config file\n", " Type: Config file\n", " Tipo: archivo config\n" },
    { " Type: N64 save\n", " Type: N64 save\n", " Tipo: save N64\n" },
    { " Type: ROM patch\n", " Type: ROM patch\n", " Tipo: parche ROM\n" },
    { " Type: Archive\n", " Type: Archive\n", " Tipo: archivo comprimido\n" },
    { " Type: Image file\n", " Type: Image file\n", " Tipo: imagen\n" },
    { " Type: Music file\n", " Type: Music file\n", " Tipo: musica\n" },
    { " Type: Controller Pak file\n", " Type: Controller Pak file\n", " Tipo: archivo Controller Pak\n" },
    { " Type: Controller Pak note file\n", " Type: Controller Pak note file\n", " Tipo: nota Controller Pak\n" },
    { " Type: Emulator ROM file\n", " Type: Emulator ROM file\n", " Tipo: ROM emulador\n" },
    { " Type: Cheats file\n", " Type: Cheats file\n", " Tipo: archivo cheats\n" },
    { " Type: Unknown file\n", " Type: Unknown file\n", " Tipo: archivo desconocido\n" },
    { "A: Restaurar para Controller Pak\nB: Voltar", "A: Restore to Controller Pak\nB: Back", "A: Restaurar a Controller Pak\nB: Volver" },
    { "A: Restaurar nota para Controller Pak\nB: Voltar", "A: Restore note to Controller Pak\nB: Back", "A: Restaurar nota a Controller Pak\nB: Volver" },

    { "AJUSTAR RELOGIO RTC\n\n\nPara ajustar data e hora do RTC, pressione A.\nVoce tambem pode usar o terminal no PC via USB,\nou um jogo de N64 com suporte a RTC.\n\nData e hora atual: %s\n\n",
      "ADJUST RTC CLOCK\n\n\nTo adjust the RTC date and time, press A.\nYou can also use the PC terminal via USB,\nor an N64 game with RTC support.\n\nCurrent date/time: %s\n\n",
      "AJUSTAR RELOJ RTC\n\n\nPara ajustar la fecha y hora del RTC, presione A.\nTambien puede usar el terminal del PC via USB,\no un juego de N64 con soporte RTC.\n\nFecha/hora actual: %s\n\n" },
    { "AJUSTAR RELOGIO RTC\n\n\nEste cart nao suporta relogio RTC.\nData e hora atual: %s\n\n",
      "ADJUST RTC CLOCK\n\n\nThis cart does not support RTC clock.\nCurrent date/time: %s\n\n",
      "AJUSTAR RELOJ RTC\n\n\nEste cart no soporta reloj RTC.\nFecha/hora actual: %s\n\n" },
    { "A: Ajustar hora\nB: Voltar", "A: Adjust time\nB: Back", "A: Ajustar hora\nB: Volver" },
    { "Cima/Baixo: Ajustar campo\nEsq/Dir: Trocar campo", "Up/Down: Adjust field\nLeft/Right: Change field", "Arriba/Abajo: Ajustar campo\nIzq/Der: Cambiar campo" },
    { "R: Salvar\nB: Voltar", "R: Save\nB: Back", "R: Guardar\nB: Volver" },
    { "Falha ao ajustar hora RTC", "Failed to set RTC time", "Error al ajustar hora RTC" },
    { "RTC nao permite escrita", "RTC is not writable", "RTC no permite escritura" },
    { "Desconhecido", "Unknown", "Desconocido" },

    { "INFORMACOES DO MENU", "MENU INFORMATION", "INFORMACION DEL MENU" },
    { "\n Firmware desenvolvida por Tavinho.games\n Versao do menu: 1.0\n Data do build: 16/06/2026\n\n\n Siga no instagram:\n\thttps://instagram.com/tavinho.games\n Se inscreva no meu canal:\n\thttps://youtube.com/@tavinho-games\n\nAgradecimentos:\n\tLudufre\n",
      "\n Firmware developed by Tavinho.games\n Menu version: 1.0\n Build date: 06/16/2026\n\n\n Follow on Instagram:\n\thttps://instagram.com/tavinho.games\n Subscribe to my channel:\n\thttps://youtube.com/@tavinho-games\n\nThanks:\n\tLudufre\n",
      "\n Firmware desarrollada por Tavinho.games\n Version del menu: 1.0\n Fecha de build: 16/06/2026\n\n\n Siga en Instagram:\n\thttps://instagram.com/tavinho.games\n Suscribete a mi canal:\n\thttps://youtube.com/@tavinho-games\n\nAgradecimientos:\n\tLudufre\n" },
    { "Bibliotecas OSS usadas:\n\n\tlibdragon (UNLICENSE License)\n\tlibspng (BSD 2-Clause License)\n\tminimp3 (CC0 1.0 Universal)\n\tminiz (MIT License)",
      "OSS libraries used:\n\n\tlibdragon (UNLICENSE License)\n\tlibspng (BSD 2-Clause License)\n\tminimp3 (CC0 1.0 Universal)\n\tminiz (MIT License)",
      "Bibliotecas OSS usadas:\n\n\tlibdragon (UNLICENSE License)\n\tlibspng (BSD 2-Clause License)\n\tminimp3 (CC0 1.0 Universal)\n\tminiz (MIT License)" },
    { "L|Z: Bibliotecas OSS\n", "L|Z: OSS libraries\n", "L|Z: Bibliotecas OSS\n" },

    { "INFORMACOES DO FLASHCART\n\n", "FLASHCART INFORMATION\n\n", "INFORMACION DEL FLASHCART\n\n" },
    { "Tipo:\n  %s\n\nFirmware:\n  Versao: %s\n\nRecursos:\n  Virtual 64DD:     %s.\n  Relogio RTC:      %s.\n  Debug USB:        %s.\n  CIC automatico:   %s.\n  Detectar regiao:  %s.\n  Gravar save:      %s.\n  Atualiz. auto FW: %s.\n  Reinicio rapido:  %s.\n\n\n",
      "Type:\n  %s\n\nFirmware:\n  Version: %s\n\nFeatures:\n  Virtual 64DD:     %s.\n  RTC clock:        %s.\n  USB debug:        %s.\n  Auto CIC:         %s.\n  Detect region:    %s.\n  Save writeback:   %s.\n  Auto FW update:   %s.\n  Fast reboot:      %s.\n\n\n",
      "Tipo:\n  %s\n\nFirmware:\n  Version: %s\n\nRecursos:\n  Virtual 64DD:     %s.\n  Reloj RTC:        %s.\n  Debug USB:        %s.\n  CIC automatico:   %s.\n  Detectar region:  %s.\n  Grabar save:      %s.\n  Actualiz. auto FW:%s.\n  Reinicio rapido:  %s.\n\n\n" },
    { "Suportado", "Supported", "Soportado" },
    { "Nao suportado", "Not supported", "No soportado" },
    { "Emulador?", "Emulator?", "Emulador?" },
    { "Tipo:\n", "Type:\n", "Tipo:\n" },
    { "Firmware:\n", "Firmware:\n", "Firmware:\n" },
    { "  Versao: %s\n\n", "  Version: %s\n\n", "  Version: %s\n\n" },
    { "Recursos:\n", "Features:\n", "Recursos:\n" },

    { "INFORMACOES DO N64", "N64 INFORMATION", "INFORMACION DEL N64" },
    { "Expansion PAK %sinserido\n\nControle 1 %sconectado %s\nControle 2 %sconectado %s\nControle 3 %sconectado %s\nControle 4 %sconectado %s\n\n\nDisk Drive fisico conectado: %s\n",
      "Expansion PAK %sinserted\n\nController 1 %sconnected %s\nController 2 %sconnected %s\nController 3 %sconnected %s\nController 4 %sconnected %s\n\n\nPhysical Disk Drive connected: %s\n",
      "Expansion PAK %sinsertado\n\nControl 1 %sconectado %s\nControl 2 %sconectado %s\nControl 3 %sconectado %s\nControl 4 %sconectado %s\n\n\nDisk Drive fisico conectado: %s\n" },
    { "[Rumble Pak inserido]", "[Rumble Pak inserted]", "[Rumble Pak insertado]" },
    { "[Controller Pak inserido]", "[Controller Pak inserted]", "[Controller Pak insertado]" },
    { "[Transfer Pak inserido]", "[Transfer Pak inserted]", "[Transfer Pak insertado]" },
    { "[BIO Sensor inserido]", "[BIO Sensor inserted]", "[BIO Sensor insertado]" },
    { "[Snap Station inserido]", "[Snap Station inserted]", "[Snap Station insertada]" },
    { "[acessorio desconhecido]", "[unknown accessory]", "[accesorio desconocido]" },
    { "nao ", "not ", "no " },

    { "Sem descricao disponivel.", "No description available.", "Sin descripcion disponible." },
    { "Big (padrao)", "Big (default)", "Big (predeterminado)" },
    { "Little (nao suportado)", "Little (not supported)", "Little (no soportado)" },
    { "Bytes trocados", "Byte-swapped", "Bytes intercambiados" },
    { "Cartucho", "Cartridge", "Cartucho" },
    { "Disco", "Disk", "Disco" },
    { "Cartucho (expansivel)", "Cartridge (expandable)", "Cartucho (expandible)" },
    { "Disco (expansivel)", "Disk (expandable)", "Disco (expandible)" },
    { "Obrigatorio", "Required", "Obligatorio" },
    { "Recomendado", "Recommended", "Recomendado" },
    { "Sugerido", "Suggested", "Sugerido" },
    { "Pode exigir patch", "May need patch", "Puede requerir parche" },
    { "Nao necessario", "Not required", "No necesario" },
    { "Suporte", "Supported", "Soportado" },
    { "Nao usado", "Not used", "No usado" },
    { "Sim", "Yes", "Si" },
    { "Nao", "No", "No" },
    { "A: Carregar e iniciar\nB: Voltar\n", "A: Load and start\nB: Back\n", "A: Cargar e iniciar\nB: Volver\n" },
    { "Start: Info avanc.\n◀ Trocar imagem ▶\n", "Start: Adv. info\n◀ Change image ▶\n", "Start: Info avanz.\n◀ Cambiar imagen ▶\n" },
    { "L|Z: Info extra\nR: Opcoes avanc.\n", "L|Z: Extra info\nR: Adv. options\n", "L|Z: Info extra\nR: Opciones avanz.\n" },
    { "Save: %s\nTV: %s\n\nExpPak: %s\nRumble: %s\nTransfer: %s\n\nCheats: %s\nPatches: %s\n",
      "Save: %s\nTV: %s\n\nExpPak: %s\nRumble: %s\nTransfer: %s\n\nCheats: %s\nPatches: %s\n",
      "Save: %s\nTV: %s\n\nExpPak: %s\nRumble: %s\nTransfer: %s\n\nCheats: %s\nParches: %s\n" },
    { "Tipo save:\t\t%s\nRegiao TV:\t\t%s\n\nExpansion PAK:\t%s\nRumble PAK:\t\t%s\nTransfer PAK:\t\t%s\n\nCheats Datel:\t\t%s\nPatches:\t\t\t%s\n",
      "Save type:\t\t%s\nTV region:\t\t%s\n\nExpansion PAK:\t%s\nRumble PAK:\t\t%s\nTransfer PAK:\t\t%s\n\nDatel cheats:\t\t%s\nPatches:\t\t\t%s\n",
      "Tipo save:\t\t%s\nRegion TV:\t\t%s\n\nExpansion PAK:\t%s\nRumble PAK:\t\t%s\nTransfer PAK:\t\t%s\n\nCheats Datel:\t\t%s\nParches:\t\t\t%s\n" },
    { "INFO EXTRA DA ROM\n\nTitulo: %.20s\nClassificacao: %s\nLancamento: %s\nAutor: %s\nWebsite: %s\nLicense: %s\nCodigo jogo: %c%c%c%c\nTipo midia: %s\nVariante: %s\nVersao: %hhu\nCIC: %s\n\n\nPressione L|Z para voltar.\n",
      "EXTRA ROM INFO\n\nTitle: %.20s\nRating: %s\nRelease: %s\nAuthor: %s\nWebsite: %s\nLicense: %s\nGame code: %c%c%c%c\nMedia type: %s\nVariant: %s\nVersion: %hhu\nCIC: %s\n\n\nPress L|Z to go back.\n",
      "INFO EXTRA DE ROM\n\nTitulo: %.20s\nClasificacion: %s\nLanzamiento: %s\nAutor: %s\nWebsite: %s\nLicencia: %s\nCodigo juego: %c%c%c%c\nTipo medio: %s\nVariante: %s\nVersion: %hhu\nCIC: %s\n\n\nPresione L|Z para volver.\n" },
    { "INFO AVANCADA DA ROM\n\nEndereco boot: 0x%08lX\nVersao SDK: %.1f%c\nClock: %.2fMHz\nCheck code: 0x%016llX\nEndianness: %s\n\n\nPressione START para voltar.\n",
      "ADVANCED ROM INFO\n\nBoot address: 0x%08lX\nSDK version: %.1f%c\nClock: %.2fMHz\nCheck code: 0x%016llX\nEndianness: %s\n\n\nPress START to go back.\n",
      "INFO AVANZADA DE ROM\n\nDireccion boot: 0x%08lX\nVersion SDK: %.1f%c\nClock: %.2fMHz\nCheck code: 0x%016llX\nEndianness: %s\n\n\nPresione START para volver.\n" },
    { "Carregando ROM...", "Loading ROM...", "Cargando ROM..." },
    { "A: Carregar jogo\n\n", "A: Load game\n\n", "A: Cargar juego\n\n" },
    { "R: Remover item\n\n", "R: Remove item\n\n", "R: Quitar elemento\n\n" },
    { "â—€ Trocar aba â–¶\n\n", "â—€ Change tab â–¶\n\n", "â—€ Cambiar pestana â–¶\n\n" },
    { "◀ Trocar aba ▶\n\n", "◀ Change tab ▶\n\n", "◀ Cambiar pestana ▶\n\n" },
    { "Informacoes do disco 64DD\n%s", "64DD disk information\n%s", "Informacion del disco 64DD\n%s" },
    { "Usando Game PAK:\t", "Using Game PAK:\t", "Usando Game PAK:\t" },
    { "Disco primario:\n\tRegiao:\t\t%s\n\tID unico:\t%.4s\n\tVersao:\t\t%hhu\n\tTipo disco:\t%d\n\tDiscos troca:\t%d encontrados\n",
      "Primary disk:\n\tRegion:\t\t%s\n\tUnique ID:\t%.4s\n\tVersion:\t%hhu\n\tDisk type:\t%d\n\tSwap disks:\t%d found\n",
      "Disco primario:\n\tRegion:\t\t%s\n\tID unico:\t%.4s\n\tVersion:\t%hhu\n\tTipo disco:\t%d\n\tDiscos cambio:\t%d encontrados\n" },
    { "Vazio", "Empty", "Vacio" },
    { "L|Z: Carregar com ROM\n  R:       Opcoes\n", "L|Z: Load with ROM\n  R:       Options\n", "L|Z: Cargar con ROM\n  R:       Opciones\n" },
    { "R:   Opcoes\n", "R:   Options\n", "R:   Opciones\n" },
    { "Carregar ROM emulada\n", "Load emulated ROM\n", "Cargar ROM emulada\n" },
    { "Sistema emulado: %s\nNome da ROM: %s", "Emulated system: %s\nROM name: %s", "Sistema emulado: %s\nNombre de ROM: %s" },
    { "Carregando ROM emulada...", "Loading emulated ROM...", "Cargando ROM emulada..." },

    { "Couldn't delete directory\nDirectory might not be empty",
      "Couldn't delete directory\nDirectory might not be empty",
      "No se pudo eliminar el directorio\nPuede que no este vacio" },
    { "Couldn't delete file", "Couldn't delete file", "No se pudo eliminar el archivo" },
    { "Couldn't refresh directory contents after delete operation",
      "Couldn't refresh directory contents after delete operation",
      "No se pudo actualizar la carpeta despues de eliminar" },
    { "Couldn't open next directory", "Couldn't open next directory", "No se pudo abrir la carpeta siguiente" },
    { "Couldn't open last directory", "Couldn't open last directory", "No se pudo abrir la carpeta anterior" },
    { "Nao foi possivel excluir a pasta\nA pasta pode nao estar vazia",
      "Could not delete directory\nDirectory might not be empty",
      "No se pudo eliminar la carpeta\nPuede que no este vacia" },
    { "Nao foi possivel excluir o arquivo", "Could not delete file", "No se pudo eliminar el archivo" },
    { "Nao foi possivel atualizar a pasta apos excluir",
      "Could not refresh directory after delete",
      "No se pudo actualizar la carpeta despues de eliminar" },
    { "Nao foi possivel abrir a ROM", "Could not open the ROM", "No se pudo abrir la ROM" },
    { "Erro interno no decodificador PNG", "Internal PNG decoder error", "Error interno del decodificador PNG" },
    { "Decodificacao PNG ja em andamento", "PNG decoding already in progress", "Decodificacion PNG ya en progreso" },
    { "PNG sem memoria suficiente", "Not enough memory for PNG", "PNG sin memoria suficiente" },
    { "Nao foi possivel abrir o PNG", "Could not open PNG", "No se pudo abrir el PNG" },
    { "Arquivo PNG invalido", "Invalid PNG file", "Archivo PNG invalido" },
    { "Erro PNG desconhecido", "Unknown PNG error", "Error PNG desconocido" },
    { "Carregando imagem...", "Loading image...", "Cargando imagen..." },
    { "Nenhuma imagem PNG encontrada em /menu/images",
      "No PNG images found in /menu/images",
      "No se encontraron imagenes PNG en /menu/images" },
    { "Falha ao carregar imagens PNG (erro %d)",
      "Failed to load PNG images (error %d)",
      "Error al cargar imagenes PNG (error %d)" },

    { "GERENCIADOR DO CONTROLLER PAK\n", "CONTROLLER PAK MANAGER\n", "GESTOR DE CONTROLLER PAK\n" },
    { "Controle: < %d >\n", "Controller: < %d >\n", "Control: < %d >\n" },
    { "Controller Pak detectado", "Controller Pak detected", "Controller Pak detectado" },
    { "Controller Pak detectado (corrompido)", "Controller Pak detected (corrupted)", "Controller Pak detectado (corrupto)" },
    { "Nenhum Controller Pak detectado", "No Controller Pak detected", "Ningun Controller Pak detectado" },
    { "%d/123 blocos livres", "%d/123 free blocks", "%d/123 bloques libres" },
    { "            Nome           Cod.    Ext.    Tam. [blocos]\n",
      "            Name           Code    Ext.    Size [blocks]\n",
      "            Nombre         Cod.    Ext.    Tam. [bloques]\n" },
    { "Sem RTC\n", "No RTC\n", "Sin RTC\n" },
    { "A: Backup do Pak inteiro\nB: Voltar\n", "A: Backup whole Pak\nB: Back\n", "A: Backup Pak completo\nB: Volver\n" },
    { "L|Z: Backup de uma nota\nR: Opcoes\n", "L|Z: Backup one note\nR: Options\n", "L|Z: Backup una nota\nR: Opciones\n" },
    { "A: Formatar Controller Pak\n\n", "A: Format Controller Pak\n\n", "A: Formatear Controller Pak\n\n" },
    { "◀ Trocar controle ▶\n", "◀ Change controller ▶\n", "◀ Cambiar control ▶\n" },
    { "Controller Pak formatado.\n\nPressione A para continuar.", "Controller Pak formatted.\n\nPress A to continue.", "Controller Pak formateado.\n\nPresione A para continuar." },
    { "Deseja fazer backup do Controller Pak?\n\nA: Sim        B: Nao", "Back up Controller Pak?\n\nA: Yes        B: No", "Hacer backup del Controller Pak?\n\nA: Si        B: No" },
    { "Deseja formatar o Controller Pak?\n\nA: Sim        B: Nao", "Format Controller Pak?\n\nA: Yes        B: No", "Formatear Controller Pak?\n\nA: Si        B: No" },

    { "Erro nao especificado", "Unspecified error", "Error no especificado" },
    { "Arquivo ja existe", "File already exists", "El archivo ya existe" },
    { "Falha ao criar pasta", "Failed to create folder", "Error al crear carpeta" },
    { "Falha ao extrair arquivo", "Failed to extract file", "Error al extraer archivo" },
    { "Falha ao criar arquivo", "Failed to create file", "Error al crear archivo" },
    { "Nao foi possivel obter info do arquivo", "Could not get file info", "No se pudo obtener info del archivo" },
    { "Nao foi possivel abrir arquivo de texto", "Could not open text file", "No se pudo abrir archivo de texto" },
    { "Arquivo de texto vazio", "Empty text file", "Archivo de texto vacio" },
    { "Arquivo de texto grande demais", "Text file is too large", "Archivo de texto demasiado grande" },

    { NULL, NULL, NULL },
};

void i18n_set_language(menu_language_t language) {
    if (language < MENU_LANGUAGE_PORTUGUESE || language > MENU_LANGUAGE_SPANISH) {
        language = MENU_LANGUAGE_PORTUGUESE;
    }
    current_language = language;
}

menu_language_t i18n_get_language(void) {
    return current_language;
}

const char *i18n_get_language_name(menu_language_t language) {
    switch (language) {
        case MENU_LANGUAGE_ENGLISH: return tr("English");
        case MENU_LANGUAGE_SPANISH: return tr("Espanol");
        case MENU_LANGUAGE_PORTUGUESE:
        default:
            return tr("Portugues");
    }
}

const char *i18n_translate(const char *text) {
    static char prefixed_translation[1024];

    if (text == NULL || current_language == MENU_LANGUAGE_PORTUGUESE) {
        return text;
    }

    for (int i = 0; entries[i].pt != NULL; i++) {
        if (strcmp(entries[i].pt, text) == 0) {
            return current_language == MENU_LANGUAGE_ENGLISH ? entries[i].en : entries[i].es;
        }
    }

    size_t prefix_len = 0;
    while (text[prefix_len] == '\n') {
        prefix_len++;
    }

    if (prefix_len > 0) {
        const char *stripped = text + prefix_len;
        for (int i = 0; entries[i].pt != NULL; i++) {
            if (strcmp(entries[i].pt, stripped) == 0) {
                const char *translation = current_language == MENU_LANGUAGE_ENGLISH ? entries[i].en : entries[i].es;
                if (prefix_len < sizeof(prefixed_translation)) {
                    memset(prefixed_translation, '\n', prefix_len);
                    snprintf(prefixed_translation + prefix_len, sizeof(prefixed_translation) - prefix_len, "%s", translation);
                    return prefixed_translation;
                }
            }
        }
    }

    return text;
}
