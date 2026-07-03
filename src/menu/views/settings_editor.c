#include <stdbool.h>
#include "../sound.h"
#include "../settings.h"
#include "views.h"

static bool show_message_reset_settings = false;

static const char *format_switch (bool state) {
    switch (state) {
        case true: return tr("Ligado");
        case false: return tr("Deslig.");
    }
}

static const char *format_screensaver_timeout (int seconds) {
    switch (seconds) {
        case 60: return tr("60 segundos");
        case 90: return tr("90 segundos");
        case 120: return tr("120 segundos");
        default: return tr("Desligado");
    }
}

#ifdef FEATURE_AUTOLOAD_ROM_ENABLED
static void set_loading_progress_bar_enabled_type (menu_t *menu, void *arg) {
    menu->settings.loading_progress_bar_enabled = (bool)(uintptr_t)(arg);
    settings_save(&menu->settings);
}
#endif

static void set_protected_entries_type (menu_t *menu, void *arg) {
    menu->settings.show_protected_entries = (bool)(uintptr_t)(arg);
    settings_save(&menu->settings);

    menu->browser.reload = true;
}

static void set_use_saves_folder_type (menu_t *menu, void *arg) {
    menu->settings.use_saves_folder = (bool)(uintptr_t)(arg);
    settings_save(&menu->settings);
}

static void set_show_saves_folder_type (menu_t *menu, void *arg) {
    menu->settings.show_saves_folder = (bool)(uintptr_t)(arg);
    settings_save(&menu->settings);

    menu->browser.reload = true;
}

static void set_show_save_files_type (menu_t *menu, void *arg) {
    menu->settings.show_save_files = (bool)(uintptr_t)(arg);
    settings_save(&menu->settings);

    menu->browser.reload = true;
}

static void set_show_cheat_files_type (menu_t *menu, void *arg) {
    menu->settings.show_cheat_files = (bool)(uintptr_t)(arg);
    settings_save(&menu->settings);

    menu->browser.reload = true;
}
    
static void set_soundfx_enabled_type (menu_t *menu, void *arg) {
    menu->settings.soundfx_enabled = (bool)(uintptr_t)(arg);
    sound_use_sfx(menu->settings.soundfx_enabled);
    settings_save(&menu->settings);
}

static void set_bgm_enabled_type (menu_t *menu, void *arg) {
    menu->settings.bgm_enabled = (bool)(uintptr_t)(arg);
    settings_save(&menu->settings);
}

static void set_browser_boxart_preview_type (menu_t *menu, void *arg) {
    menu->settings.browser_boxart_video_preview = (bool)(uintptr_t)(arg);
    settings_save(&menu->settings);
}

static void set_browser_boxart_preview_audio_type (menu_t *menu, void *arg) {
    menu->settings.browser_boxart_preview_audio = (bool)(uintptr_t)(arg);
    settings_save(&menu->settings);
}

static void set_browser_boxart_preview_fallback_type (menu_t *menu, void *arg) {
    menu->settings.browser_boxart_preview_fallback = (bool)(uintptr_t)(arg);
    settings_save(&menu->settings);
}

static void set_language_type (menu_t *menu, void *arg) {
    menu->settings.language = (menu_language_t)(uintptr_t)(arg);
    i18n_set_language(menu->settings.language);
    settings_save(&menu->settings);
}

static void set_screensaver_timeout_type (menu_t *menu, void *arg) {
    menu->settings.screensaver_timeout_seconds = (int)(uintptr_t)(arg);
    settings_save(&menu->settings);
}

static void set_pal60_type (menu_t *menu, void *arg) {
    bool pal60_try_enable = (bool)(uintptr_t)(arg);
    tv_type_t tv_type = get_tv_type();
    // FIXME: we can check it is supported by adding a warning and setting it, with a confirmation.
    if (pal60_try_enable && (tv_type == TV_PAL)) {
        //enable it without needing to reboot the console.
        // FIXME: Add message box to press a button as confirmation. 
        // Set VI timing so it will use 60Hz signal.
        vi_set_timing_preset(&VI_TIMING_PAL60);

        // FIXME: timeout and restore to PAL 50Hz if message not shown, 
        //vi_set_timing_preset(&VI_TIMING_PAL);
        
    }
    else if (!pal60_try_enable && (tv_type == TV_PAL)){
        //disable it without needing to reboot the console.
        // Set VI timing so it will use 50Hz signal.
        vi_set_timing_preset(&VI_TIMING_PAL);
        
    }
    else {
        //not PAL, cannot enable PAL60
        pal60_try_enable = false;
    }
    
    menu->settings.pal60_enabled = pal60_try_enable;
    settings_save(&menu->settings);
}

#ifndef FEATURE_AUTOLOAD_ROM_ENABLED
static void set_use_rom_fast_reboot_enabled_type (menu_t *menu, void *arg) {
    menu->settings.rom_fast_reboot_enabled = (bool)(uintptr_t)(arg);
    settings_save(&menu->settings);
}
#endif

#ifdef BETA_SETTINGS
static void set_show_browser_file_extensions_type(menu_t *menu, void *arg) {
    menu->settings.show_browser_file_extensions = (bool)(uintptr_t)(arg);
    settings_save(&menu->settings);
    menu->browser.reload = true;
}

static void set_show_browser_rom_tags_type (menu_t *menu, void *arg) {
    menu->settings.show_browser_rom_tags = (bool)(uintptr_t)(arg);
    settings_save(&menu->settings);
}

static void set_rumble_enabled_type (menu_t *menu, void *arg) {
    menu->settings.rumble_enabled = (bool)(uintptr_t)(arg);
    settings_save(&menu->settings);
}

// static void set_use_default_settings (menu_t *menu, void *arg) {
//     // FIXME: add implementation
//     menu->browser.reload = true;
// }
#endif

#ifdef FEATURE_AUTOLOAD_ROM_ENABLED
static int get_loading_progress_bar_enabled_current_selection (menu_t *menu) {
    return menu->settings.loading_progress_bar_enabled ? 0 : 1;
}

static component_context_menu_t set_loading_progress_bar_enabled_context_menu = {
    .get_default_selection = get_loading_progress_bar_enabled_current_selection,
    .list = {
        {.text = "Ligado", .action = set_loading_progress_bar_enabled_type, .arg = (void *)(uintptr_t)(true) },
        {.text = "Deslig.", .action = set_loading_progress_bar_enabled_type, .arg = (void *)(uintptr_t)(false) },
    COMPONENT_CONTEXT_MENU_LIST_END,
}};
#endif

static int get_protected_entries_current_selection (menu_t *menu) {
    return menu->settings.show_protected_entries ? 0 : 1;
}

static component_context_menu_t set_protected_entries_type_context_menu = {
    .get_default_selection = get_protected_entries_current_selection,
    .list = {
        {.text = "Ligado", .action = set_protected_entries_type, .arg = (void *)(uintptr_t)(true) },
        {.text = "Deslig.", .action = set_protected_entries_type, .arg = (void *)(uintptr_t)(false) },
    COMPONENT_CONTEXT_MENU_LIST_END,
}};

static int get_soundfx_enabled_current_selection (menu_t *menu) {
    return menu->settings.soundfx_enabled ? 0 : 1;
}

static component_context_menu_t set_soundfx_enabled_type_context_menu = {
    .get_default_selection = get_soundfx_enabled_current_selection,
    .list = {
        {.text = "Ligado", .action = set_soundfx_enabled_type, .arg = (void *)(uintptr_t)(true) },
        {.text = "Deslig.", .action = set_soundfx_enabled_type, .arg = (void *)(uintptr_t)(false) },
    COMPONENT_CONTEXT_MENU_LIST_END,
}};

static int get_bgm_enabled_current_selection (menu_t *menu) {
    return menu->settings.bgm_enabled ? 0 : 1;
}

static component_context_menu_t set_bgm_enabled_type_context_menu = {
    .get_default_selection = get_bgm_enabled_current_selection,
    .list = {
        {.text = "Ligado", .action = set_bgm_enabled_type, .arg = (void *)(uintptr_t)(true) },
        {.text = "Deslig.", .action = set_bgm_enabled_type, .arg = (void *)(uintptr_t)(false) },
    COMPONENT_CONTEXT_MENU_LIST_END,
}};

static int get_browser_boxart_preview_current_selection (menu_t *menu) {
    return menu->settings.browser_boxart_video_preview ? 1 : 0;
}

static component_context_menu_t set_browser_boxart_preview_context_menu = {
    .get_default_selection = get_browser_boxart_preview_current_selection,
    .list = {
        {.text = "Imagem", .action = set_browser_boxart_preview_type, .arg = (void *)(uintptr_t)(false) },
        {.text = "Video", .action = set_browser_boxart_preview_type, .arg = (void *)(uintptr_t)(true) },
    COMPONENT_CONTEXT_MENU_LIST_END,
}};

static int get_browser_boxart_preview_audio_current_selection (menu_t *menu) {
    return menu->settings.browser_boxart_preview_audio ? 0 : 1;
}

static component_context_menu_t set_browser_boxart_preview_audio_context_menu = {
    .get_default_selection = get_browser_boxart_preview_audio_current_selection,
    .list = {
        {.text = "Ligado", .action = set_browser_boxart_preview_audio_type, .arg = (void *)(uintptr_t)(true) },
        {.text = "Deslig.", .action = set_browser_boxart_preview_audio_type, .arg = (void *)(uintptr_t)(false) },
    COMPONENT_CONTEXT_MENU_LIST_END,
}};

static int get_browser_boxart_preview_fallback_current_selection (menu_t *menu) {
    return menu->settings.browser_boxart_preview_fallback ? 0 : 1;
}

static component_context_menu_t set_browser_boxart_preview_fallback_context_menu = {
    .get_default_selection = get_browser_boxart_preview_fallback_current_selection,
    .list = {
        {.text = "Ligado", .action = set_browser_boxart_preview_fallback_type, .arg = (void *)(uintptr_t)(true) },
        {.text = "Deslig.", .action = set_browser_boxart_preview_fallback_type, .arg = (void *)(uintptr_t)(false) },
    COMPONENT_CONTEXT_MENU_LIST_END,
}};

static int get_language_current_selection (menu_t *menu) {
    return (int)menu->settings.language;
}

static component_context_menu_t set_language_context_menu = {
    .get_default_selection = get_language_current_selection,
    .list = {
        {.text = "Portugues", .action = set_language_type, .arg = (void *)(uintptr_t)(MENU_LANGUAGE_PORTUGUESE) },
        {.text = "English", .action = set_language_type, .arg = (void *)(uintptr_t)(MENU_LANGUAGE_ENGLISH) },
        {.text = "Espanol", .action = set_language_type, .arg = (void *)(uintptr_t)(MENU_LANGUAGE_SPANISH) },
    COMPONENT_CONTEXT_MENU_LIST_END,
}};

static int get_screensaver_timeout_current_selection (menu_t *menu) {
    switch (menu->settings.screensaver_timeout_seconds) {
        case 60: return 1;
        case 90: return 2;
        case 120: return 3;
        default: return 0;
    }
}

static component_context_menu_t set_screensaver_timeout_context_menu = {
    .get_default_selection = get_screensaver_timeout_current_selection,
    .list = {
        {.text = "Desligado", .action = set_screensaver_timeout_type, .arg = (void *)(uintptr_t)(0) },
        {.text = "60 segundos", .action = set_screensaver_timeout_type, .arg = (void *)(uintptr_t)(60) },
        {.text = "90 segundos", .action = set_screensaver_timeout_type, .arg = (void *)(uintptr_t)(90) },
        {.text = "120 segundos", .action = set_screensaver_timeout_type, .arg = (void *)(uintptr_t)(120) },
    COMPONENT_CONTEXT_MENU_LIST_END,
}};

static int get_use_saves_folder_current_selection (menu_t *menu) {
    return menu->settings.use_saves_folder ? 0 : 1;
}

static component_context_menu_t set_use_saves_folder_type_context_menu = {
    .get_default_selection = get_use_saves_folder_current_selection,
    .list = {
        {.text = "Ligado", .action = set_use_saves_folder_type, .arg = (void *)(uintptr_t)(true) },
        {.text = "Deslig.", .action = set_use_saves_folder_type, .arg = (void *)(uintptr_t)(false) },
    COMPONENT_CONTEXT_MENU_LIST_END,
}};

static int get_show_saves_folder_current_selection (menu_t *menu) {
    return menu->settings.show_saves_folder ? 0 : 1;
}

static component_context_menu_t set_show_saves_folder_type_context_menu = {
    .get_default_selection = get_show_saves_folder_current_selection,
    .list = {
        {.text = "Ligado", .action = set_show_saves_folder_type, .arg = (void *)(uintptr_t)(true) },
        {.text = "Deslig.", .action = set_show_saves_folder_type, .arg = (void *)(uintptr_t)(false) },
    COMPONENT_CONTEXT_MENU_LIST_END,
}};

static int get_show_save_files_current_selection (menu_t *menu) {
    return menu->settings.show_save_files ? 0 : 1;
}

static component_context_menu_t set_show_save_files_type_context_menu = {
    .get_default_selection = get_show_save_files_current_selection,
    .list = {
        {.text = "Ligado", .action = set_show_save_files_type, .arg = (void *)(uintptr_t)(true) },
        {.text = "Deslig.", .action = set_show_save_files_type, .arg = (void *)(uintptr_t)(false) },
    COMPONENT_CONTEXT_MENU_LIST_END,
}};

static int get_show_cheat_files_current_selection (menu_t *menu) {
    return menu->settings.show_cheat_files ? 0 : 1;
}

static component_context_menu_t set_show_cheat_files_type_context_menu = {
    .get_default_selection = get_show_cheat_files_current_selection,
    .list = {
        {.text = "Ligado", .action = set_show_cheat_files_type, .arg = (void *)(uintptr_t)(true) },
        {.text = "Deslig.", .action = set_show_cheat_files_type, .arg = (void *)(uintptr_t)(false) },
    COMPONENT_CONTEXT_MENU_LIST_END,
}};

static int get_pal60_current_selection (menu_t *menu) {
    return menu->settings.pal60_enabled ? 0 : 1;
}

static component_context_menu_t set_pal60_type_context_menu = {
    .get_default_selection = get_pal60_current_selection,
    .list = {
        {.text = "Ligado", .action = set_pal60_type, .arg = (void *)(uintptr_t)(true) },
        {.text = "Deslig.", .action = set_pal60_type, .arg = (void *)(uintptr_t)(false) },
    COMPONENT_CONTEXT_MENU_LIST_END,
}};

#ifndef FEATURE_AUTOLOAD_ROM_ENABLED
static int get_use_rom_fast_reboot_current_selection (menu_t *menu) {
    return menu->settings.rom_fast_reboot_enabled ? 0 : 1;
}

static component_context_menu_t set_use_rom_fast_reboot_context_menu = {
    .get_default_selection = get_use_rom_fast_reboot_current_selection,
    .list = {
        {.text = "Ligado", .action = set_use_rom_fast_reboot_enabled_type, .arg = (void *)(uintptr_t)(true) },
        {.text = "Deslig.", .action = set_use_rom_fast_reboot_enabled_type, .arg = (void *)(uintptr_t)(false) },
    COMPONENT_CONTEXT_MENU_LIST_END,
}};
#endif

#ifdef BETA_SETTINGS
static int get_show_browser_file_extensions_current_selection (menu_t *menu) {
    return menu->settings.show_browser_file_extensions ? 0 : 1;
}

static component_context_menu_t set_show_browser_file_extensions_context_menu = {
    .get_default_selection = get_show_browser_file_extensions_current_selection,
    .list = {
        { .text = "Ligado", .action = set_show_browser_file_extensions_type, .arg = (void *)(uintptr_t)(true) },
        { .text = "Deslig.", .action = set_show_browser_file_extensions_type, .arg = (void *)(uintptr_t)(false) },
    COMPONENT_CONTEXT_MENU_LIST_END,
}};

static int get_show_browser_rom_tags_current_selection (menu_t *menu) {
    return menu->settings.show_browser_rom_tags ? 0 : 1;
}

static component_context_menu_t set_show_browser_rom_tags_context_menu = {
    .get_default_selection = get_show_browser_rom_tags_current_selection,
    .list = {
        {.text = "Ligado", .action = set_show_browser_rom_tags_type, .arg = (void *)(uintptr_t)(true) },
        {.text = "Deslig.", .action = set_show_browser_rom_tags_type, .arg = (void *)(uintptr_t)(false) },
    COMPONENT_CONTEXT_MENU_LIST_END,
}};

static int get_rumble_enabled_current_selection (menu_t *menu) {
    return menu->settings.rumble_enabled ? 0 : 1;
}

static component_context_menu_t set_rumble_enabled_type_context_menu = {
    .get_default_selection = get_rumble_enabled_current_selection,
    .list = {
        {.text = "Ligado", .action = set_rumble_enabled_type, .arg = (void *)(uintptr_t)(true) },
        {.text = "Deslig.", .action = set_rumble_enabled_type, .arg = (void *)(uintptr_t)(false) },
    COMPONENT_CONTEXT_MENU_LIST_END,
}};
#endif

static component_context_menu_t options_context_menu = { .list = {
    { .text = "Mostrar arquivos ocultos", .submenu = &set_protected_entries_type_context_menu },
    { .text = "Efeitos sonoros", .submenu = &set_soundfx_enabled_type_context_menu },
    { .text = "Musica de fundo", .submenu = &set_bgm_enabled_type_context_menu },
    { .text = "Preview dos jogos", .submenu = &set_browser_boxart_preview_context_menu },
    { .text = "Audio da preview", .submenu = &set_browser_boxart_preview_audio_context_menu },
    { .text = "Fallback preview", .submenu = &set_browser_boxart_preview_fallback_context_menu },
    { .text = "Idioma", .submenu = &set_language_context_menu },
    { .text = "Descanso de tela", .submenu = &set_screensaver_timeout_context_menu },
    { .text = "Usar pasta saves", .submenu = &set_use_saves_folder_type_context_menu },
    { .text = "Mostrar pasta saves", .submenu = &set_show_saves_folder_type_context_menu },
    { .text = "Mostrar saves", .submenu = &set_show_save_files_type_context_menu },
    { .text = "Mostrar cheats", .submenu = &set_show_cheat_files_type_context_menu },
    { .text = "Modo PAL60", .submenu = &set_pal60_type_context_menu },
    #ifdef FEATURE_AUTOLOAD_ROM_ENABLED
    { .text = "Barra de carga ROM", .submenu = &set_loading_progress_bar_enabled_context_menu },
#else
    { .text = "Reinicio rapido ROM", .submenu = &set_use_rom_fast_reboot_context_menu },
#endif
#ifdef BETA_SETTINGS
    { .text = "Ocultar extensoes ROM", .submenu = &set_show_browser_file_extensions_context_menu },
    { .text = "Ocultar tags ROM", .submenu = &set_show_browser_rom_tags_context_menu },
    { .text = "Vibracao", .submenu = &set_rumble_enabled_type_context_menu },
    // { .text = "Restore Defaults", .action = set_use_default_settings },
#endif

    COMPONENT_CONTEXT_MENU_LIST_END,
}};


static void process (menu_t *menu) {
    if (ui_components_context_menu_process(menu, &options_context_menu)) {
        return;
    }

    if (menu->actions.enter) {
        if (show_message_reset_settings) {
            settings_reset_to_defaults();
            menu_show_error(menu, "Reinicie o N64 para aplicar!");
            show_message_reset_settings = false;
        } else {
            ui_components_context_menu_show(&options_context_menu);
        }
        sound_play_effect(SFX_SETTING);
    } else if (menu->actions.back) {
        if (show_message_reset_settings) {
            show_message_reset_settings = false;
        } else {
            menu->next_mode = MENU_MODE_BROWSER;
        }
        sound_play_effect(SFX_EXIT);
    } else if (menu->actions.options){
        show_message_reset_settings = true;
    }
}

static void draw (menu_t *menu, surface_t *d) {
    rdpq_attach(d, NULL);

    ui_components_background_draw();

    ui_components_layout_draw();

	ui_components_main_text_draw(
        STL_DEFAULT,
        ALIGN_CENTER, VALIGN_TOP,
        "CONFIGURACOES DO MENU\n"
        "\n"
    );

    ui_components_main_text_draw(
        STL_DEFAULT,
        ALIGN_LEFT, VALIGN_TOP,
        "\n\n"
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
#ifdef FEATURE_AUTOLOAD_ROM_ENABLED
        "     Autoload ROM    : %s\n\n"
        "     Barra carga ROM : %s\n"
#else
        "     Reinicio rapido : %s\n"
#endif
#ifdef BETA_SETTINGS
        "     Ocultar extensao: %s\n"
        "     Ocultar tags ROM: %s\n"
        "     Vibracao        : %s\n"
#endif
        "\n\n"
        "* NOTA: esta opcao pode deixar a tela escura. Se der errado, edite manualmente menu/config.ini no SD para desativar.\n"
        ,
        menu->settings.default_directory,
        format_switch(menu->settings.show_protected_entries),
        format_switch(menu->settings.soundfx_enabled),
        format_switch(menu->settings.bgm_enabled),
        menu->settings.browser_boxart_video_preview ? tr("Video") : tr("Imagem"),
        format_switch(menu->settings.browser_boxart_preview_audio),
        format_switch(menu->settings.browser_boxart_preview_fallback),
        i18n_get_language_name(menu->settings.language),
        format_screensaver_timeout(menu->settings.screensaver_timeout_seconds),
        format_switch(menu->settings.use_saves_folder),
        format_switch(menu->settings.show_saves_folder),
        format_switch(menu->settings.show_save_files),
        format_switch(menu->settings.show_cheat_files),
        format_switch(menu->settings.pal60_enabled),
#ifdef FEATURE_AUTOLOAD_ROM_ENABLED
        format_switch(menu->settings.rom_autoload_enabled),
        format_switch(menu->settings.loading_progress_bar_enabled)
#else
        format_switch(menu->settings.rom_fast_reboot_enabled)
#endif
#ifdef BETA_SETTINGS
        ,
        format_switch(menu->settings.show_browser_file_extensions),
        format_switch(menu->settings.show_browser_rom_tags),
        format_switch(menu->settings.rumble_enabled)
#endif
    );

    ui_components_actions_bar_text_draw(
        STL_DEFAULT,
        ALIGN_LEFT, VALIGN_TOP,
        "A: Alterar\n"
        "B: Voltar"
    );

    ui_components_actions_bar_text_draw(
        STL_DEFAULT,
        ALIGN_RIGHT, VALIGN_TOP,
        "R: Redefinir ajustes\n"
        "\n"
    );

    ui_components_context_menu_draw(&options_context_menu);

    if (show_message_reset_settings) {
        ui_components_messagebox_draw(
            "Redefinir ajustes?\n\n"
            "A: Sim, B: Voltar"
        );
    }

    rdpq_detach_show();
}


void view_settings_init (menu_t *menu) {
    ui_components_context_menu_init(&options_context_menu);

}

void view_settings_display (menu_t *menu, surface_t *display) {
    process(menu);
    
    draw(menu, display);
}
