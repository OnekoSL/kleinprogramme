#include "game.h"
#include "save.h"
#include <string.h>

#define EXPORT(name) __attribute__((export_name(#name)))

/* The bridge exports numbers instead of exposing C struct alignment to JS. */
static Game game;
static Order orders[PLAYERS];
static Report reports[PLAYERS];
static U8 save_data[SAVE_SIZE];
static I32 packed[96];

void *memcpy(void *destination, const void *source, size_t count)
{
    U8 *out = destination;
    const U8 *in = source;
    size_t i;
    for (i = 0; i < count; ++i) out[i] = in[i];
    return destination;
}

void *memset(void *destination, int value, size_t count)
{
    U8 *out = destination;
    size_t i;
    for (i = 0; i < count; ++i) out[i] = (U8)value;
    return destination;
}

int memcmp(const void *left, const void *right, size_t count)
{
    const U8 *a = left;
    const U8 *b = right;
    size_t i;
    for (i = 0; i < count; ++i) {
        if (a[i] != b[i]) return (int)a[i] - (int)b[i];
    }
    return 0;
}

static I32 *write_player(I32 *out, const Player *player, U8 who)
{
    U8 i;
    *out++ = player->people;
    *out++ = player->land;
    *out++ = player->grain;
    *out++ = player->cash;
    *out++ = player->debt;
    *out++ = player->savings;
    *out++ = player->happy;
    *out++ = player->title;
    for (i = 0; i < BUILDINGS; ++i) *out++ = player->building[i];
    *out++ = player->human;
    *out++ = player->persona;
    for (i = 0; i < ELECTORS; ++i) *out++ = rating(&game.world, who, i);
    *out++ = total_rating(&game.world, who);
    *out++ = credit_limit(player);
    *out++ = upkeep(player);
    return out;
}

static void write_report(I32 *out, const Report *report)
{
    U8 i;
    *out++ = report->tax;
    *out++ = report->income;
    *out++ = report->cost;
    *out++ = report->harvest;
    *out++ = report->food;
    *out++ = report->need;
    *out++ = report->seed;
    *out++ = report->loss;
    *out++ = report->traded[0];
    *out++ = report->traded[1];
    *out++ = report->population;
    *out++ = report->event;
    *out++ = report->coverage;
    *out++ = report->built;
    *out++ = report->weather;
    *out++ = report->promotion;
    *out++ = report->imperial_event;
    *out++ = report->imperial_income;
    *out++ = report->court_cost;
    *out++ = report->event_cash;
    *out++ = report->event_grain;
    *out++ = report->event_people;
    *out++ = report->event_happy;
    *out++ = report->imperial_cash;
    *out++ = report->imperial_grain;
    *out++ = report->imperial_people;
    *out++ = report->imperial_happy;
    *out++ = report->credit_interest;
    *out++ = report->savings_interest;
    *out++ = report->sold;
    *out++ = report->sale_income;
    *out++ = report->forced_savings;
    for (i = 0; i < BUILDINGS; ++i) *out++ = report->forced_buildings[i];
    *out++ = report->forced_grain;
    *out++ = report->forced_land;
    *out++ = report->forced_income;
    *out++ = report->repaid;
    *out++ = report->loan;
    *out++ = report->deposit;
    *out++ = report->normal_need;
    *out++ = report->village_food;
    *out++ = report->village_people;
    *out++ = report->church_happy;
    *out++ = report->palace_points;
    *out++ = report->tactic; *out++ = report->target;
    *out++ = report->action_result; *out++ = report->action_cost;
    *out++ = report->action_damage; *out++ = report->action_loss; *out++ = report->action_attacker;
}

static void write_election(I32 *out, const Election *e)
{
    U8 i;
    for(i=0;i<ELECTORS;++i) *out++=e->first[i];
    for(i=0;i<ELECTORS;++i) *out++=e->final[i];
    for(i=0;i<PLAYERS;++i) *out++=e->votes[i];
    *out++=e->candidates; *out++=e->winners; *out++=e->runoff;
}

static void write_order(const Order *order)
{
    packed[0] = order->tax;
    packed[1] = order->ration;
    packed[2] = order->build;
    packed[3] = order->grain;
    packed[4] = order->land;
    packed[5] = order->loan;
    packed[6] = order->deposit;
    packed[7] = order->sell;
    packed[8] = order->tactic; packed[9] = order->target;
}

EXPORT(result_buffer) I32 *bridge_result(void) { return packed; }
EXPORT(save_buffer) U8 *bridge_save_buffer(void) { return save_data; }
EXPORT(year) U8 bridge_year(void) { return game.world.year; }
EXPORT(campaign_years) U8 bridge_campaign_years(void) { return game.world.campaign_years; }

EXPORT(campaign) void bridge_campaign(void)
{
    U8 i;
    packed[0]=game.world.campaign_years;
    packed[1]=game.world.last_event_year;
    packed[2]=emperor_mask(&game.world);
    packed[3]=game.world.first_election.winners!=0;
    write_election(packed+4,&game.world.first_election);
    for(i=0;i<PLAYERS;++i) packed[21+i]=game.world.first_totals[i];
    for(i=0;i<PLAYERS;++i) packed[25+i]=game.world.last_tactic[i];
}

EXPORT(new_game) void bridge_new_game(U8 humans, U32 seed)
{
    game_init(&game, humans, seed);
}

EXPORT(market) void bridge_market(void)
{
    packed[0] = game.world.price[0];
    packed[1] = game.world.price[1];
    packed[2] = game.world.supply[0];
    packed[3] = game.world.supply[1];
    packed[4] = game.world.demand[0];
    packed[5] = game.world.demand[1];
}

EXPORT(player) void bridge_player(U8 who)
{
    write_player(packed, &game.world.player[who], who);
}

EXPORT(default_order) void bridge_default_order(void)
{
    Order order;
    order_default(&order);
    write_order(&order);
}

EXPORT(normalize) void bridge_normalize(U8 who, U8 tax, U8 ration, U8 build, I16 grain, I16 land, I16 loan, I16 deposit, U8 sell, U8 tactic, U8 target)
{
    const Order order = {tax, ration, build, grain, land, loan, deposit, sell, tactic, target};
    Order normalized;
    normalize_order(&game.world, who, &order, &normalized);
    write_order(&normalized);
}

EXPORT(preview) void bridge_preview(U8 who, U8 tax, U8 ration, U8 build, I16 grain, I16 land, I16 loan, I16 deposit, U8 sell, U8 tactic, U8 target, U8 weather)
{
    const Order order = {tax, ration, build, grain, land, loan, deposit, sell, tactic, target};
    Player player;
    Report report;
    preview(&game.world, who, &order, weather, &player, &report);
    write_report(write_player(packed, &player, who), &report);
}

EXPORT(ai_order) void bridge_ai_order(U8 who)
{
    Order order;
    ai_order(&game.world, who, &order);
    write_order(&order);
}

EXPORT(set_order) void bridge_set_order(U8 who, U8 tax, U8 ration, U8 build, I16 grain, I16 land, I16 loan, I16 deposit, U8 sell, U8 tactic, U8 target)
{
    const Order order = {tax, ration, build, grain, land, loan, deposit, sell, tactic, target};
    orders[who] = order;
}

EXPORT(settle) void bridge_settle(void)
{
    settle_year(&game, orders, reports);
}

EXPORT(report) void bridge_report(U8 who)
{
    write_report(packed, &reports[who]);
}

EXPORT(election) void bridge_election(void)
{
    U8 i;
    Election election;
    elect(&game.world, &election);
    for (i = 0; i < ELECTORS; ++i) {
        packed[i] = election.first[i];
        packed[ELECTORS + i] = election.final[i];
    }
    for (i = 0; i < PLAYERS; ++i) packed[2 * ELECTORS + i] = election.votes[i];
    packed[14] = election.candidates;
    packed[15] = election.winners;
    packed[16] = election.runoff;
}

EXPORT(build_cost) U16 bridge_build_cost(U8 who, U8 building)
{
    return build_cost(&game.world.player[who], building);
}
EXPORT(sale_value) U16 bridge_sale_value(U8 who, U8 building)
{
    return sale_value(&game.world.player[who], building);
}

EXPORT(save) void bridge_save(void)
{
    encode_save(&game, 1, save_data);
}

EXPORT(load) U8 bridge_load(void)
{
    Game candidate;
    U32 generation;
    U8 status = decode_save(save_data, &candidate, &generation);
    if (status == IO_OK) game = candidate;
    return status;
}
