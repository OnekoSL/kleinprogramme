#ifndef KAISER_GAME_H
#define KAISER_GAME_H
#include <stdint.h>

typedef uint8_t U8;
typedef uint16_t U16;
typedef uint32_t U32;
typedef int16_t I16;
typedef int32_t I32;
#define PLAYERS 4
#define ELECTORS 5
#define BUILDINGS 7
#define YEARS 60
#define ELECTION_INTERVAL 30
#define NO_BUILD BUILDINGS
#define NONE 255
#define MONEY_MAX 60000U
#define DEBT_MAX 100000000UL
#define POP_MAX 10000U
#define LAND_MAX 3000U
#define GRAIN_MAX 20000U
#define MIN_POP 100U
#define MIN_LAND 50U
#define TRADE_GRAIN_MAX 4000
#define TRADE_LAND_MAX 200
#define LOAN_MAX 4000
#define SAVE_VERSION 8
#define ACTION_FEE 40
#define ACTION_DAMAGE 80

typedef struct {
    U16 people, land, grain, cash;
    U32 debt;
    U16 savings;
    U8 happy, title, building[BUILDINGS], human, persona;
    U8 history[5][ELECTORS];
} Player;

typedef struct {
    U8 first[ELECTORS], final[ELECTORS], votes[PLAYERS];
    U8 candidates, winners, runoff;
} Election;

/* AI input: public state and an independent private tactic nonce.
 * No pending orders or event RNG/future events are available. */
typedef struct {
    Player player[PLAYERS];
    U16 price[2], supply[2], demand[2];
    U8 year, campaign_years, last_event_year;
    Election first_election;
    U16 first_totals[PLAYERS];
    U8 last_tactic[PLAYERS]; /* Public choices from the last action phase. */
    U32 action_seed; /* Private: redact from ranked public snapshots. */
} World;
typedef struct { World world; U32 rng; } Game;
typedef struct {
    U8 tax, ration, build;
    I16 grain, land, loan;
    I16 deposit;
    U8 sell; /* 0: none; 1..BUILDINGS: sell top level of building sell-1. */
    U8 tactic, target; /* 0: pass; 1 > 2 > 3 > 1. No target is NONE. */
} Order;
typedef struct {
    U16 tax, income;
    U32 cost;
    U16 harvest, food, need, seed, loss;
    I16 traded[2], population;
    U8 event, coverage, built, weather, promotion;
    U8 imperial_event;
    U16 imperial_income, court_cost;
    I16 event_cash, event_grain, event_people, event_happy;
    I16 imperial_cash, imperial_grain, imperial_people, imperial_happy;
    U32 credit_interest;
    U16 savings_interest, sale_income, forced_savings;
    U16 forced_grain, forced_land;
    U32 forced_income, repaid;
    U8 sold, forced_buildings[BUILDINGS];
    I16 loan, deposit;
    U16 normal_need, village_food, village_people;
    U8 church_happy, palace_points;
    U8 tactic, target, action_result, action_cost, action_damage, action_loss, action_attacker;
} Report;

extern const U16 building_base[BUILDINGS];
extern const U8 building_upkeep[BUILDINGS];
extern const U8 building_land[BUILDINGS];
extern const U8 title_threshold[3];
extern const U8 weather_table[10];

U16 small(U16 a, U16 b);
U16 bounded(U32 n, U16 ceiling);
U8 score(I32 n);
U32 random_next(U32 *s);
U32 tactic_seed(U32 seed);
void game_init(Game *g, U8 humans, U32 seed);
void order_default(Order *o);
U16 credit_limit(const Player *p);
U16 build_cost(const Player *p, U8 b);
U16 sale_value(const Player *p, U8 b);
U16 occupied_land(const Player *p);
U16 farmland(const Player *p);
U16 normal_need(const Player *p);
U8 emperor_mask(const World *w);
U16 upkeep(const Player *p);
U16 trade_cost(U16 quantity, U16 price);
U16 trade_return(U16 quantity, U16 price);
U16 affordable(U16 budget, U16 price, U16 max);
void normalize_order(const World *w, U8 who, const Order *in, Order *out);
void preview(const World *w, U8 who, const Order *o, U8 weather, Player *p, Report *r);
/* Internal AI path: the caller has already normalized against this same world. */
void preview_normalized(const World *w, U8 who, const Order *o, U8 weather, Player *p, Report *r);
void settle_year(Game *g, const Order orders[PLAYERS], Report reports[PLAYERS]);
void allocate(const U16 requests[PLAYERS], U16 total, U8 first, U16 out[PLAYERS]);
U8 rating(const World *w, U8 who, U8 elector);
U16 total_rating(const World *w, U8 who);
void elect(const World *w, Election *e);
U8 valid_game(const Game *g);
void ai_order(const World *w, U8 who, Order *o);

#endif
