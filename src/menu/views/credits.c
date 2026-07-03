#include "views.h"
#include "../sound.h"

#ifndef MENU_VERSION
#define MENU_VERSION "Desconhecida"
#endif

#ifndef BUILD_TIMESTAMP
#define BUILD_TIMESTAMP "Desconhecido"
#endif

static sys_version_t sdk_version = {0};
static bool show_oss_lib_info_message = false;

static void process (menu_t *menu) {
    if (menu->actions.back) {
        show_oss_lib_info_message = false;
        sound_play_effect(SFX_EXIT);
        menu->next_mode = MENU_MODE_BROWSER; 
    } else if (menu->actions.lz_context) {
        if (show_oss_lib_info_message) {
            show_oss_lib_info_message = false;
        } else {
            show_oss_lib_info_message = true;
        }
        sound_play_effect(SFX_SETTING);
    }
}

static void draw (menu_t *menu, surface_t *d) {
    rdpq_attach(d, NULL);

    ui_components_background_draw();

    ui_components_layout_draw();

    ui_components_main_text_draw(
        STL_DEFAULT,
        ALIGN_CENTER, VALIGN_TOP,
        "INFORMACOES DO MENU"
    );

    ui_components_main_text_draw(
        STL_DEFAULT,
        ALIGN_LEFT, VALIGN_TOP,
        "\n"
        " Firmware desenvolvida por Tavinho.games\n"
        " Versao do menu: 1.0\n"
        " Data do build: 16/06/2026\n"
        "\n"
        "\n"
        " Siga no instagram:\n"
        "\thttps://instagram.com/tavinho.games\n"
        " Se inscreva no meu canal:\n"
        "\thttps://youtube.com/@tavinho-games\n"
        "\n"
        "Agradecimentos:\n"
        "\tLudufre\n",
        MENU_VERSION,
        BUILD_TIMESTAMP,
        sdk_version.branch, sdk_version.dirty ? "*" : "",
        sdk_version.commit_date,
        sdk_version.hash
    );

    if (show_oss_lib_info_message) {
        ui_components_messagebox_draw(
            "Bibliotecas OSS usadas:\n\n"
            "\tlibdragon (UNLICENSE License)\n"
            "\tlibspng (BSD 2-Clause License)\n"
            "\tminimp3 (CC0 1.0 Universal)\n"
            "\tminiz (MIT License)"
        );
    }


    ui_components_actions_bar_text_draw(
        STL_DEFAULT,
        ALIGN_LEFT, VALIGN_TOP,
        "\n"
        "B: Voltar"
    );

    ui_components_actions_bar_text_draw(
        STL_DEFAULT,
        ALIGN_RIGHT, VALIGN_TOP,
        "\n"
        "L|Z: Bibliotecas OSS\n"
    );

    rdpq_detach_show();
}


void view_credits_init (menu_t *menu) {
    sys_get_version(&sdk_version);
}

void view_credits_display (menu_t *menu, surface_t *display) {
    process(menu);

    draw(menu, display);
}
