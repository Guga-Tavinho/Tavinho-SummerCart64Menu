#include <time.h>

#include "../sound.h"
#include "../i18n.h"
#include "views.h"


static int joypad[4];
static int accessory[4];


static const char *format_accessory (int joypad) {
    switch (accessory[joypad]) {
        case JOYPAD_ACCESSORY_TYPE_RUMBLE_PAK: return tr("[Rumble Pak inserido]");
        case JOYPAD_ACCESSORY_TYPE_CONTROLLER_PAK: return tr("[Controller Pak inserido]");
        case JOYPAD_ACCESSORY_TYPE_TRANSFER_PAK: return tr("[Transfer Pak inserido]");
        case JOYPAD_ACCESSORY_TYPE_BIO_SENSOR: return tr("[BIO Sensor inserido]");
        case JOYPAD_ACCESSORY_TYPE_SNAP_STATION: return tr("[Snap Station inserido]");
        case JOYPAD_ACCESSORY_TYPE_NONE: return "";
        default: return tr("[acessorio desconhecido]");
    }
}


static void process (menu_t *menu) {
    JOYPAD_PORT_FOREACH (port) {
        joypad[port] = (joypad_get_style(port) != JOYPAD_STYLE_NONE);
        accessory[port] = joypad_get_accessory_type(port);
    }

    if (menu->actions.back) {
        sound_play_effect(SFX_EXIT);
        menu->next_mode = MENU_MODE_BROWSER;
    }
}

static void draw (menu_t *menu, surface_t *d) {
    rdpq_attach(d, NULL);

    ui_components_background_draw();

    ui_components_layout_draw();

    ui_components_main_text_draw(
        STL_DEFAULT,
        ALIGN_CENTER, VALIGN_TOP,
        "INFORMACOES DO N64"
    );

    ui_components_main_text_draw(
        STL_DEFAULT,
        ALIGN_LEFT, VALIGN_TOP,
        "\n"
        "\n"
        "Expansion PAK %sinserido\n"
        "\n"
        "Controle 1 %sconectado %s\n"
        "Controle 2 %sconectado %s\n"
        "Controle 3 %sconectado %s\n"
        "Controle 4 %sconectado %s\n"
        "\n"
        "\n"
        "Disk Drive fisico conectado: %s\n",
        is_memory_expanded() ? "" : tr("nao "),
        (joypad[0]) ? "" : tr("nao "), format_accessory(0),
        (joypad[1]) ? "" : tr("nao "), format_accessory(1),
        (joypad[2]) ? "" : tr("nao "), format_accessory(2),
        (joypad[3]) ? "" : tr("nao "), format_accessory(3),
        tr("Desconhecido") // Fixme: Implement disk drive detection
    );

    ui_components_actions_bar_text_draw(
        STL_DEFAULT,
        ALIGN_LEFT, VALIGN_TOP,
        "\n"
        "B: Voltar"
    );

    rdpq_detach_show();
}


void view_system_info_init (menu_t *menu) {
    // Nothing to initialize (yet)
}

void view_system_info_display (menu_t *menu, surface_t *display) {
    process(menu);

    draw(menu, display);
}
