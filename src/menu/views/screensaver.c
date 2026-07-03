#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#include "utils/fs.h"
#include "views.h"

#define SCREENSAVER_DIRECTORY "menu/images"
#define BACKGROUND_CACHE_FILE "menu/cache/background.data"
#define SCREENSAVER_IMAGE_SECONDS 5
#define SCIMG_MAGIC "SCIM"
#define SCIMG_FORMAT_RGBA16 1

static const char *scimg_extensions[] = { "scimg", NULL };

static char **image_paths;
static int image_count;
static int current_image;
static surface_t *image;
static uint64_t image_started_ticks;
static int last_image_error;
static char *background_cache_path;

static bool has_activity(menu_t *menu) {
    return menu->actions.go_up || menu->actions.go_down ||
        menu->actions.go_left || menu->actions.go_right ||
        menu->actions.go_fast || menu->actions.enter ||
        menu->actions.back || menu->actions.options ||
        menu->actions.settings || menu->actions.lz_context;
}

static int compare_paths(const void *left, const void *right) {
    const char *const *left_path = left;
    const char *const *right_path = right;
    return strcmp(*left_path, *right_path);
}

static uint16_t read_be16(FILE *f) {
    uint8_t bytes[2];
    if (fread(bytes, sizeof(bytes), 1, f) != 1) {
        return 0;
    }
    return ((uint16_t)bytes[0] << 8) | bytes[1];
}

static uint32_t read_be32(FILE *f) {
    uint8_t bytes[4];
    if (fread(bytes, sizeof(bytes), 1, f) != 1) {
        return 0;
    }
    return ((uint32_t)bytes[0] << 24) | ((uint32_t)bytes[1] << 16) |
        ((uint32_t)bytes[2] << 8) | bytes[3];
}

static void free_image(void) {
    if (image) {
        surface_free(image);
        free(image);
        image = NULL;
    }
}

static int load_scimg(const char *image_path, surface_t **out_image) {
    FILE *f = fopen(image_path, "rb");
    if (!f) {
        return 1;
    }

    char magic[4];
    if (fread(magic, sizeof(magic), 1, f) != 1 || memcmp(magic, SCIMG_MAGIC, sizeof(magic)) != 0) {
        fclose(f);
        return 2;
    }

    uint16_t width = read_be16(f);
    uint16_t height = read_be16(f);
    uint16_t format = read_be16(f);
    uint16_t reserved = read_be16(f);
    uint32_t payload_size = read_be32(f);
    (void)reserved;

    if (width == 0 || height == 0 || width > 640 || height > 480 ||
        format != SCIMG_FORMAT_RGBA16 || payload_size != (uint32_t)width * height * 2) {
        fclose(f);
        return 3;
    }

    surface_t *loaded_image = calloc(1, sizeof(surface_t));
    if (!loaded_image) {
        fclose(f);
        return 4;
    }

    *loaded_image = surface_alloc(FMT_RGBA16, width, height);
    if (!loaded_image->buffer) {
        free(loaded_image);
        fclose(f);
        return 4;
    }

    uint8_t *dst = loaded_image->buffer;
    uint32_t row_size = width * 2;
    for (uint16_t y = 0; y < height; y++) {
        if (fread(dst + y * loaded_image->stride, row_size, 1, f) != 1) {
            surface_free(loaded_image);
            free(loaded_image);
            fclose(f);
            return 5;
        }
    }

    fclose(f);
    *out_image = loaded_image;
    return 0;
}

static void load_next_image(void) {
    if (image_count == 0) {
        return;
    }

    surface_t *loaded_image = NULL;
    int err = load_scimg(image_paths[current_image], &loaded_image);

    if (err == 0) {
        free_image();
        image = loaded_image;
        image_started_ticks = timer_ticks();
        last_image_error = 0;
    } else {
        last_image_error = err;
        current_image = (current_image + 1) % image_count;
    }
}

static void load_image_list(menu_t *menu) {
    path_t *directory = path_init(menu->storage_prefix, SCREENSAVER_DIRECTORY);
    directory_create(path_get(directory));

    dir_t entry;
    int result = dir_findfirst(path_get(directory), &entry);

    while (result == 0) {
        if (entry.d_type != DT_DIR && file_has_extensions(entry.d_name, scimg_extensions)) {
            path_t *image_path = path_clone_push(directory, entry.d_name);
            char **resized = realloc(image_paths, (image_count + 1) * sizeof(char *));
            if (resized) {
                image_paths = resized;
                image_paths[image_count++] = strdup(path_get(image_path));
                debugf("[SCREENSAVER] SCIMG: %s\n", path_get(image_path));
            }
            path_free(image_path);
        }
        result = dir_findnext(path_get(directory), &entry);
    }

    path_free(directory);

    if (image_count > 1) {
        qsort(image_paths, image_count, sizeof(char *), compare_paths);
    }

    debugf("[SCREENSAVER] Found %d SCIMG image(s) in %s\n", image_count, SCREENSAVER_DIRECTORY);
}

static void process(menu_t *menu) {
    if (has_activity(menu)) {
        menu->next_mode = menu->screensaver_return_mode;
        return;
    }

    if (image && image_count > 1 &&
        timer_ticks() - image_started_ticks >= TICKS_PER_SECOND * SCREENSAVER_IMAGE_SECONDS) {
        current_image = (current_image + 1) % image_count;
        free_image();
        load_next_image();
    } else if (!image) {
        load_next_image();
    }
}

static void draw(surface_t *display) {
    rdpq_attach_clear(display, NULL);

    if (image) {
        float scale_x = display->width / (float)image->width;
        float scale_y = display->height / (float)image->height;
        float scale = scale_x < scale_y ? scale_x : scale_y;
        int draw_width = image->width * scale;
        int draw_height = image->height * scale;
        int x = (display->width - draw_width) / 2;
        int y = (display->height - draw_height) / 2;

        rdpq_mode_push();
            if (scale == 1.0f) {
                rdpq_set_mode_copy(false);
                rdpq_tex_blit(image, x, y, NULL);
            } else {
                rdpq_set_mode_standard();
                rdpq_tex_blit(image, x, y, &(rdpq_blitparms_t) {
                    .scale_x = scale,
                    .scale_y = scale,
                });
            }
        rdpq_mode_pop();
    } else if (image_count == 0) {
        ui_components_main_text_draw(
            STL_DEFAULT,
            ALIGN_CENTER, VALIGN_CENTER,
            "Nenhuma imagem .scimg encontrada em /menu/images"
        );
    } else if (last_image_error != 0) {
        ui_components_main_text_draw(
            STL_DEFAULT,
            ALIGN_CENTER, VALIGN_CENTER,
            "Falha ao carregar imagem .scimg (erro %d)",
            last_image_error
        );
    } else {
        ui_components_main_text_draw(
            STL_DEFAULT,
            ALIGN_CENTER, VALIGN_CENTER,
            "Carregando imagem..."
        );
    }

    rdpq_detach_show();
}

static void deinit(void) {
    free_image();

    for (int i = 0; i < image_count; i++) {
        free(image_paths[i]);
    }
    free(image_paths);
    image_paths = NULL;
    image_count = 0;

    if (background_cache_path) {
        ui_components_background_init(background_cache_path);
        free(background_cache_path);
        background_cache_path = NULL;
    }
}

void view_screensaver_init(menu_t *menu) {
    image_paths = NULL;
    image_count = 0;
    current_image = 0;
    image = NULL;
    image_started_ticks = 0;
    last_image_error = 0;
    background_cache_path = NULL;

    path_t *cache_path = path_init(menu->storage_prefix, BACKGROUND_CACHE_FILE);
    background_cache_path = strdup(path_get(cache_path));
    path_free(cache_path);

    rspq_wait();
    ui_components_background_free();
    rspq_wait();

    load_image_list(menu);
    load_next_image();
}

void view_screensaver_display(menu_t *menu, surface_t *display) {
    process(menu);
    draw(display);

    if (menu->next_mode != MENU_MODE_SCREENSAVER) {
        deinit();
    }
}
