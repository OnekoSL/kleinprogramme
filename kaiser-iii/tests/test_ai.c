#include "game.h"
#include <stdio.h>
#include <stdlib.h>
static Game g;
static Order o;
static Player p;
static Report r;
static U16 checks;
#define CHECK(x) do { ++checks; if(!(x)) { printf("FAIL line %u: %s\n",__LINE__,#x); exit(1); } } while(0)
static void fresh(void) { game_init(&g,1,42); }
static void test_ai_planning(void)
{
    U8 b,persona;
    Player *a;
    for(persona=0;persona<3;++persona) {
        fresh(); a=&g.world.player[0]; a->persona=persona;
        g.world.year=2; a->building[1]=1;
        ai_order(&g.world,0,&o); CHECK(o.build!=4);
        /* A village is useful with spare fields and a sustainable food surplus,
         * but must not be built in the same rich country with too few fields. */
        a->people=4000; a->land=1800; a->grain=8000; a->cash=10000; a->happy=50;
        g.world.year=20;
        for(b=0;b<BUILDINGS;++b) a->building[b]=3;
        a->building[4]=0;
        ai_order(&g.world,0,&o); CHECK(o.build==4);
        a->land=occupied_land(a)+300;
        ai_order(&g.world,0,&o); CHECK(o.build!=4);
        /* Neither church nor palace earns a fictitious benefit at the cap. */
        a->land=1800; a->building[4]=3; a->building[5]=a->building[6]=0;
        a->happy=100; g.world.year=25;
        ai_order(&g.world,0,&o); CHECK(o.build==NO_BUILD);
        /* Builder already capped: the palace must stand before the actual
         * five-year election window, not be credited on its construction year. */
        a->people=2000; a->happy=50; a->grain=6000; a->land=1000; a->building[6]=3;
        g.world.year=24; ai_order(&g.world,0,&o); CHECK(o.build!=5);
        g.world.year=25; ai_order(&g.world,0,&o); CHECK(o.build==5);
        g.world.year=30; ai_order(&g.world,0,&o); CHECK(o.build!=5);
        fresh(); a=&g.world.player[0]; a->persona=persona;
        a->debt=2000; a->cash=0; a->grain=0;
        ai_order(&g.world,0,&o); CHECK(o.build==NO_BUILD && o.land==0 && o.deposit<=0);
        fresh(); a=&g.world.player[0]; a->persona=persona;
        a->people=10000; a->land=300; a->cash=10000; a->grain=0;
        for(b=0;b<BUILDINGS;++b) a->building[b]=3;
        ai_order(&g.world,0,&o); CHECK(o.grain>0 && o.deposit<=0 && o.build==NO_BUILD);
        fresh(); a=&g.world.player[0]; a->persona=persona;
        a->people=1000; a->land=1000; a->cash=10000; a->grain=0;
        for(b=0;b<BUILDINGS;++b) a->building[b]=3;
        ai_order(&g.world,0,&o); CHECK(o.grain>=34 && trade_cost(o.grain,g.world.price[0])+o.deposit<=a->cash);
        preview(&g.world,0,&o,70,&p,&r); CHECK(r.seed==34 && r.harvest>0 && r.coverage==100);
        a->cash=0;
        ai_order(&g.world,0,&o); CHECK(o.grain>=34 && o.loan>0);
        /* Construction occupies fields immediately. A small, land-poor state
         * must not buy a market hall at the cost of this year's food. */
        fresh(); a=&g.world.player[0]; a->persona=persona;
        a->people=100; a->land=50; a->grain=0; a->cash=10000;
        a->building[0]=a->building[6]=1;
        ai_order(&g.world,0,&o); preview(&g.world,0,&o,70,&p,&r);
        CHECK(r.coverage==100);
        /* Food planning uses the v7 eight-percent village discount, while
         * preserving seed and a quarter-year reserve before bank deposits. */
        fresh(); a=&g.world.player[0]; a->persona=persona;
        a->people=1000; a->land=375; a->grain=0; a->cash=10000;
        for(b=0;b<BUILDINGS;++b) a->building[b]=3;
        a->building[4]=1; g.world.year=60;
        ai_order(&g.world,0,&o); CHECK(o.grain==952 && o.build==NO_BUILD);
        preview(&g.world,0,&o,70,&p,&r);
        CHECK(r.normal_need==920 && r.seed==5 && r.coverage==100);
    }
    puts("AI food/debt priority, conditional villages, capped benefits and palace timing: PASS");
}
int main(void) { test_ai_planning(); printf("PASS %u AI planning checks\n",checks); return 0; }
