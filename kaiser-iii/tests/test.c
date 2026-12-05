#include "game.h"
#include "save.h"
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#ifdef __CC65__
#include <sim65.h>
#endif

static Game g,copy,loaded;
static Order orders[4],o,n;
static Report reports[4],again[4],r;
static Player p;
static Election e;
static U8 wire[SAVE_SIZE],files[6][SAVE_SIZE],exists[6],fault;
static U16 file_sizes[6];
static U16 checks;
static U32 worst_cycles;
static U16 wins[4],persona_wins[3],baseline_wins[3];
static U32 popsum[3],cashsum[3],scoresum[3];
static U16 personan[3],hunger[3],defaults[3];

/* Keep the 6502 test runner within 64 KB without dropping assertions.
 * Native failures also print the expression; sim65 points to the same line. */
#ifdef __CC65__
#define CHECK(x) do { ++checks; if(!(x)) { printf("FAIL line %u\n",__LINE__); exit(1); } } while(0)
#else
#define CHECK(x) do { ++checks; if(!(x)) { printf("FAIL line %u: %s\n",__LINE__,#x); exit(1); } } while(0)
#endif
static U8 fileid(const char *name) { return (name[3]-'1')*2+(name[5]=='b'); }
U8 disk_read(const char *name,U8 *data,U16 size)
{
    U8 id=fileid(name);
    if(!exists[id]) return IO_MISSING;
    if(file_sizes[id]!=size) return IO_CORRUPT;
    memcpy(data,files[id],size); return IO_OK;
}
U8 disk_write(const char *name,const U8 *data,U16 size)
{
    U8 id=fileid(name);
    exists[id]=1;
    file_sizes[id]=size;
    memcpy(files[id],data,fault ? size/2 : size);
    return fault ? fault : IO_OK;
}
U8 disk_remove(const char *name)
{
    U8 id=fileid(name);
    if(fault==IO_PROTECTED) return IO_PROTECTED;
    exists[id]=0; memset(files[id],0,SAVE_SIZE); return IO_OK;
}
static U32 cycles(void)
{
#ifdef __CC65__
    peripherals.counter.select=COUNTER_SELECT_CLOCKCYCLE_COUNTER;
    peripherals.counter.latch=0;
    return peripherals.counter.value32[0];
#else
    return 0; /* Host builds exercise rules; only sim65 measures C64 cycles. */
#endif
}
static void fresh(void)
{
    U8 i;
    game_init(&g,1,42);
    for(i=0;i<4;++i) order_default(&orders[i]);
}
static void test_rules(void)
{
    U16 req[4]={1,1,1,1},out[4],available;
    U8 i;
    fresh(); CHECK(valid_game(&g));
    o=orders[0]; o.tax=255; o.ration=0; o.grain=32767; o.land=32767; o.loan=(-32767-1); o.build=255;
    normalize_order(&g.world,0,&o,&n);
    CHECK(n.tax==40 && n.ration==100 && n.build==NO_BUILD);
    CHECK(trade_cost(n.grain,2)+trade_cost(n.land,20)<=g.world.player[0].cash);
    CHECK(n.loan==0);
    o.grain=(-32767-1); o.land=(-32767-1); normalize_order(&g.world,0,&o,&n);
    CHECK(n.grain==-1000 && n.land==-250+50); /* per-order land cap = 200 */
    CHECK(credit_limit(&g.world.player[0])==400);
    for(i=0;i<=40;++i) {
        o=orders[0]; o.tax=i;
        normalize_order(&g.world,0,&o,&n); CHECK(n.tax==i);
        preview(&g.world,0,&o,100,&p,&r); CHECK(r.tax==(U16)i*10);
    }
    orders[0].tax=18;
    settle_year(&g,orders,reports); CHECK(reports[0].tax==180);
    fresh();
    o=orders[0]; preview(&g.world,0,&o,100,&p,&r);
    CHECK(r.seed==30 && r.harvest==1200 && r.food==1000);
    CHECK(r.tax==200 && r.cost==40);
    CHECK(p.cash==1660 && p.grain==900 && p.people==1030);
    CHECK(r.loss==270);
    o.build=1; preview(&g.world,0,&o,100,&p,&r);
    CHECK(p.building[1]==1 && r.harvest==1120 && r.cost==40);
    g.world.player[0]=p; o.build=NO_BUILD;
    preview(&g.world,0,&o,100,&p,&r); CHECK(r.harvest==1288);
    fresh(); g.world.player[0].grain=0;
    preview(&g.world,0,&orders[0],100,&p,&r);
    CHECK(r.seed==0 && r.harvest==0 && r.food==0 && p.people<1000);
    fresh(); g.world.player[0].cash=0; g.world.player[0].debt=400; o=orders[0]; o.tax=0;
    preview(&g.world,0,&o,100,&p,&r); CHECK(p.debt==400 && r.repaid==80 && r.forced_grain>0 && p.cash<=2);
    g.world.player[0]=p; o.build=0;
    normalize_order(&g.world,0,&o,&n); CHECK(n.build==0);
    g.world.player[0].cash=100; o.loan=-100;
    preview(&g.world,0,&o,100,&p,&r); CHECK(p.debt<=credit_limit(&p));
    fresh(); g.world.player[0].people=MIN_POP; g.world.player[0].grain=0; g.world.player[0].land=MIN_LAND;
    preview(&g.world,0,&orders[0],70,&p,&r); CHECK(p.people==MIN_POP);
    for(i=0;i<4;++i) { allocate(req,1,i,out); CHECK(out[i]==1); CHECK(out[(i+1)%4]==0); }
    req[0]=10; req[1]=20; req[2]=30; req[3]=40;
    allocate(req,50,0,out); CHECK(out[0]==5 && out[3]==20);
    CHECK(trade_return(10,2)<trade_cost(10,2));
    fresh();
    available=g.world.supply[0];
    for(i=0;i<4;++i) { g.world.player[i].cash=10000; orders[i].grain=1000; }
    settle_year(&g,orders,reports);
    for(i=0;i<4;++i) CHECK(reports[i].traded[0]==available/4);
    CHECK(g.world.price[0]==3);
    fresh(); orders[0].grain=-500; orders[1].grain=500;
    settle_year(&g,orders,reports); CHECK(reports[0].traded[0]==-500 && reports[1].traded[0]==500);
    fresh(); g.world.player[0].cash=0; orders[0].grain=-1000; orders[0].land=50;
    settle_year(&g,orders,reports); CHECK(reports[0].traded[1]==0);
    fresh(); copy=g;
    for(i=0;i<4;++i) ai_order(&g.world,i,&orders[i]);
    CHECK(!memcmp(&g,&copy,sizeof(g)));
    settle_year(&g,orders,reports); settle_year(&copy,orders,again);
    CHECK(!memcmp(&g,&copy,sizeof(g))); CHECK(!memcmp(reports,again,sizeof(reports)));
    puts("Rules, allocation, delayed buildings, starvation, credit: PASS");
}
static void test_land_and_market(void)
{
    U8 i,b;
    U16 sum;
    fresh();
    CHECK(occupied_land(&g.world.player[0])==0 && farmland(&g.world.player[0])==300);
    for(b=0;b<4;++b) g.world.player[0].building[b]=3;
    CHECK(occupied_land(&g.world.player[0])==165 && farmland(&g.world.player[0])==135);
    o=orders[0]; o.land=-200;
    normalize_order(&g.world,0,&o,&n); CHECK(n.land==-135);
    g.world.player[0].land=50;
    CHECK(valid_game(&g) && farmland(&g.world.player[0])==0);
    normalize_order(&g.world,0,&o,&n); CHECK(n.land==0);
    preview(&g.world,0,&o,100,&p,&r); CHECK(r.harvest==0 && r.seed==0);
    fresh();
    g.world.player[0].land=50; g.world.player[0].building[1]=2; g.world.player[0].cash=10000;
    o=orders[0]; o.build=1;
    preview(&g.world,0,&o,100,&p,&r); CHECK(r.built==NO_BUILD && p.building[1]==2);
    o.land=10;
    preview(&g.world,0,&o,100,&p,&r); CHECK(r.built==1 && farmland(&p)==0 && r.harvest==0);
    fresh(); copy=g;
    for(i=0;i<30;++i) {
        settle_year(&g,orders,reports); settle_year(&copy,orders,again);
        CHECK(valid_game(&g) && !memcmp(&g,&copy,sizeof(g)));
        sum=g.world.supply[0]+g.world.demand[0];
        CHECK(sum>=1200 && sum<=3600);
        CHECK(g.world.supply[0]%100==0 && g.world.demand[0]%100==0);
        CHECK(g.world.supply[1]%5==0 && g.world.demand[1]%5==0);
    }
    puts("Building land, protected sales, legacy shortage, variable markets: PASS");
}
static void test_election(void)
{
    U8 i,j,k;
    fresh(); g.world.year=6;
    for(i=0;i<4;++i) for(j=0;j<5;++j) for(k=0;k<5;++k) g.world.player[i].history[j][k]=50;
    elect(&g.world,&e); CHECK(e.winners==15 && e.runoff);
    for(j=0;j<5;++j) for(k=0;k<5;++k) g.world.player[2].history[j][k]=80;
    elect(&g.world,&e); CHECK(e.winners==4 && !e.runoff && e.votes[2]==5);
    for(i=0;i<4;++i) for(j=0;j<5;++j) for(k=0;k<5;++k) g.world.player[i].history[j][k]=20;
    for(j=0;j<5;++j) {
        g.world.player[0].history[j][0]=90; g.world.player[0].history[j][1]=90;
        g.world.player[1].history[j][2]=90; g.world.player[1].history[j][3]=90;
        g.world.player[2].history[j][4]=95;
    }
    elect(&g.world,&e); CHECK(e.runoff && e.candidates==3 && e.winners==3);
    g.world.player[0].history[0][0]=0; CHECK(rating(&g.world,0,0)==72);
    puts("Election majority, runoff, abstention, shared rank, rolling rating: PASS");
}
static void test_finance(void)
{
    fresh(); o=orders[0]; o.loan=400; o.deposit=1000;
    preview(&g.world,0,&o,100,&p,&r);
    CHECK(p.savings==1050 && p.cash==1020 && p.debt==400);
    CHECK(r.savings_interest==50 && r.credit_interest==40 && r.cost==80 && r.income==250);
    CHECK(r.loan==400 && r.deposit==1000 && r.repaid==0);
    g.world.player[0].cash=0; g.world.player[0].savings=1000;
    o=orders[0]; o.deposit=-500; o.grain=200;
    normalize_order(&g.world,0,&o,&n); CHECK(n.deposit==-500 && n.grain==200);
    o.deposit=(-32767-1); normalize_order(&g.world,0,&o,&n); CHECK(n.deposit==-1000);
    fresh(); g.world.player[0].building[1]=2; g.world.player[0].cash=0;
    CHECK(sale_value(&g.world.player[0],1)==528);
    o=orders[0]; o.sell=2; o.build=2; o.grain=100;
    normalize_order(&g.world,0,&o,&n); CHECK(n.build==NO_BUILD && n.grain==100);
    preview(&g.world,0,&o,100,&p,&r);
    CHECK(p.building[1]==1 && farmland(&p)==280 && r.harvest==1288);
    CHECK(r.sale_income==528 && r.sold==1 && r.income==200 && r.cost==45 && p.cash==473);
    fresh(); g.world.player[0].cash=0; g.world.player[0].debt=400;
    g.world.player[0].savings=1000; o=orders[0]; o.tax=0;
    preview(&g.world,0,&o,100,&p,&r);
    CHECK(p.debt==400 && r.repaid==80 && r.forced_savings==80 && p.savings==970);
    CHECK(r.forced_grain==0 && r.forced_income==0);
    g.world.player[0].savings=0; g.world.player[0].building[1]=2;
    preview(&g.world,0,&o,100,&p,&r);
    CHECK(r.forced_buildings[1]==1 && r.forced_income==528 && r.repaid==100 && p.cash==428);
    fresh(); g.world.player[0].people=MIN_POP; g.world.player[0].land=MIN_LAND;
    g.world.player[0].grain=0; g.world.player[0].cash=0; g.world.player[0].debt=120000UL;
    o=orders[0]; o.tax=0;
    preview(&g.world,0,&o,100,&p,&r);
    CHECK(p.debt==132004UL && r.credit_interest==12000 && r.cost==12004);
    CHECK(r.repaid==0 && p.land==MIN_LAND);
    g.world.player[0].debt=40000000UL;
    preview(&g.world,0,&o,100,&p,&r);
    CHECK(p.debt==44000004UL && r.credit_interest==4000000UL && r.cost==4000004UL);
    puts("Bank interest, credit, voluntary sales, liquidation, high legacy debt: PASS");
}
static void test_new_buildings(void)
{
    U8 b;
    fresh(); o=orders[0];
    g.world.player[0].building[4]=2;
    preview(&g.world,0,&o,100,&p,&r);
    CHECK(normal_need(&g.world.player[0])==840);
    CHECK(r.normal_need==840 && r.need==840 && r.food==840 && r.coverage==100);
    CHECK(r.village_food==160 && r.village_people==10 && p.people==1040);
    CHECK(r.harvest==1000 && r.cost==64);
    o.ration=80; preview(&g.world,0,&o,100,&p,&r);
    CHECK(r.need==672 && r.coverage==80 && r.village_people==0 && p.people==949);
    o.ration=100; g.world.player[0].happy=10;
    preview(&g.world,0,&o,100,&p,&r); CHECK(r.village_people==0 && p.people<1000);
    g.world.player[0].happy=60; g.world.player[0].land=202;
    preview(&g.world,0,&o,100,&p,&r); CHECK(p.people==1010 && r.village_people==0);
    g.world.player[0].land=207;
    preview(&g.world,0,&o,100,&p,&r); CHECK(p.people==1035 && r.village_people==5);
    g.world.player[0].land=300; g.world.player[0].people=1001;
    preview(&g.world,0,&o,100,&p,&r);
    CHECK(r.normal_need==840 && r.village_food==161 && r.coverage==100);
    fresh(); o=orders[0]; o.tax=22; g.world.player[0].building[4]=1;
    preview(&g.world,0,&o,100,&p,&r);
    CHECK(r.normal_need==920 && r.village_food==80 && r.village_people==5 && p.people==1035 && p.happy==60);
    g.world.player[0].people=199;
    preview(&g.world,0,&o,100,&p,&r);
    CHECK(r.normal_need==183 && r.village_people==1 && p.people==205);
    g.world.player[0].building[4]=2;
    preview(&g.world,0,&o,100,&p,&r);
    CHECK(r.normal_need==167 && r.village_people==2 && p.people==206);
    g.world.player[0].people=1000; g.world.player[0].building[4]=3;
    preview(&g.world,0,&o,100,&p,&r);
    CHECK(r.normal_need==760 && r.village_people==15 && p.people==1045);
    fresh(); o=orders[0]; o.build=4;
    preview(&g.world,0,&o,100,&p,&r);
    CHECK(r.built==4 && r.normal_need==1000 && r.village_food==0 && r.village_people==0 && r.cost==40);
    g.world.player[0].building[4]=1; o.build=NO_BUILD; o.sell=5;
    preview(&g.world,0,&o,100,&p,&r);
    CHECK(r.sold==4 && r.sale_income==180 && r.normal_need==1000 && r.village_people==0);
    fresh(); o=orders[0]; g.world.player[0].building[6]=3;
    preview(&g.world,0,&o,100,&p,&r); CHECK(r.church_happy==3 && p.happy==64 && r.cost==85);
    g.world.player[0].happy=98;
    preview(&g.world,0,&o,100,&p,&r); CHECK(r.church_happy==1 && p.happy==100);
    fresh(); o=orders[0]; g.world.player[0].building[5]=2;
    preview(&g.world,0,&o,100,&p,&r); CHECK(r.palace_points==10 && r.cost==120);
    settle_year(&g,orders,reports); CHECK(g.world.player[0].history[0][4]==50 && reports[0].palace_points==10);
    fresh(); o=orders[0]; g.world.player[0].building[5]=3;
    g.world.player[0].people=4000; g.world.player[0].land=1000; g.world.player[0].grain=10000;
    preview(&g.world,0,&o,100,&p,&r); CHECK(r.palace_points==0);
    fresh(); g.world.player[0].land=500; g.world.player[0].cash=10000;
    for(b=0;b<BUILDINGS;++b) g.world.player[0].building[b]=3;
    CHECK(occupied_land(&g.world.player[0])==375);
    settle_year(&g,orders,reports); CHECK(g.world.player[0].history[0][3]==100);
    g.world.player[0].building[6]=4; CHECK(!valid_game(&g));
    puts("Village food/births, capacity, delayed effects, sales, church, palace, capped ratings: PASS");
}
/* Fixed xorshift seeds: weather100, then requested ID and each level gate. */
static const U16 building_event_seeds[7][3] = {
    {59,52,15},{96,91,111},{7,162,422},{21,183,71},
    {266,14,176},{47,202,128},{61,185,6}
};
static void event_fixture(U8 event,U8 gate)
{
    fresh(); g.world.year=3; g.world.last_event_year=0;
    g.rng=building_event_seeds[event-9][gate];
    g.world.player[0].land=1000; g.world.player[0].grain=5000;
    g.world.player[0].cash=10000; g.world.player[0].happy=54;
    g.world.player[0].building[event-9]=3;
}
static U8 ordinary_fallback(U32 seed)
{
    random_next(&seed); random_next(&seed);
    return 1+(U8)((seed>>16)%8);
}
static void test_rations_and_building_events(void)
{
    U8 event,gate,level,i,expected;
    U16 people;
    U32 expected_rng,held_rng;
    for(people=1000;people<=1005;++people) {
        fresh();g.world.player[0].people=people;g.world.player[0].land=1000;
        g.world.player[0].grain=5000;o=orders[0];o.ration=120;
        preview(&g.world,0,&o,100,&p,&r);
        CHECK(r.need==(U16)(((U32)people*120+99)/100));
        CHECK(r.food==r.need && r.coverage==120 && p.happy==63);
    }
    g.world.player[0].people=1001;o.ration=80;
    preview(&g.world,0,&o,100,&p,&r);CHECK(r.need==800 && r.coverage==79);
    o.ration=100;preview(&g.world,0,&o,100,&p,&r);CHECK(r.need==1001 && r.coverage==100);
    g.world.player[0].people=1003;g.world.player[0].building[4]=1;o.ration=120;
    preview(&g.world,0,&o,100,&p,&r);CHECK(r.normal_need==922 && r.need==1107 && r.coverage==120);
    g.world.player[0].grain=0;
    preview(&g.world,0,&o,100,&p,&r);CHECK(r.food==0 && r.coverage==0);
    for(event=9;event<=15;++event) for(gate=0;gate<3;++gate) for(level=0;level<=3;++level) {
        event_fixture(event,gate);g.world.player[0].building[event-9]=level;
        expected=gate<level ? event : ordinary_fallback(g.rng);
        expected_rng=g.rng;
        /* Weather, one event per house and four market draws; no extra fallback. */
        for(i=0;i<9;++i)random_next(&expected_rng);
        settle_year(&g,orders,reports);
        CHECK(reports[0].event==expected && reports[0].weather==100);
        CHECK(g.rng==expected_rng && valid_game(&g));
        CHECK(g.world.player[0].building[event-9]==level);
    }
    event_fixture(14,0);g.world.player[0].happy=55;expected=ordinary_fallback(g.rng);
    settle_year(&g,orders,reports);CHECK(reports[0].event==expected);
    event_fixture(12,0);g.world.player[0].people=999;expected=ordinary_fallback(g.rng);
    settle_year(&g,orders,reports);CHECK(reports[0].event==expected);
    event_fixture(12,0);g.world.player[0].people=1000;
    settle_year(&g,orders,reports);CHECK(reports[0].event==12 && reports[0].event_cash==-150 && reports[0].cost==226);
    event_fixture(9,0);g.world.player[0].grain=GRAIN_MAX;
    settle_year(&g,orders,reports);CHECK(reports[0].event_grain==-600 && reports[0].loss>=600);
    event_fixture(9,0);g.world.player[0].grain=0;
    settle_year(&g,orders,reports);CHECK(reports[0].event_grain==0);
    event_fixture(10,0);g.world.player[0].building[1]=2;
    settle_year(&g,orders,reports);
    CHECK(reports[0].event_cash==-120 && reports[0].event_grain==-173 && reports[0].harvest==1558);
    event_fixture(11,0);settle_year(&g,orders,reports);
    CHECK(reports[0].event_cash==-240 && reports[0].income==395 && reports[0].cost==334);
    for(level=0;level<=3;++level) {
        event_fixture(13,0);g.world.player[0].building[3]=level;
        settle_year(&g,orders,reports);
        CHECK(reports[0].event_people==-(I16)(level<2 ? 30 : 20) && reports[0].event_happy==-2);
        CHECK(reports[0].normal_need==(U16)((U32)(1000+reports[0].event_people)*76U/100U));
    }
    event_fixture(13,0);g.world.player[0].people=MIN_POP;
    settle_year(&g,orders,reports);CHECK(reports[0].event_people==0 && g.world.player[0].people>=MIN_POP);
    for(i=0;i<4;++i) {
        people=i==0 ? 100 : (i==1 ? 101 : (i==2 ? 1000 : 10000));
        event_fixture(15,0);g.world.player[0].people=people;g.world.player[0].land=LAND_MAX;
        g.world.player[0].grain=GRAIN_MAX;g.world.player[0].happy=1;
        settle_year(&g,orders,reports);
        CHECK(reports[0].event_people==-(I16)(i==0 ? 0 : (i==1 ? 1 : (i==2 ? 10 : 20))));
        CHECK(reports[0].event_happy==-1 && g.world.player[0].people>=MIN_POP);
    }
    event_fixture(14,0);g.world.year=33;g.world.last_event_year=30;g.rng=509;
    g.world.player[0].happy=1;g.world.first_election.winners=1;g.world.first_election.candidates=15;
    g.world.first_election.votes[0]=5;
    settle_year(&g,orders,reports);
    CHECK(reports[0].event==14 && reports[0].imperial_event==6);
    CHECK(reports[0].event_happy==-1 && reports[0].imperial_happy==2);
    event_fixture(10,0);g.world.player[0].building[1]=1;g.world.player[0].cash=0;orders[0].tax=0;
    settle_year(&g,orders,reports);
    CHECK(reports[0].event_cash==-60 && reports[0].credit_interest==6 && reports[0].cost==111 && g.world.player[0].debt==111);
    event_fixture(9,0);g.world.player[0].building[0]=1;copy=g;
    settle_year(&g,orders,reports);held_rng=g.rng;CHECK(reports[0].event==9);
    g=copy;orders[0].sell=1;settle_year(&g,orders,reports);
    CHECK(reports[0].event<=8 && reports[0].sold==0 && g.rng==held_rng);
    g=copy;g.world.player[0].building[0]=0;order_default(&orders[0]);orders[0].build=0;
    settle_year(&g,orders,reports);
    CHECK(reports[0].event<=8 && reports[0].built==0 && g.rng==held_rng);
    event_fixture(10,0);g.world.player[0].building[1]=1;orders[0].build=1;
    settle_year(&g,orders,reports);
    CHECK(reports[0].built==1 && reports[0].event_cash==-60 && reports[0].cost==105);
    puts("Ration rounding, seven building events, level gates, caps, old levels and RNG: PASS");
}
static void test_v5_v6_save_migration(void)
{
    U8 i,b,k,version;U16 crc;U32 generation;
    for(version=5;version<=7;++version) {
    fresh();g.world.year=45;g.world.last_event_year=44;g.rng=0xfffffff1UL;
    g.world.action_seed=tactic_seed(g.rng);
    for(i=0;i<PLAYERS;++i) {
        g.world.player[i].debt=120000UL+i;g.world.player[i].savings=432+i;
        for(b=0;b<BUILDINGS;++b)g.world.player[i].building[b]=(i+b)%4;
        for(b=0;b<5;++b)for(k=0;k<ELECTORS;++k)g.world.player[i].history[b][k]=(i*20+b+k)%101;
    }
    elect(&g.world,&g.world.first_election);
    for(i=0;i<PLAYERS;++i)g.world.first_totals[i]=total_rating(&g.world,i);
    CHECK(valid_game(&g));
    encode_save(&g,0xfedcba98UL,wire);wire[4]=version;wire[5]=1;wire[6]=1;
    crc=checksum(wire,BUILDING_SAVE_SIZE-2);wire[BUILDING_SAVE_SIZE-2]=(U8)crc;wire[BUILDING_SAVE_SIZE-1]=(U8)(crc>>8);
    CHECK(decode_save(wire,&copy,&generation)==IO_OK && generation==0xfedcba98UL);
    CHECK(!memcmp(&g,&copy,sizeof(g)));
    CHECK(disk_remove("k3-3-b")==IO_OK && disk_write("k3-3-a",wire,BUILDING_SAVE_SIZE)==IO_OK);
    CHECK(storage_load(2,&loaded)==IO_OK && !memcmp(&g,&loaded,sizeof(g)));
    encode_save(&copy,generation,wire);CHECK(wire[4]==8 && wire[5]==9 && wire[6]==1);
    settle_year(&g,orders,reports);settle_year(&copy,orders,again);
    CHECK(!memcmp(&g,&copy,sizeof(g)) && !memcmp(reports,again,sizeof(reports)));
    g.world.year=61;g.world.last_event_year=60;g.world.action_seed=tactic_seed(g.rng);encode_save(&g,12,wire);wire[4]=version;wire[5]=1;wire[6]=1;
    crc=checksum(wire,BUILDING_SAVE_SIZE-2);wire[BUILDING_SAVE_SIZE-2]=(U8)crc;wire[BUILDING_SAVE_SIZE-1]=(U8)(crc>>8);
    CHECK(decode_save(wire,&copy,&generation)==IO_OK && !memcmp(&g,&copy,sizeof(g)));
    loaded=copy;settle_year(&copy,orders,reports);CHECK(!memcmp(&loaded,&copy,sizeof(copy)));
    wire[5]=0;CHECK(decode_save(wire,&copy,&generation)==IO_CORRUPT);
    }
    puts("V5/V6/V7 saves: preserved world/history, default tactics and continuation: PASS");
}
static void test_saves(void)
{
    U32 gen;
    U16 crc;
    U8 i;
    fresh(); encode_save(&g,12,wire);
    CHECK(decode_save(wire,&copy,&gen)==0 && gen==12 && !memcmp(&g,&copy,sizeof(g)));
    CHECK(wire[4]==SAVE_VERSION);
    /* A legacy save has no private tactic stream; migration starts it from
     * the stored current event RNG without changing that event stream. */
    g.world.action_seed=tactic_seed(g.rng);
    /* V4 has the same finances, but only four building bytes per player. */
    for(i=0;i<4;++i) {
        memmove(wire+28+i*47,wire+28+i*50,20);
        memmove(wire+28+i*47+20,wire+28+i*50+23,27);
    }
    memmove(wire+216,wire+228,27);
    wire[4]=4; wire[5]=FINANCE_SAVE_SIZE; wire[6]=0;
    crc=checksum(wire,FINANCE_SAVE_SIZE-2);
    wire[FINANCE_SAVE_SIZE-2]=(U8)crc; wire[FINANCE_SAVE_SIZE-1]=(U8)(crc>>8);
    CHECK(decode_save(wire,&copy,&gen)==0 && !memcmp(&g,&copy,sizeof(g)));
    CHECK(disk_write("k3-3-a",wire,FINANCE_SAVE_SIZE)==0);
    CHECK(storage_load(2,&copy)==0 && !memcmp(&g,&copy,sizeof(g)));
    /* Convert actual player records to the old 45-byte layout. */
    for(i=0;i<4;++i) {
        memmove(wire+28+i*45,wire+28+i*47,8);
        memset(wire+28+i*45+8,0,4);
        memmove(wire+28+i*45+12,wire+28+i*47+14,33);
    }
    wire[4]=1; wire[5]=LEGACY_SAVE_SIZE; wire[6]=0;
    crc=checksum(wire,LEGACY_SAVE_SIZE-2);
    wire[LEGACY_SAVE_SIZE-2]=(U8)crc; wire[LEGACY_SAVE_SIZE-1]=(U8)(crc>>8);
    CHECK(decode_save(wire,&copy,&gen)==0 && !memcmp(&g,&copy,sizeof(g)));
    CHECK(disk_write("k3-3-a",wire,LEGACY_SAVE_SIZE)==0);
    CHECK(storage_load(2,&copy)==0 && !memcmp(&g,&copy,sizeof(g)));
    CHECK(disk_write("k3-3-a",wire,SAVE_SIZE)==0);
    CHECK(storage_load(2,&copy)==IO_CORRUPT);
    wire[25]^=1; CHECK(decode_save(wire,&copy,&gen)==IO_CORRUPT);
    encode_save(&g,12,wire); wire[4]=99; CHECK(decode_save(wire,&copy,&gen)==IO_VERSION);
    CHECK(storage_save(0,&g)==0);
    for(i=0;i<4;++i) ai_order(&g.world,i,&orders[i]);
    settle_year(&g,orders,reports);
    CHECK(storage_save(0,&g)==0); CHECK(storage_load(0,&copy)==0 && !memcmp(&g,&copy,sizeof(g)));
    fault=IO_FULL; CHECK(storage_save(0,&g)==IO_FULL); fault=0;
    CHECK(storage_load(0,&copy)==0 && !memcmp(&g,&copy,sizeof(g)));
    fault=IO_PROTECTED; CHECK(storage_save(0,&g)==IO_PROTECTED); fault=0;
    CHECK(storage_load(0,&copy)==0 && !memcmp(&g,&copy,sizeof(g)));
    for(i=0;i<4;++i) ai_order(&g.world,i,&orders[i]);
    settle_year(&g,orders,reports); settle_year(&copy,orders,again);
    CHECK(!memcmp(&g,&copy,sizeof(g)));
    CHECK(storage_save(1,&g)==0 && storage_save(2,&g)==0);
    CHECK(storage_load(1,&copy)==0 && !memcmp(&g,&copy,sizeof(g)));
    loaded=g; memset(files[2],0,SAVE_SIZE);
    CHECK(storage_load(1,&g)==IO_CORRUPT && !memcmp(&g,&loaded,sizeof(g)));
    puts("Save roundtrip, corruption/version, full/protected, continuation: PASS");
}
static void test_limits(void)
{
    U8 i,b,year;
    U32 state=123456UL,gen;
    fresh();
    for(i=0;i<4;++i) {
        g.world.player[i].people=POP_MAX; g.world.player[i].land=LAND_MAX;
        g.world.player[i].grain=GRAIN_MAX; g.world.player[i].cash=MONEY_MAX;
        g.world.player[i].debt=120000UL; g.world.player[i].savings=MONEY_MAX;
        g.world.player[i].happy=0;
        for(b=0;b<BUILDINGS;++b) g.world.player[i].building[b]=3;
    }
    for(year=0;year<YEARS;++year) {
        for(i=0;i<4;++i) {
            orders[i].tax=(U8)random_next(&state);
            orders[i].ration=(U8)random_next(&state);
            orders[i].build=(U8)random_next(&state);
            orders[i].grain=(I16)random_next(&state);
            orders[i].land=(I16)random_next(&state);
            orders[i].loan=(I16)random_next(&state);
            orders[i].deposit=(I16)random_next(&state);
            orders[i].sell=(U8)random_next(&state);
        }
        settle_year(&g,orders,reports); CHECK(valid_game(&g));
        encode_save(&g,1,wire); CHECK(!decode_save(wire,&copy,&gen));
        CHECK(!memcmp(&g,&copy,sizeof(g)));
    }
    copy=g; settle_year(&g,orders,reports); CHECK(!memcmp(&g,&copy,sizeof(g)));
    g.world.year=0; encode_save(&g,1,wire);
    CHECK(decode_save(wire,&copy,&gen)==IO_CORRUPT);
    puts("Maximum values, malformed orders, saturation, final year guard: PASS");
}
static void simulate(U16 count,U8 baseline)
{
    U16 seed;
    U8 i,j,t,mode,seat;
    U32 start,elapsed;
    for(seed=1;seed<=count;++seed) {
        game_init(&g,0,seed*7919UL+baseline);
        seat=seed%4;
        for(i=0;i<4;++i) g.world.player[i].persona=(((i+seed%4)%4)+seed/4)%3;
        for(t=0;t<YEARS;++t) {
            start=cycles();
            for(i=0;i<4;++i) {
                if(i==1) start=cycles(); /* Exclude the human slot's AI stand-in. */
                ai_order(&g.world,i,&orders[i]);
                if(baseline && i==seat) {
                    mode=baseline-1;
                    if(mode==0) orders[i].tax=40;
                    if(mode==1) { orders[i].build=NO_BUILD; orders[i].land=0; }
                    if(mode==2) { orders[i].build=t%4; orders[i].land=0; }
                }
            }
            settle_year(&g,orders,reports);
            elapsed=cycles()-start;
            if(elapsed>worst_cycles) worst_cycles=elapsed;
            CHECK(valid_game(&g));
            for(i=0;i<4;++i) {
                j=g.world.player[i].persona;
                if(!baseline) {
                    if(reports[i].coverage<100) ++hunger[j];
                    if(g.world.player[i].debt>credit_limit(&g.world.player[i])) ++defaults[j];
                }
            }
        }
        elect(&g.world,&e); CHECK(e.winners!=0);
        if(!baseline) {
            for(i=0;i<4;++i) {
                j=g.world.player[i].persona; ++personan[j];
                popsum[j]+=g.world.player[i].people; cashsum[j]+=g.world.player[i].cash;
                scoresum[j]+=total_rating(&g.world,i);
                if(e.winners&(1U<<i)) { ++wins[i]; ++persona_wins[j]; }
            }
        } else if(e.winners&(1U<<seat)) ++baseline_wins[baseline-1];
        if(seed%50==0) printf("Campaigns mode %u: %u/%u complete\n",baseline,seed,count);
    }
}
int main(int argc,char **argv)
{
    U8 i;
    U16 count=argc>1 ? atoi(argv[1]) : 200;
    test_rules(); test_land_and_market(); test_election(); test_finance(); test_new_buildings();
    test_rations_and_building_events(); test_saves(); test_v5_v6_save_migration(); test_limits();
    if(argc>1 && !strcmp(argv[1],"--rules-only")) {
        printf("PASS %u rule/save checks; tournament skipped\n",checks);return 0;
    }
    simulate(count,0);
    for(i=1;i<=3;++i) simulate(40,i);
#ifdef __CC65__
    printf("Worst cycles (THREE AI + year): %lu = %lu ms at PAL clock\n",(unsigned long)worst_cycles,(unsigned long)(worst_cycles/985));
#else
    puts("Native C rules check; C64 cycle budget requires sim65.");
#endif
    for(i=0;i<4;++i) printf("Seat %u wins: %u\n",i,wins[i]);
    for(i=0;i<3;++i) printf("Persona %u: wins %u/%u mean population %lu cash %lu rating %lu hungry years %u over-limit years %u\n",i,persona_wins[i],personan[i],(unsigned long)(popsum[i]/personan[i]),(unsigned long)(cashsum[i]/personan[i]),(unsigned long)(scoresum[i]/personan[i]),hunger[i],defaults[i]);
    for(i=0;i<3;++i) printf("Baseline %u wins %u/40\n",i,baseline_wins[i]);
    CHECK(worst_cycles<4500000UL);
    CHECK(baseline_wins[0]<=16 && baseline_wins[1]<=16 && baseline_wins[2]<=20);
    for(i=0;i<3;++i) CHECK(persona_wins[i]>0);
    printf("PASS %u checks; %u full AI campaigns plus 120 baseline campaigns\n",checks,count);
    return 0;
}
