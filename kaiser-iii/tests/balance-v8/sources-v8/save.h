#ifndef KAISER_SAVE_H
#define KAISER_SAVE_H
#include "game.h"
#define SAVE_SIZE 265
#define BUILDING_SAVE_SIZE 257
#define FINANCE_SAVE_SIZE 245
#define DYNASTY_SAVE_SIZE 237
#define LEGACY_SAVE_SIZE 210
#define IO_OK 0
#define IO_MISSING 1
#define IO_CORRUPT 2
#define IO_WRITE 3
#define IO_FULL 4
#define IO_PROTECTED 5
#define IO_DEVICE 6
#define IO_VERSION 7

U16 checksum(const U8 *data, U16 count);
void encode_save(const Game *g, U32 generation, U8 data[SAVE_SIZE]);
U8 decode_save(const U8 data[SAVE_SIZE], Game *g, U32 *generation);
U8 storage_load(U8 slot, Game *g);
U8 storage_save(U8 slot, const Game *g);
/* Platform adapter: read exactly size bytes, reject truncated/long files. */
U8 disk_read(const char *name, U8 *data, U16 size);
U8 disk_write(const char *name, const U8 *data, U16 size);
U8 disk_remove(const char *name);
#endif
