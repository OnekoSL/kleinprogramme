#include "game.h"
#include "save.h"
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

U8 disk_read(const char*n,U8*d,U16 z){(void)n;(void)d;(void)z;return IO_MISSING;}
U8 disk_write(const char*n,const U8*d,U16 z){(void)n;(void)d;(void)z;return IO_WRITE;}
U8 disk_remove(const char*n){(void)n;return IO_WRITE;}
static int disable_actions;
static FILE *trace;

typedef struct {
    double win[2],top;
    unsigned points[2],people[2],happy[2],cash[2],savings[2];
    U32 debt[2];
    unsigned hungry[2],underfed[2],overlimit[2],forced[2];
    unsigned deficit[2],normal_sum[2],ration120[2],full120[2],missed120[2];
    unsigned built[2][BUILDINGS],held[2][BUILDINGS],level[2][BUILDINGS];
    unsigned spent[2][BUILDINGS],upkeep[2][BUILDINGS],first[BUILDINGS],last[BUILDINGS];
    unsigned effects[2][4];
    unsigned ratings[2][ELECTORS];
    unsigned phases[2],choices[2][4],funded[2][4],results[2][5];
    unsigned fees[2],damage[2],incoming[2],leader[2],active[2],debt_gate[2],food_gate[2],reserve_gate[2],counterable[2],counters[2];
} Stats;
typedef struct {
    Stats p[PLAYERS];
    U8 weather[YEARS],event[YEARS][PLAYERS],imperial[YEARS][PLAYERS],first_mask;
} Run;
static FILE *players,*buildings,*pairs;
static unsigned long long neutral_checks;
static int bits(U8 mask) { int n=0; while(mask) { n+=mask&1;mask>>=1; } return n; }
static int same_order(const Order*a,const Order*b) {
    return a->tax==b->tax && a->ration==b->ration && a->build==b->build && a->grain==b->grain && a->land==b->land && a->loan==b->loan && a->deposit==b->deposit && a->sell==b->sell;
}
static void run(U32 seed,const U8 personas[4],int focal,int forbidden,int check,Run*out) {
    Game g; Order orders[4],neutral; Report reports[4]; Election e;
    unsigned y,i,b,k,phase,cost[4],total,best=0,ties=0;
    game_init(&g,0,seed);memset(out,0,sizeof(*out));
    for(i=0;i<4;i++) g.world.player[i].persona=personas[i];
    for(y=0;y<YEARS;y++) {
        phase=y/30;
        for(i=0;i<4;i++) {
            Player*p=&g.world.player[i];Stats*s=&out->p[i];
            ai_order(&g.world,i,&orders[i]);
#if SAVE_VERSION >= 8
            if(disable_actions || (int)i==focal) { orders[i].tactic=0; orders[i].target=NONE; }
            if((y+1)%3==0) {
                Player forecast;Report prediction;unsigned j,lead=0;
                s->phases[phase]++;s->choices[phase][orders[i].tactic]++;
                if(orders[i].tactic) {
                    s->active[phase]++;
                    preview_normalized(&g.world,i,&orders[i],70,&forecast,&prediction);
                    s->debt_gate[phase]+=forecast.debt!=0;
                    s->food_gate[phase]+=prediction.coverage<100;
                    s->reserve_gate[phase]+=forecast.cash<upkeep(&forecast)+300U+ACTION_FEE;
                    for(j=0;j<4;j++) if(j!=i && total_rating(&g.world,j)>lead)lead=total_rating(&g.world,j);
                    s->leader[phase]+=total_rating(&g.world,orders[i].target)==lead;
                    if(g.world.last_tactic[orders[i].target]) {
                        s->counterable[phase]++;
                        s->counters[phase]+=orders[i].tactic==(g.world.last_tactic[orders[i].target]+1)%3+1;
                    }
                }
            }
#else
            if((y+1)%3==0){s->phases[phase]++;s->choices[phase][0]++;}
#endif
            cost[i]=build_cost(p,orders[i].build);
            for(b=0;b<BUILDINGS;b++) {
                s->held[phase][b]+=p->building[b];
                s->upkeep[phase][b]+=building_upkeep[b]*p->building[b]*p->building[b];
            }
        }
        settle_year(&g,orders,reports);
        if(!valid_game(&g)) { fprintf(stderr,"Invalid game\n");exit(3); }
        if(trace) {
            U8 bytes[SAVE_SIZE];encode_save(&g,1,bytes);
            /* v7/v8 economic-state comparison: omit version/length and appended tactics/CRC. */
            fwrite(bytes,1,4,trace);fwrite(bytes+7,1,248,trace);
        }
        out->weather[y]=reports[0].weather;
        for(i=0;i<4;i++) {
            Player*p=&g.world.player[i];Report*r=&reports[i];Stats*s=&out->p[i];
            out->event[y][i]=r->event;out->imperial[y][i]=r->imperial_event;
#if SAVE_VERSION >= 8
            if((y+1)%3==0) {
                s->funded[phase][g.world.last_tactic[i]]++;
                s->results[phase][r->action_result]++;
                s->fees[phase]+=r->action_cost;s->damage[phase]+=r->action_damage;s->incoming[phase]+=r->action_loss;
            }
#endif
            s->underfed[phase]+=r->coverage<100;s->hungry[phase]+=r->coverage<95;
            s->normal_sum[phase]+=r->normal_need;
            if(r->food<r->normal_need)s->deficit[phase]+=r->normal_need-r->food;
            if(orders[i].ration==120) {
                s->ration120[phase]++;
                if(r->food==r->need) {s->full120[phase]++;if(r->coverage<120)s->missed120[phase]++;}
            }
            s->overlimit[phase]+=p->debt>credit_limit(p);
            if(r->built<BUILDINGS) {
                b=r->built;s->built[phase][b]++;s->spent[phase][b]+=cost[i];
                if(!s->first[b]) s->first[b]=y+1;
                s->last[b]=y+1;
            }
            for(b=0;b<BUILDINGS;b++) s->forced[phase]+=r->forced_buildings[b];
            s->effects[phase][0]+=r->village_food;s->effects[phase][1]+=r->village_people;
            s->effects[phase][2]+=r->palace_points;s->effects[phase][3]+=r->church_happy;
        }
        if(y==29 || y==59) {
            elect(&g.world,&e);if(y==29) out->first_mask=e.winners;
            for(i=0;i<4;i++) {
                Player*p=&g.world.player[i];Stats*s=&out->p[i];
                s->win[phase]=(e.winners&(1U<<i)) ? 1.0/bits(e.winners) : 0;
                s->points[phase]=total_rating(&g.world,i);s->people[phase]=p->people;
                s->happy[phase]=p->happy;s->cash[phase]=p->cash;s->savings[phase]=p->savings;s->debt[phase]=p->debt;
                for(b=0;b<BUILDINGS;b++)s->level[phase][b]=p->building[b];
                for(k=0;k<ELECTORS;k++)s->ratings[phase][k]=rating(&g.world,i,k);
            }
        }
    }
    for(i=0;i<4;i++) {total=out->p[i].points[0]+out->p[i].points[1];if(total>best){best=total;ties=1;}else if(total==best)ties++;}
    for(i=0;i<4;i++)out->p[i].top=out->p[i].points[0]+out->p[i].points[1]==best?1.0/ties:0;
}
static void emit(const char*study,unsigned si,U32 seed,unsigned comp,const U8 personas[4],const Run*r) {
    unsigned i,b,k,ph;
    for(i=0;i<4;i++) {
        const Stats*s=&r->p[i];
        fprintf(players,"%s,%u,%lu,%u,%u,%u,%.9f,%.9f,%.9f",study,si,(unsigned long)seed,comp,i,personas[i],s->win[0],s->win[1],s->top);
        for(ph=0;ph<2;ph++) {
            fprintf(players,",%u,%u,%u,%u,%u,%lu,%u,%u,%u,%u",s->points[ph],s->people[ph],s->happy[ph],s->cash[ph],s->savings[ph],(unsigned long)s->debt[ph],s->underfed[ph],s->hungry[ph],s->overlimit[ph],s->forced[ph]);
            for(k=0;k<4;k++)fprintf(players,",%u",s->effects[ph][k]);
            for(k=0;k<ELECTORS;k++)fprintf(players,",%u",s->ratings[ph][k]);
            fprintf(players,",%u,%u,%u,%u,%u",s->deficit[ph],s->normal_sum[ph],s->ration120[ph],s->full120[ph],s->missed120[ph]);
        }
        for(ph=0;ph<2;ph++) {
            fprintf(players,",%u,%u,%u,%u,%u,%u,%u,%u,%u,%u,%u",s->phases[ph],s->active[ph],s->fees[ph],s->damage[ph],s->incoming[ph],s->leader[ph],s->debt_gate[ph],s->food_gate[ph],s->reserve_gate[ph],s->counterable[ph],s->counters[ph]);
            for(k=0;k<4;k++)fprintf(players,",%u,%u",s->choices[ph][k],s->funded[ph][k]);
            for(k=0;k<5;k++)fprintf(players,",%u",s->results[ph][k]);
        }
        fputc('\n',players);
        for(b=0;b<BUILDINGS;b++) {
            fprintf(buildings,"%s,%u,%u,%u,%u,%u,%u,%u",study,si,comp,i,personas[i],b,s->first[b],s->last[b]);
            for(ph=0;ph<2;ph++)fprintf(buildings,",%u,%u,%u,%u,%u",s->built[ph][b],s->held[ph][b],s->level[ph][b],s->spent[ph][b],s->upkeep[ph][b]);
            fputc('\n',buildings);
        }
    }
}
