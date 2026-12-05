#include "game.h"
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

void ai_order_masked(const World*,U8,Order*,U8);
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
            if((int)i==focal) ai_order_masked(&g.world,i,&orders[i],127U & ~(1U<<forbidden));
            else ai_order(&g.world,i,&orders[i]);
            if(check) {
                ai_order_masked(&g.world,i,&neutral,127);
                if(!same_order(&orders[i],&neutral)) { fprintf(stderr,"Neutral AI mismatch\n");exit(2); }
                neutral_checks++;
            }
            cost[i]=build_cost(p,orders[i].build);
            for(b=0;b<BUILDINGS;b++) {
                s->held[phase][b]+=p->building[b];
                s->upkeep[phase][b]+=building_upkeep[b]*p->building[b]*p->building[b];
            }
        }
        settle_year(&g,orders,reports);
        if(!valid_game(&g)) { fprintf(stderr,"Invalid game\n");exit(3); }
        out->weather[y]=reports[0].weather;
        for(i=0;i<4;i++) {
            Player*p=&g.world.player[i];Report*r=&reports[i];Stats*s=&out->p[i];
            out->event[y][i]=r->event;out->imperial[y][i]=r->imperial_event;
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
        fputc('\n',players);
        for(b=0;b<BUILDINGS;b++) {
            fprintf(buildings,"%s,%u,%u,%u,%u,%u,%u,%u",study,si,comp,i,personas[i],b,s->first[b],s->last[b]);
            for(ph=0;ph<2;ph++)fprintf(buildings,",%u,%u,%u,%u,%u",s->built[ph][b],s->held[ph][b],s->level[ph][b],s->spent[ph][b],s->upkeep[ph][b]);
            fputc('\n',buildings);
        }
    }
}
static void compare(unsigned si,U32 seed,unsigned comp,const U8 personas[4],const Run*base) {
    Run variant;unsigned i,b,y,j,diff;
    for(i=0;i<4;i++)for(b=4;b<7;b++) {
        const Stats*a=&base->p[i];const Stats*z;
        run(seed,personas,i,b,0,&variant);z=&variant.p[i];diff=0;
        for(y=0;y<YEARS && !diff;y++) {
            if(base->weather[y]!=variant.weather[y])diff=y+1;
            for(j=0;j<4;j++) if(base->event[y][j]!=variant.event[y][j] || base->imperial[y][j]!=variant.imperial[y][j])diff=y+1;
        }
        fprintf(pairs,"%u,%lu,%u,%u,%u,%u,%.9f,%.9f,%d,%d,%.9f,%d,%d,%d,%u,%u,%u\n",si,(unsigned long)seed,comp,i,personas[i],b,
            z->win[0]-a->win[0],z->win[1]-a->win[1],(int)z->points[0]-(int)a->points[0],(int)z->points[1]-(int)a->points[1],z->top-a->top,
            (int)z->people[1]-(int)a->people[1],(int)(z->hungry[0]+z->hungry[1])-(int)(a->hungry[0]+a->hungry[1]),
            (int)(z->cash[1]+z->savings[1])-(int)(a->cash[1]+a->savings[1]),base->first_mask,variant.first_mask,diff);
    }
}
int main(int argc,char**argv) {
    static U32 seeds[10000];U8 p[4];Run result;unsigned n=0,si,code,x,i,k,counts[3],distinct,campaigns=0;
    unsigned pairedSeeds=argc>3?(unsigned)atoi(argv[3]):0;
    const char* seedPath=argc>1?argv[1]:"build/balance/seeds.txt";
    const char* prefix=argc>2?argv[2]:"build/balance-v6/";
    const char* outputs[]={"players.csv","buildings.csv","counterfactual.csv"};
    char path[512];
    FILE*f=fopen(seedPath,"r");unsigned long seed;
    if(strstr(prefix,"balance/") || strstr(prefix,"balance\\")) {fprintf(stderr,"Refusing original study output directory\n");return 1;}
    if(!f)return 1;
    while(n<10000 && fscanf(f,"%lu",&seed)==1)seeds[n++]=(U32)seed;
    if(!n || (n==10000 && fscanf(f,"%lu",&seed)==1)){fclose(f);fprintf(stderr,"Expected1..10000 seeds\n");return 1;}
    fclose(f);
    for(k=0;k<3;k++) {
        if(snprintf(path,sizeof(path),"%s%s",prefix,outputs[k])>=(int)sizeof(path))return 1;
        f=fopen(path,"r");if(f){fclose(f);fprintf(stderr,"Output already exists: %s\n",path);return 1;}
    }
    snprintf(path,sizeof(path),"%splayers.csv",prefix);players=fopen(path,"w");
    snprintf(path,sizeof(path),"%sbuildings.csv",prefix);buildings=fopen(path,"w");
    snprintf(path,sizeof(path),"%scounterfactual.csv",prefix);pairs=fopen(path,"w");
    if(!players||!buildings||!pairs)return 1;
    fputs("study,seed_index,seed,composition,seat,persona,win30,win60,dynasty_top",players);
    for(k=1;k<=2;k++) {
        const char*names[]={"points","people","happy","cash","savings","debt","underfed","hungry","overlimit","forced","village_food","village_people","palace_points","church_happy","treasury","food","citizens","builder","realm","deficit","normal_sum","ration120","full120","missed120"};
        for(i=0;i<24;i++)fprintf(players,",%s%u",names[i],k);
    }
    fputc('\n',players);
    fputs("study,seed_index,composition,seat,persona,building,first_year,last_year,built1,held1,level1,spent1,upkeep1,built2,held2,level2,spent2,upkeep2\n",buildings);
    fputs("seed_index,seed,composition,seat,persona,excluded,delta_win30,delta_win60,delta_points30,delta_points60,delta_dynasty_top,delta_people60,delta_hungry,delta_liquid_assets60,base_crown30,variant_crown30,first_shock_difference\n",pairs);
    for(si=0;si<n;si++) {
        for(code=0;code<81;code++) {
            x=code;memset(counts,0,sizeof(counts));
            for(i=0;i<4;i++){p[i]=x%3;x/=3;counts[p[i]]++;}
            distinct=(counts[0]>0)+(counts[1]>0)+(counts[2]>0);
            if(distinct!=3 && distinct!=1 && !(distinct==2 && counts[0]!=1 && counts[1]!=1 && counts[2]!=1))continue;
            run(seeds[si],p,-1,-1,distinct==3,&result);campaigns++;
            emit(distinct==3?"mixed":(distinct==2?"duel":"homogeneous"),si,seeds[si],code,p,&result);
            if(distinct==3 && si<pairedSeeds)compare(si,seeds[si],code,p,&result);
        }
        if(si%25==24){printf("Seeds %u/%u; baseline campaigns %u; neutral order checks %llu\n",si+1,n,campaigns,neutral_checks);fflush(stdout);}
    }
    fclose(players);fclose(buildings);fclose(pairs);
    printf("DONE baseline=%u paired=%u neutral_order_checks=%llu\n",campaigns,(pairedSeeds<n?pairedSeeds:n)*36*4*3,neutral_checks);
    return 0;
}
