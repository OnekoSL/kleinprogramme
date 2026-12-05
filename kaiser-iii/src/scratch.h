#ifndef KAISER_SCRATCH_H
#define KAISER_SCRATCH_H
#include "save.h"
/* C64 only: saving is available at year boundaries, AI planning finishes
 * before reports are produced. These phases never hold live data together.
 * Settlement scratch and the current order must NOT use this arena. */
#ifdef __C64__
typedef union {
    struct { U8 buffer[SAVE_SIZE]; Game loaded; } saving;
    struct { Player next; Report report; } thinking;
    union {
        Report reports[PLAYERS];
        struct { Report report; Player player; } preview;
        Election election;
    } viewing;
} KaiserScratch;
extern KaiserScratch kaiser_scratch;
#endif
#endif
