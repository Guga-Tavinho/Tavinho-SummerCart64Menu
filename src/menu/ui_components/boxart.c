/**
 * @file boxart.c
 * @brief Implementation of the boxart UI component.
 * @ingroup ui_components
 */

#include <stdlib.h>
#include <stdio.h>
#include <string.h>

#include "../ui_components.h"
#include "../path.h"
#include "../png_decoder.h"
#include "../sound.h"
#include "constants.h"
#include "utils/fs.h"

#define OLD_BOXART_DIRECTORY       "menu/boxart"
#define METADATA_BASE_DIRECTORY    "menu/metadata"
#define HOMEBREW_ID_SUBDIRECTORY   "homebrew"
#define BOXART_VIDEO_MAGIC         "SC64VID"
#define BOXART_VIDEO_HEADER_SIZE   (16)
#define BOXART_VIDEO_DEFAULT_FPS   (10)

static const char *metadata_image_base_filename(file_image_type_t current_image_view) {
    switch (current_image_view) {
        case IMAGE_BOXART_VIDEO:
            return "boxart_front";
        case IMAGE_GAMEPAK_FRONT:
            return "gamepak_front";
        case IMAGE_GAMEPAK_BACK:
            return "gamepak_back";
        case IMAGE_BOXART_BACK:
            return "boxart_back";
        case IMAGE_BOXART_LEFT:
            return "boxart_left";
        case IMAGE_BOXART_RIGHT:
            return "boxart_right";
        case IMAGE_BOXART_BOTTOM:
            return "boxart_bottom";
        case IMAGE_BOXART_TOP:
            return "boxart_top";
        default:
            return "boxart_front";
    }
}

static uint16_t read_le16(uint8_t *buffer) {
    return buffer[0] | (buffer[1] << 8);
}

static bool boxart_video_read_frame(component_boxart_t *b) {
    if (!b || !b->video_file || !b->image || !b->image->buffer) {
        return false;
    }

    uint32_t row_size = b->image->width * 2;
    if (b->image->stride == b->image->width) {
        if (fread(b->image->buffer, 1, b->video_frame_size, b->video_file) != b->video_frame_size) {
            return false;
        }
    } else {
        for (int y = 0; y < b->image->height; y++) {
            uint16_t *row = b->image->buffer + (y * b->image->stride);
            if (fread(row, 1, row_size, b->video_file) != row_size) {
                return false;
            }
        }
    }

    b->video_current_frame++;
    return true;
}

static bool boxart_video_seek_frame(component_boxart_t *b, uint32_t frame) {
    if (!b || !b->video_file || frame >= b->video_frame_count) {
        return false;
    }

    uint32_t offset = BOXART_VIDEO_HEADER_SIZE + (frame * b->video_frame_size);
    if (fseek(b->video_file, offset, SEEK_SET) != 0) {
        return false;
    }

    b->video_current_frame = frame;
    if (!boxart_video_read_frame(b)) {
        return false;
    }

    b->video_displayed_frame = frame;
    return true;
}

static void boxart_video_update(component_boxart_t *b) {
    if (!b || !b->video_file || b->video_frame_ticks == 0) {
        return;
    }

    uint64_t elapsed_ticks = timer_ticks() - b->video_start_ticks;
    uint32_t target_frame = elapsed_ticks / b->video_frame_ticks;

    if (b->video_loop) {
        target_frame %= b->video_frame_count;
    } else if (target_frame >= b->video_frame_count) {
        target_frame = b->video_frame_count - 1;
    }

    if (target_frame != b->video_displayed_frame) {
        boxart_video_seek_frame(b, target_frame);
    }
}

static void boxart_audio_start(component_boxart_t *b, char *path) {
    if (!b || !path || !file_exists(path)) {
        return;
    }

    mixer_ch_stop(SOUND_MP3_PLAYER_CHANNEL);
    mixer_ch_set_limits(SOUND_BOXART_AUDIO_CHANNEL, 16, 48000, 0);
    mixer_ch_set_vol(SOUND_BOXART_AUDIO_CHANNEL, 1.0f, 1.0f);

    wav64_open(&b->audio, path);
    wav64_set_loop(&b->audio, b->video_loop);
    wav64_play(&b->audio, SOUND_BOXART_AUDIO_CHANNEL);
    b->video_start_ticks = timer_ticks();
    b->audio_loaded = true;
}

static component_boxart_t *boxart_video_start(char *path) {
    FILE *f = fopen(path, "rb");
    if (!f) {
        return NULL;
    }

    uint8_t header[BOXART_VIDEO_HEADER_SIZE];
    if (fread(header, 1, sizeof(header), f) != sizeof(header)) {
        fclose(f);
        return NULL;
    }

    if (memcmp(header, BOXART_VIDEO_MAGIC, strlen(BOXART_VIDEO_MAGIC)) != 0) {
        fclose(f);
        return NULL;
    }

    uint16_t width = read_le16(&header[8]);
    uint16_t height = read_le16(&header[10]);
    uint8_t fps = header[12] ? header[12] : BOXART_VIDEO_DEFAULT_FPS;
    bool loop = (header[13] & 1) != 0;
    uint16_t frame_count = read_le16(&header[14]);

    if (width == 0 || height == 0 || width > BOXART_VIDEO_WIDTH_MAX || height > BOXART_VIDEO_HEIGHT_MAX || frame_count == 0) {
        fclose(f);
        return NULL;
    }

    component_boxart_t *b = calloc(1, sizeof(component_boxart_t));
    if (!b) {
        fclose(f);
        return NULL;
    }

    b->image = calloc(1, sizeof(surface_t));
    if (!b->image) {
        fclose(f);
        free(b);
        return NULL;
    }

    *b->image = surface_alloc(FMT_RGBA16, width, height);
    if (!b->image->buffer) {
        fclose(f);
        free(b->image);
        free(b);
        return NULL;
    }

    b->video_file = f;
    b->video_frame_count = frame_count;
    b->video_frame_size = width * height * 2;
    b->video_frame_ticks = TICKS_PER_SECOND / fps;
    b->video_start_ticks = timer_ticks();
    b->video_loop = loop;

    if (!boxart_video_read_frame(b)) {
        ui_components_boxart_free(b);
        return NULL;
    }
    b->video_displayed_frame = 0;

    return b;
}

/**
 * @brief PNG decoder callback for boxart image loading.
 *
 * Sets the loading flag to false and assigns the decoded image to the boxart component.
 *
 * @param err PNG decoder error code.
 * @param decoded_image Pointer to the decoded image surface.
 * @param callback_data Pointer to the boxart component (component_boxart_t *).
 */
static void png_decoder_callback(png_err_t err, surface_t *decoded_image, void *callback_data) {
    component_boxart_t *b = (component_boxart_t *)(callback_data);
    b->loading = false;
    b->image = decoded_image;
}

/**
 * @brief Initialize and load the boxart component for a game.
 *
 * Attempts to locate and load the appropriate boxart image for the given game code and ROM title.
 *
 * @param storage_prefix The storage prefix (e.g., SD card root).
 * @param game_code The 4-character game code.
 * @param rom_title Title of the ROM (may be NULL). If used, it is sanitized for filesystem safety.
 * @param current_image_view The current image view type (front, back, etc.).
 * @return Pointer to the initialized boxart component, or NULL on failure.
 */
component_boxart_t *ui_components_boxart_init_ex(const char *storage_prefix, const char *game_code, const char *rom_title, file_image_type_t current_image_view, bool play_audio) {
    component_boxart_t *b;
    char boxart_path[32];

    if ((b = calloc(1, sizeof(component_boxart_t))) == NULL) {
        return NULL;
    }

    b->loading = true;

    path_t *path = path_init(storage_prefix, METADATA_BASE_DIRECTORY);

    if (game_code[1] == 'E' && game_code[2] == 'D') {
        // This is using a homebrew ROM ID, use the title for the file name instead.
        // Create a null-terminated copy of the title for safe string operations
        char safe_title[21];  // 20 chars + null terminator
        memcpy(safe_title, rom_title, 20);
        safe_title[20] = '\0';
        
        snprintf(boxart_path, sizeof(boxart_path), HOMEBREW_ID_SUBDIRECTORY"/%s", safe_title);
        path_push(path, boxart_path);
    }
    else {
        snprintf(boxart_path, sizeof(boxart_path), "%c/%c/%c/%c", game_code[0], game_code[1], game_code[2], game_code[3]);
        path_push(path, boxart_path);

        if (!directory_exists(path_get(path))) { // Allow boxart to not specify the region code.
            path_pop(path);
        }

        if (!directory_exists(path_get(path))) { // Fallback to the old boxart directory if metadata directory doesn't exist.
            
            // TODO: As a deprecated path, eventually this should be removed.
            path_free(path);
            path = path_init(storage_prefix, OLD_BOXART_DIRECTORY);
            path_push(path, boxart_path);

            if (!directory_exists(path_get(path))) { // Allow boxart to not specify the region code.
                path_pop(path);
            }
        }
    }

    debugf("Boxart: Using path %s\n", boxart_path);

    if (directory_exists(path_get(path))) {
        char media_filename[32];
        const char *base_filename = metadata_image_base_filename(current_image_view);

        if (current_image_view == IMAGE_BOXART_VIDEO) {
            snprintf(media_filename, sizeof(media_filename), "%s.bmv", base_filename);
            path_push(path, media_filename);
            if (file_exists(path_get(path))) {
                component_boxart_t *video = boxart_video_start(path_get(path));
                if (video) {
                    if (play_audio) {
                        path_pop(path);
                        snprintf(media_filename, sizeof(media_filename), "%s.wav64", base_filename);
                        path_push(path, media_filename);
                        boxart_audio_start(video, path_get(path));
                    }
                    free(b);
                    path_free(path);
                    return video;
                }
            }
            path_pop(path);

            path_free(path);
            free(b);
            return NULL;
        }

        snprintf(media_filename, sizeof(media_filename), "%s.png", base_filename);
        path_push(path, media_filename);
        if (file_exists(path_get(path))) { 
            if (png_decoder_start(path_get(path), BOXART_WIDTH_MAX, BOXART_HEIGHT_MAX, png_decoder_callback, b) == PNG_OK) {
                path_free(path);
                return b;
            }
        }
    }
#ifdef FEATURE_DEPRECATED_FUNCTIONALITY
    else { // deprecated compatibility mode

        char file_name[9];

        // reset the directory path used for boxart.
        path_free(path);
        path = path_init(storage_prefix, OLD_BOXART_DIRECTORY);

        snprintf(file_name, sizeof(file_name), "%c%c%c%c.png", game_code[0], game_code[1], game_code[2], game_code[3]);
        path_push(path, file_name);

        if (file_exists(path_get(path))) {
            if (png_decoder_start(path_get(path), BOXART_WIDTH_MAX, BOXART_HEIGHT_MAX, png_decoder_callback, b) == PNG_OK) {
                path_free(path);
                return b;
            }
        }

        path_pop(path);
        snprintf(file_name, sizeof(file_name), "%c%c%c.png", game_code[0], game_code[1], game_code[2]);
        path_push(path, file_name);

        if (file_exists(path_get(path))) {
            if (png_decoder_start(path_get(path), BOXART_WIDTH_MAX, BOXART_HEIGHT_MAX, png_decoder_callback, b) == PNG_OK) {
                path_free(path);
                return b;
            }
        } else {
            path_pop(path);

            snprintf(file_name, sizeof(file_name), "%c%c.png", game_code[1], game_code[2]);
            path_push(path, file_name);
            if (file_exists(path_get(path))) {
                if (png_decoder_start(path_get(path), BOXART_WIDTH_MAX, BOXART_HEIGHT_MAX, png_decoder_callback, b) == PNG_OK) {
                    path_free(path);
                    return b;
                }
            }
        }
    }
#endif
    // TODO: return default image.

    path_free(path);
    free(b);

    return NULL;
}

component_boxart_t *ui_components_boxart_init(const char *storage_prefix, const char *game_code, const char *rom_title, file_image_type_t current_image_view) {
    return ui_components_boxart_init_ex(storage_prefix, game_code, rom_title, current_image_view, true);
}

/**
 * @brief Free the boxart component and its resources.
 *
 * @param b Pointer to the boxart component.
 */
void ui_components_boxart_free(component_boxart_t *b) {
    if (b) {
        if (b->loading) {
            png_decoder_abort();
        }
        if (b->video_file) {
            fclose(b->video_file);
        }
        if (b->audio_loaded) {
            mixer_ch_stop(SOUND_BOXART_AUDIO_CHANNEL);
            wav64_close(&b->audio);
        }
        if (b->image) {
            surface_free(b->image);
            free(b->image);
        }
        free(b);
    }
}

/**
 * @brief Draw the boxart image or a loading placeholder.
 *
 * Draws the loaded boxart image at the appropriate position, or a placeholder if not loaded.
 *
 * @param b Pointer to the boxart component.
 */
void ui_components_boxart_draw(component_boxart_t *b) {
    int box_x = BOXART_X;
    int box_y = BOXART_Y;
    if (b && b->image && b->image->width <= BOXART_VIDEO_WIDTH_MAX && b->image->height <= BOXART_VIDEO_HEIGHT_MAX) {
        if (b->video_file) {
            boxart_video_update(b);
        }

        rdpq_mode_push();
            rdpq_set_mode_copy(false);
            if (b->video_file && (b->image->width > BOXART_WIDTH_MAX || b->image->height > BOXART_HEIGHT_MAX)) {
                box_x = BOXART_VIDEO_X;
                box_y = BOXART_VIDEO_Y;
            } else if (b->image->height == BOXART_HEIGHT_MAX) {
                box_x = BOXART_X_JP;
                box_y = BOXART_Y_JP;
            } else if (b->image->width == BOXART_WIDTH_DD && b->image->height == BOXART_HEIGHT_DD) {
                box_x = BOXART_X_DD;
                box_y = BOXART_Y_DD;
            }
            rdpq_tex_blit(b->image, box_x, box_y, NULL);
        rdpq_mode_pop();
    } else {
        ui_components_box_draw(
            BOXART_X,
            BOXART_Y,
            BOXART_X + BOXART_WIDTH,
            BOXART_Y + BOXART_HEIGHT,
            BOXART_LOADING_COLOR
        );
    }
}

void ui_components_boxart_draw_scaled(component_boxart_t *b, int x, int y, int max_width, int max_height) {
    if (!b || !b->image || b->image->width > BOXART_VIDEO_WIDTH_MAX || b->image->height > BOXART_VIDEO_HEIGHT_MAX) {
        return;
    }

    if (b->video_file) {
        boxart_video_update(b);
    }

    float scale_x = max_width / (float)b->image->width;
    float scale_y = max_height / (float)b->image->height;
    float scale = scale_x < scale_y ? scale_x : scale_y;
    if (scale > 1.0f) {
        scale = 1.0f;
    }

    int draw_width = b->image->width * scale;
    int draw_height = b->image->height * scale;

    ui_components_box_draw(x - 2, y - 2, x + draw_width + 2, y + draw_height + 2, BOXART_LOADING_COLOR);

    rdpq_mode_push();
        if (scale == 1.0f) {
            rdpq_set_mode_copy(false);
            rdpq_tex_blit(b->image, x, y, NULL);
        } else {
            rdpq_set_mode_standard();
            rdpq_tex_blit(b->image, x, y, &(rdpq_blitparms_t) {
                .scale_x = scale,
                .scale_y = scale,
            });
        }
    rdpq_mode_pop();
}
