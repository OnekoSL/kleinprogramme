/* Independent C reference transcript; compile with a native C compiler or cc65. */
#include <stdio.h>
#include "game.h"
#include "save.h"

static Game game;
static Order orders[PLAYERS];
static Report reports[PLAYERS];
static U8 wire[SAVE_SIZE];

/* The fixture exercises save bytes in memory. The disk adapter is unused. */
U8 disk_read(const char *name, U8 *data, U16 size)
{
    (void)name;
    (void)data;
    (void)size;
    return IO_MISSING;
}

U8 disk_write(const char *name, const U8 *data, U16 size)
{
    (void)name;
    (void)data;
    (void)size;
    return IO_WRITE;
}

U8 disk_remove(const char *name)
{
    (void)name;
    return IO_WRITE;
}

static void word(U16 value) { printf("%04x", (unsigned)value); }
static void dword(U32 value) { word((U16)value); word((U16)(value>>16)); }

static void dump_save(void)
{
    U16 i;
    encode_save(&game, 1, wire);
    for (i = 0; i < SAVE_SIZE; ++i) printf("%02x", (unsigned)wire[i]);
    puts("");
}

static void dump_order(const Order *order)
{
    word(order->tax); word(order->ration); word(order->build);
    word((U16)order->grain); word((U16)order->land); word((U16)order->loan);
    word((U16)order->deposit); word(order->sell);
    word(order->tactic); word(order->target);
    puts("");
}

static void dump_report(const Report *report)
{
    U8 b;
    word(report->tax); word(report->income); dword(report->cost); word(report->harvest);
    word(report->food); word(report->need); word(report->seed); word(report->loss);
    word((U16)report->traded[0]); word((U16)report->traded[1]); word((U16)report->population);
    word(report->event); word(report->coverage); word(report->built); word(report->weather);
    word(report->promotion);
    word(report->imperial_event); word(report->imperial_income); word(report->court_cost);
    word((U16)report->event_cash); word((U16)report->event_grain); word((U16)report->event_people); word((U16)report->event_happy);
    word((U16)report->imperial_cash); word((U16)report->imperial_grain); word((U16)report->imperial_people); word((U16)report->imperial_happy);
    dword(report->credit_interest); word(report->savings_interest); word(report->sold); word(report->sale_income);
    word(report->forced_savings);
    for(b=0;b<BUILDINGS;++b) word(report->forced_buildings[b]);
    word(report->forced_grain); word(report->forced_land); dword(report->forced_income); dword(report->repaid);
    word((U16)report->loan); word((U16)report->deposit);
    word(report->normal_need); word(report->village_food); word(report->village_people);
    word(report->church_happy); word(report->palace_points);
    word(report->tactic); word(report->target); word(report->action_result);
    word(report->action_cost); word(report->action_damage); word(report->action_loss); word(report->action_attacker);
    puts("");
}

static void campaign(U8 humans, U32 seed)
{
    U8 i, year;
    Order input;
    Election election;
    game_init(&game, humans, seed);
    dump_save();
    for (year = 1; year <= YEARS; ++year) {
        for (i = 0; i < PLAYERS; ++i) {
            if (i < humans) {
                input.tax = (year * 13 + i * 7) % 52;
                input.ration = 80 + ((year + i) % 3) * 20;
                input.build = (year + i) % (BUILDINGS+1);
                input.grain = year % 2 ? (I16)(year * 37) : -(I16)(year * 13);
                input.land = year % 3 ? (I16)(15 + i) : -40;
                input.loan = year % 4 ? -160 : 950;
                input.deposit = year % 3 ? 250 : -400;
                input.sell = year % 7 ? 0 : (year + i) % BUILDINGS + 1;
                input.tactic = (year + i) % 4; input.target = (i + 1) % PLAYERS;
                normalize_order(&game.world, i, &input, &orders[i]);
            } else {
                ai_order(&game.world, i, &orders[i]);
            }
            dump_order(&orders[i]);
        }
        settle_year(&game, orders, reports);
        for (i = 0; i < PLAYERS; ++i) dump_report(&reports[i]);
        dump_save();
    }
    elect(&game.world, &election);
    for (i = 0; i < ELECTORS; ++i) word(election.first[i]);
    for (i = 0; i < ELECTORS; ++i) word(election.final[i]);
    for (i = 0; i < PLAYERS; ++i) word(election.votes[i]);
    word(election.candidates); word(election.winners); word(election.runoff);
    puts("");
}

int main(void)
{
    campaign(0, 1);
    campaign(2, 12648430UL);
    return 0;
}
