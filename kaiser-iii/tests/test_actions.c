#include "game.h"
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
static Game g, before;
static Order o[PLAYERS], n;
static Report r[PLAYERS], pr;
static Player pp;
static unsigned checks;
#define CHECK(x) do { ++checks; if(!(x)) { printf("FAIL action line %u\n",__LINE__); exit(1); } } while(0)
static void fresh(U8 year,U16 cash) {
    U8 i;
    game_init(&g,0,42);g.world.year=year;g.world.last_event_year=year-1;
    for(i=0;i<PLAYERS;++i) {
        Player *p=&g.world.player[i];
        p->people=100;p->land=50;p->grain=500;p->cash=cash+4;
        order_default(&o[i]);o[i].tax=0;
    }
    if(year>30) elect(&g.world,&g.world.first_election);
}
static U8 beats(U8 a,U8 b) { return a && (!b || b==a%3+1); }
static void matrix(void) {
    U8 a,b,i;
    for(a=0;a<4;++a)for(b=0;b<4;++b) {
        fresh(3,200);o[0].tactic=a;o[0].target=1;o[1].tactic=b;o[1].target=0;
        before=g;preview(&g.world,0,&o[0],100,&pp,&pr);
        CHECK(!memcmp(&before,&g,sizeof(g)) && !pr.action_cost && !pr.action_loss);
        settle_year(&g,o,r);
        CHECK(r[0].action_damage==(beats(a,b)?80:0));
        CHECK(r[1].action_damage==(beats(b,a)?80:0));
        CHECK(r[0].action_result==(a?(beats(a,b)?2:1):0));
        CHECK(r[1].action_result==(b?(beats(b,a)?2:1):0));
        for(i=0;i<PLAYERS;++i) {
            CHECK(g.world.player[i].cash==200-r[i].action_cost-r[i].action_loss);
            CHECK(r[i].cost==4UL+r[i].action_cost+r[i].action_loss);
            CHECK(!g.world.player[i].debt && r[i].action_loss<=80);
        }
        CHECK(g.world.last_tactic[0]==a && g.world.last_tactic[1]==b);
    }
}
static void limits(void) {
    U8 i,j,year,winner,fees[PLAYERS];
    fresh(3,200);o[0].tactic=1;o[0].target=0;
    normalize_order(&g.world,0,&o[0],&n);CHECK(!n.tactic && n.target==NONE);
    o[0].target=4;normalize_order(&g.world,0,&o[0],&n);CHECK(!n.tactic);
    o[0].target=1;o[0].tactic=4;normalize_order(&g.world,0,&o[0],&n);CHECK(!n.tactic);
    fresh(2,200);o[0].tactic=1;o[0].target=1;g.world.last_tactic[0]=3;
    settle_year(&g,o,r);CHECK(!r[0].tactic && g.world.last_tactic[0]==3);
    fresh(3,39);o[0].tactic=1;o[0].target=1;
    settle_year(&g,o,r);CHECK(r[0].action_result==4 && !r[0].action_cost && !g.world.last_tactic[0]);
    fresh(3,40);o[0].tactic=1;o[0].target=1;o[1].tactic=2;o[1].target=0;
    settle_year(&g,o,r);CHECK(r[0].action_result==2 && !r[0].action_damage && !r[1].action_loss);
    CHECK(!g.world.player[0].cash && !g.world.player[1].cash && !g.world.player[1].debt);
    /* A hit cannot cancel an already funded outgoing action in the same phase. */
    fresh(3,90);o[0].tactic=1;o[0].target=1;o[1].tactic=2;o[1].target=2;o[2].tactic=3;o[2].target=0;
    settle_year(&g,o,r);
    for(i=0;i<3;++i) CHECK(r[i].action_damage==50 && r[i].action_loss==50 && !g.world.player[i].cash);
    for(year=3;year<=12;year+=3) {
        fresh(year,200);
        for(i=1;i<PLAYERS;++i) {o[i].tactic=1;o[i].target=0;}
        winner=1+(year/3-1)%3;
        settle_year(&g,o,r);CHECK(r[0].action_attacker==winner && r[0].action_loss==80);
        for(i=1;i<PLAYERS;++i) {
            CHECK(r[i].action_result==(i==winner?2:3));
            CHECK(r[i].action_cost==(i==winner?40:0));
            CHECK(g.world.last_tactic[i]==1);
        }
    }
    /* With a fixed victim each of its three rivals pays exactly once in
     * three phases; the victim's seat cannot distort the fee rotation. */
    for(j=0;j<PLAYERS;++j) {
        memset(fees,0,sizeof(fees));
        for(year=3;year<=9;year+=3) {
            fresh(year,200);
            for(i=0;i<PLAYERS;++i) if(i!=j) {o[i].tactic=1;o[i].target=j;}
            settle_year(&g,o,r);
            for(i=0;i<PLAYERS;++i) fees[i]+=r[i].action_cost;
        }
        for(i=0;i<PLAYERS;++i) CHECK(fees[i]==(i==j?0:40));
    }
    for(year=30;year<=60;year+=30) {
        fresh(year,200);o[0].tactic=1;o[0].target=1;
        settle_year(&g,o,r);CHECK(r[0].action_cost==40 && r[1].action_loss==80);
        CHECK(g.world.year==year+1 && valid_game(&g));
    }
    /* No phase and no fee after the final election. */
    before=g;settle_year(&g,o,r);CHECK(!memcmp(&g,&before,sizeof(g)));
}
static void policy(void) {
    U8 persona,year,tactics=0,active=0,i;
    for(persona=0;persona<3;++persona) {
        game_init(&g,0,1234+persona);
        for(i=0;i<PLAYERS;++i)g.world.player[i].persona=persona;
        for(year=1;year<=YEARS;++year) {
            before=g;
            for(i=0;i<PLAYERS;++i) {
                ai_order(&g.world,i,&o[i]);
                CHECK(!memcmp(&g,&before,sizeof(g)));
                CHECK(year%3==0 || !o[i].tactic);
                if(o[i].tactic) {
                    CHECK(o[i].target<PLAYERS && o[i].target!=i);
                    preview(&g.world,i,&o[i],70,&pp,&pr);
                    CHECK(!pp.debt && pr.coverage>=100 && pp.cash>=upkeep(&pp)+340U);
                    tactics|=1U<<o[i].tactic;++active;
                }
            }
            settle_year(&g,o,r);CHECK(valid_game(&g));
        }
    }
    CHECK(tactics==14 && active>0);
    fresh(3,0);g.world.player[0].debt=2000;g.world.player[0].grain=0;
    ai_order(&g.world,0,&n);CHECK(!n.tactic);
}
static void public_history(void) {
    U8 i,j,k,previous,passmask=0;
    U16 sample,active,counters;
    U32 nonce=0x12345678UL,held;
    for(previous=1;previous<=3;++previous) {
        fresh(24,10000);
        for(i=0;i<PLAYERS;++i) {
            g.world.player[i].people=1000;g.world.player[i].land=1000;g.world.player[i].grain=4000;
            for(j=0;j<5;++j)for(k=0;k<ELECTORS;++k)g.world.player[i].history[j][k]=i==1?90:50;
        }
        g.world.last_tactic[1]=previous;active=counters=0;
        for(sample=0;sample<240;++sample) {
            g.world.action_seed=random_next(&nonce);held=g.rng;
            ai_order(&g.world,0,&n);
            CHECK(held==g.rng && g.world.action_seed==nonce);
            if(!n.tactic) {passmask|=1U<<previous;continue;}
            CHECK(n.target==1);++active;
            counters+=n.tactic==(previous+1)%3+1;
        }
        /* Repeated public tactics are usually countered; the private mix
         * still leaves both acting and conserving cash possible. */
        CHECK(active>60 && active<190 && counters*100U>active*60U);
    }
    CHECK(passmask==14);
}
int main(void) {matrix();limits();policy();public_history();printf("PASS %u action and AI checks\n",checks);return 0;}
