/**
 * @file i18n.h
 * @brief Runtime text localization helpers.
 * @ingroup menu
 */

#ifndef I18N_H__
#define I18N_H__

typedef enum {
    MENU_LANGUAGE_PORTUGUESE = 0,
    MENU_LANGUAGE_ENGLISH = 1,
    MENU_LANGUAGE_SPANISH = 2,
} menu_language_t;

void i18n_set_language(menu_language_t language);
menu_language_t i18n_get_language(void);
const char *i18n_get_language_name(menu_language_t language);
const char *i18n_translate(const char *text);

#define tr(text) i18n_translate(text)

#endif
