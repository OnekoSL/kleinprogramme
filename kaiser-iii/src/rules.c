#include "game.h"
#include <string.h>

/* Central balance parameters. Integer rounding is always downward unless
 * explicitly stated (fees, seed, interest, 120% rations). All players use these values. */
const U16 building_base[BUILDINGS] = {180, 220, 260, 180, 300, 600, 240};
const U8 building_upkeep[BUILDINGS] = {3, 5, 6, 4, 6, 20, 5};
const U8 building_land[BUILDINGS] = {10, 20, 15, 10, 25, 30, 15};
const U8 title_threshold[3] = {45, 60, 75};
const U8 weather_table[10] = {70,85,85,100,100,100,100,115,115,130};
static const U8 event_cost[BUILDINGS] = {0,60,80,50,0,80,0};

U16 small(U16 a, U16 b) { return a < b ? a : b; }
U16 bounded(U32 n, U16 ceiling) { return n > ceiling ? ceiling : (U16)n; }
U8 score(I32 n) { return n < 0 ? 0 : (n > 100 ? 100 : (U8)n); }
U32 random_next(U32 *s)
{
    U32 x = *s;
    x ^= x << 13; x ^= x >> 17; x ^= x << 5;
    *s = x;
    return x;
}
U32 tactic_seed(U32 seed)
{
    seed^=0xa53c9e17UL;
    return seed ? seed : 1;
}
static void refresh_market(Game *g)
{
    g->world.supply[0] = 600U + (U16)(random_next(&g->rng)%13)*100U;
    g->world.demand[0] = 600U + (U16)(random_next(&g->rng)%13)*100U;
    g->world.supply[1] = 30U + (U16)(random_next(&g->rng)%13)*5U;
    g->world.demand[1] = 30U + (U16)(random_next(&g->rng)%13)*5U;
}
void game_init(Game *g, U8 humans, U32 seed)
{
    U8 i;
    Player *p;
    memset(g, 0, sizeof(*g));
    g->rng = seed ? seed : 1;
    g->world.action_seed=tactic_seed(g->rng);
    g->world.year = 1;
    g->world.campaign_years = YEARS;
    g->world.price[0] = 2; g->world.price[1] = 20;
    refresh_market(g);
    for (i=0; i<PLAYERS; ++i) {
        p = &g->world.player[i];
        p->people=1000; p->land=300; p->cash=1500;
        p->grain=1000; p->happy=60; p->human=i<humans;
        p->persona=(i+2)%3;
    }
}
void order_default(Order *o)
{
    memset(o,0,sizeof(*o)); o->tax=20; o->ration=100; o->build=NO_BUILD; o->target=NONE;
}
U16 credit_limit(const Player *p) { return p->people * 2U / 5U; }
U16 build_cost(const Player *p, U8 b)
{
    U16 level;
    if (b>=BUILDINGS || p->building[b]>=3) return 0;
    level=p->building[b]+1;
    return building_base[b]*level*level;
}
U16 sale_value(const Player *p, U8 b)
{
    U16 level;
    if(b>=BUILDINGS) return 0;
    level=p->building[b];
    return building_base[b]*level*level*3U/5U;
}
U16 occupied_land(const Player *p)
{
    U16 n=0;
    U8 b;
    for(b=0;b<BUILDINGS;++b) n+=building_land[b]*p->building[b];
    return n;
}
U16 farmland(const Player *p)
{
    U16 occupied=occupied_land(p);
    return p->land>occupied ? p->land-occupied : 0;
}
U16 normal_need(const Player *p)
{
    return p->building[4] ? (U16)((U32)p->people*(100U-p->building[4]*8U)/100U) : p->people;
}
U8 emperor_mask(const World *w)
{
    return w->campaign_years==YEARS && w->year>ELECTION_INTERVAL ? w->first_election.winners : 0;
}
U16 upkeep(const Player *p)
{
    U16 n=p->people/25;
    U8 b;
    for(b=0;b<BUILDINGS;++b) n+=building_upkeep[b]*p->building[b]*p->building[b];
    return n;
}
U16 trade_cost(U16 quantity, U16 price)
{
    U32 gross=(U32)quantity*price;
    return bounded(gross+(gross+19)/20,65535U);
}
U16 trade_return(U16 quantity, U16 price)
{
    U32 gross=(U32)quantity*price;
    return bounded(gross-(gross+19)/20,MONEY_MAX);
}
U16 affordable(U16 budget, U16 price, U16 max)
{
    U16 n=small((U16)((U32)budget*20/(21U*price)),max);
    while(n && trade_cost(n,price)>budget) --n;
    return n;
}
void normalize_order(const World *w, U8 who, register const Order *in, register Order *out)
{
    register const Player *p=&w->player[who];
    U16 budget,limit,n;
    *out=*in;
    if(w->year>w->campaign_years || w->year%3 || !out->tactic || out->tactic>3 || out->target>=PLAYERS || out->target==who) {
        out->tactic=0; out->target=NONE;
    }
    out->tax=small(in->tax,40);
    if(in->ration!=80 && in->ration!=100 && in->ration!=120) out->ration=100;
    budget=p->cash;
    if(out->sell>BUILDINGS || !out->sell || !sale_value(p,out->sell-1)) out->sell=0;
    if(out->sell && (U32)budget+sale_value(p,out->sell-1)>MONEY_MAX) out->sell=0;
    if(out->sell) budget=bounded((U32)budget+sale_value(p,out->sell-1),MONEY_MAX);
    if(out->build>=BUILDINGS || out->sell || !build_cost(p,out->build)) out->build=NO_BUILD;
    if(out->deposit<0) {
        n=small(p->savings,small(MONEY_MAX-budget,LOAN_MAX));
        out->deposit=-(I16)small((U16)(-(I32)out->deposit),n);
        budget-=(I16)out->deposit;
    }
    if(out->loan>0) {
        limit=credit_limit(p);
        n=limit>p->debt ? (U16)(limit-p->debt) : 0;
        out->loan=small((U16)out->loan,small(LOAN_MAX,small(n,MONEY_MAX-budget)));
        budget+=out->loan;
    } else if(out->loan<0) {
        n=bounded(p->debt,MONEY_MAX);
        n=small(n,budget);
        out->loan=-(I16)small((U16)(-(I32)out->loan),small(n,LOAN_MAX));
        budget-=(U16)(-out->loan);
    }
    if(out->deposit>0) {
        out->deposit=small(out->deposit,small(LOAN_MAX,small(budget,MONEY_MAX-p->savings)));
        budget-=out->deposit;
    }
    if(out->grain<0) out->grain=-(I16)small((U16)(-(I32)out->grain),small(p->grain,TRADE_GRAIN_MAX));
    else {
        n=small(out->grain,small(TRADE_GRAIN_MAX,GRAIN_MAX-p->grain));
        out->grain=affordable(budget,w->price[0],n);
        budget-=trade_cost(out->grain,w->price[0]);
    }
    if(out->land<0) {
        limit=occupied_land(p);
        if(out->sell) limit-=building_land[out->sell-1];
        if(limit<MIN_LAND) limit=MIN_LAND;
        n=p->land>limit ? p->land-limit : 0;
        out->land=-(I16)small((U16)(-(I32)out->land),small(n,TRADE_LAND_MAX));
    }
    else {
        n=small(out->land,small(TRADE_LAND_MAX,LAND_MAX-p->land));
        out->land=affordable(budget,w->price[1],n);
    }
}
static void pay(Player *p, U32 amount)
{
    if(p->cash>=amount) p->cash-=amount;
    else {
        p->debt+=amount-p->cash;
        if(p->debt>DEBT_MAX) p->debt=DEBT_MAX;
        p->cash=0;
    }
}
static void begin(register Player *p, register const Order *o, U8 emperor, Report *r)
{
    memset(r,0,sizeof(*r)); r->built=r->sold=NO_BUILD; r->target=r->action_attacker=NONE;
    if(o->sell) {
        r->sold=o->sell-1;
        r->sale_income=small(sale_value(p,r->sold),MONEY_MAX-p->cash);
        p->cash+=r->sale_income; --p->building[r->sold];
    }
    r->loan=o->loan; r->deposit=o->deposit;
    if(o->deposit<0) { p->savings-=(U16)(-o->deposit); p->cash-=(I16)o->deposit; }
    if(o->loan>0) { p->debt+=o->loan; p->cash+=o->loan; }
    else if(o->loan<0) {
        p->cash-=(U16)(-o->loan); p->debt-=(U16)(-o->loan);
    }
    if(o->deposit>0) { p->cash-=o->deposit; p->savings+=o->deposit; }
    r->tax=small((U16)((U32)p->people*o->tax/100),MONEY_MAX-p->cash);
    r->income=small(r->tax+p->building[2]*65,MONEY_MAX-p->cash);
    p->cash+=r->income;
    if(emperor) {
        r->imperial_income=small(180,MONEY_MAX-p->cash);
        p->cash+=r->imperial_income; r->income+=r->imperial_income;
    }
}
static void trade(Player *p, U8 good, I16 amount, U16 price, Report *r)
{
    U16 *stock=good ? &p->land : &p->grain;
    r->traded[good]=amount;
    if(amount>0) { *stock+=amount; p->cash-=trade_cost(amount,price); }
    else if(amount<0) {
        *stock-=(U16)(-amount);
        p->cash=bounded((U32)p->cash+trade_return(-amount,price),MONEY_MAX);
    }
}
static void finish(register Player *p, register const Order *o, U8 weather, U8 event, U8 emperor, U8 imperial_event, register Report *r)
{
    U8 old[BUILDINGS],b,cov;
    U16 area,n,capacity,startpop,basegrain,basegrowth;
    I16 delta,growth;
    U32 harvest;
    memcpy(old,p->building,BUILDINGS);
    startpop=p->people;
    r->weather=weather; r->event=event; r->imperial_event=imperial_event;
    if(o->build<BUILDINGS && p->debt<=credit_limit(p)) {
        n=build_cost(p,o->build);
        if(n && p->cash>=n && farmland(p)>=building_land[o->build]) {
            p->cash-=n; ++p->building[o->build]; r->built=o->build;
        }
    }
    area=small(farmland(p),p->people/3);
    area=small(area,bounded((U32)p->grain*10,LAND_MAX));
    r->seed=(area+9)/10; p->grain-=r->seed;
    harvest=(U32)area*4*weather*(100U+old[1]*15U)/10000UL;
    if(p->happy<40) harvest=harvest*(60U+p->happy)/100U;
    basegrain=bounded((U32)p->grain+harvest,GRAIN_MAX);
    if(event==4) harvest+=harvest/10;
    if(event==5 || event==10) { n=(U16)(harvest/(event==5 ? 5 : 10)); harvest-=n; r->event_grain=-(I16)n; }
    r->harvest=(U16)harvest;
    p->grain=bounded((U32)p->grain+harvest,GRAIN_MAX);
    if(event==4) r->event_grain=(I16)(p->grain-basegrain);
    if(event==1 || event==13 || event==15) {
        n=event==15 ? small(p->people/100,20) : p->people*(event==1 ? 4U-old[3] : 3U-old[3]/2)/100;
        n=small(p->people-MIN_POP,n);
        p->people-=n; r->event_people=-(I16)n;
    }
    if(event==2) { n=small(p->people/10,400); r->cost+=n; pay(p,n); r->event_cash=-(I16)n; }
    if(event==3 || event==8) {
        n=small(event==3 ? 120 : 200,MONEY_MAX-p->cash);
        p->cash+=n; r->income+=n; r->event_cash=n;
    }
    if(event==6) {
        capacity=small(p->land*5U,POP_MAX);
        n=capacity>p->people ? small(60,capacity-p->people) : 0;
        p->people+=n; r->event_people=n;
    }
    if(event==7 || event==9) {
        n=event==9 ? small(p->grain/10,600) : (U16)((U32)p->grain*(10U-old[0]*2U)/100U);
        p->grain-=n; r->loss+=n; r->event_grain=-(I16)n;
    }
    if(event>=9) {
        n=event_cost[event-9]*old[event-9];
        pay(p,n); r->cost+=n; r->event_cash=-(I16)n;
    }
    delta=event==13 ? -2 : (event>=14 ? -4 : 0);
    n=score((I16)p->happy+delta);
    r->event_happy=(I16)n-p->happy; p->happy=(U8)n;
    delta=0;
    if(imperial_event==1) {
        pay(p,300); r->cost+=300; r->imperial_cash=-300;
        n=small(p->grain,150); p->grain-=n; r->loss+=n; r->imperial_grain=-(I16)n;
        n=small(p->people-MIN_POP,p->people/50); p->people-=n; r->imperial_people=-(I16)n;
        delta=-3;
    } else if(imperial_event==3 || imperial_event==5) {
        n=imperial_event==3 ? 150 : 200;
        pay(p,n); r->cost+=n; r->imperial_cash=-(I16)n;
        delta=imperial_event==3 ? -4 : 5;
    } else if(imperial_event==2 || imperial_event==4 || imperial_event==6) {
        n=small(imperial_event==2 ? 250 : (imperial_event==4 ? 120 : 180),MONEY_MAX-p->cash);
        p->cash+=n; r->income+=n; r->imperial_cash=n;
        delta=imperial_event==2 ? 0 : (imperial_event==4 ? 3 : 2);
    }
    n=score((I16)p->happy+delta);
    r->imperial_happy=(I16)n-p->happy; p->happy=(U8)n;
    r->normal_need=old[4] ? (U16)((U32)p->people*(100U-old[4]*8U)/100U) : p->people;
    r->village_food=p->people-r->normal_need;
    r->need=(U16)(((U32)r->normal_need*o->ration+(o->ration==120 ? 99U : 0U))/100);
    r->food=small(p->grain,r->need); p->grain-=r->food;
    cov=(U8)small((U16)((U32)r->food*100/r->normal_need),120);
    r->coverage=cov;
    /* Round the tax penalty down as in the C64 build's arithmetic shift. */
    delta=o->tax>20 ? -(I16)((o->tax-20+1)/2) : (20-o->tax)/5;
    if(cov>=120) delta+=3;
    else if(cov>=100) delta+=1;
    else delta-=(100-cov)/4+1;
    n=p->people/25;
    for(b=0;b<BUILDINGS;++b) n+=building_upkeep[b]*old[b]*old[b];
    r->savings_interest=small(p->savings/20U,MONEY_MAX-p->savings);
    p->savings+=r->savings_interest; r->income+=r->savings_interest;
    r->credit_interest=p->debt ? (p->debt+9UL)/10UL : 0;
    if(emperor) { r->court_cost=120+p->people/25; n+=r->court_cost; }
    r->cost+=(U32)n+r->credit_interest; pay(p,(U32)n+r->credit_interest);
    if(p->debt>credit_limit(p)) delta-=4;
    p->happy=score((I16)p->happy+delta);
    r->church_happy=small(old[6],100U-p->happy);
    p->happy+=r->church_happy;
    if(cov<95) growth=-(I16)((U32)p->people*(100U-cov)/400U+1);
    else if(p->happy<40) growth=-(I16)((U32)p->people*(41U-p->happy)/500U+1);
    else growth=(I16)(p->people*(2U+(p->happy-40U)/20U)/100U);
    if(p->debt>credit_limit(p) && growth>0) growth=0;
    if(growth>0) {
        capacity=small(p->land*5U,POP_MAX);
        if(p->people>=capacity) growth=0;
        else {
            basegrowth=growth;
            if(old[4]) growth=(I16)((U32)p->people*((p->happy/20U)*2U+old[4])/200U);
            growth=small(growth,capacity-p->people);
            r->village_people=growth>basegrowth ? growth-basegrowth : 0;
        }
    }
    delta=(I16)p->people+growth;
    p->people=delta<MIN_POP ? MIN_POP : small(delta,POP_MAX);
    r->population=(I16)p->people-startpop;
    if(old[5]) {
        delta=(I16)((U32)p->people*25/1000)+p->happy/4-(100-(I16)small(cov,100));
        r->palace_points=score(delta+old[5]*5)-score(delta);
    }
    capacity=1000U+old[0]*1200U;
    r->loss+=p->grain>capacity ? p->grain-capacity : 0;
    p->grain=small(p->grain,capacity);
    n=p->grain*(10U-old[0]*3U)/100U;
    p->grain-=n; r->loss+=n;
}
/* Compulsory sales use this year's quoted prices, outside the regular market.
 * Only the excess over the population-based limit is repaid. */
static U16 repay_excess(Player *p, Report *r)
{
    U16 amount,limit=credit_limit(p);
    if(p->debt<=limit) return 0;
    amount=small(p->cash,bounded(p->debt-limit,MONEY_MAX));
    p->cash-=amount; p->debt-=amount; r->repaid+=amount;
    return bounded(p->debt-limit,MONEY_MAX);
}
static U16 liquidation_quantity(U16 need, U16 price, U16 stock)
{
    U16 n=small(bounded(((U32)need*20U+19U*price-1)/(19U*price),65535U),stock);
    while(n<stock && trade_return(n,price)<need) ++n;
    return n;
}
static void liquidate(register Player *p, const U16 prices[2], Report *r)
{
    U16 need,n,value,bestvalue,minimum,*stock;
    U8 b,best,k;
    if(!p->debt) return;
    need=repay_excess(p,r);
    if(!need) return;
    n=small(p->savings,need);
    p->savings-=n; p->cash+=n; r->forced_savings=n;
    need=repay_excess(p,r);
    while(need) {
        best=NONE; bestvalue=0;
        for(b=0;b<BUILDINGS;++b) {
            value=sale_value(p,b);
            if(value>bestvalue) { best=b; bestvalue=value; }
        }
        if(best==NONE) break;
        --p->building[best]; ++r->forced_buildings[best];
        p->cash+=bestvalue; r->forced_income+=bestvalue;
        need=repay_excess(p,r);
    }
    for(k=0;k<2 && need;++k) {
        stock=k ? &p->land : &p->grain;
        minimum=k ? occupied_land(p) : 0;
        if(k && minimum<MIN_LAND) minimum=MIN_LAND;
        while(need && *stock>minimum) {
            n=liquidation_quantity(small(need,59900U),prices[k],*stock-minimum);
            *stock-=n;
            if(k) r->forced_land+=n; else r->forced_grain+=n;
            value=trade_return(n,prices[k]); p->cash+=value; r->forced_income+=value;
            need=repay_excess(p,r);
        }
    }
}
void preview_normalized(const World *w, U8 who, const Order *o, U8 weather, Player *p, Report *r)
{
    *p=w->player[who];
    begin(p,o,(emperor_mask(w)&(1U<<who))!=0,r);
    trade(p,0,o->grain,w->price[0],r);
    trade(p,1,o->land,w->price[1],r);
    finish(p,o,weather,0,(emperor_mask(w)&(1U<<who))!=0,0,r);
    liquidate(p,w->price,r);
}
void preview(const World *w, U8 who, const Order *input, U8 weather, Player *p, Report *r)
{
    Order o;
    normalize_order(w,who,input,&o);
    preview_normalized(w,who,&o,weather,p,r);
}
void allocate(const U16 req[4], U16 total, U8 first, U16 out[4])
{
    U16 sum=0,used=0;
    U8 i,j;
    for(i=0;i<4;++i) sum+=req[i];
    total=small(total,sum);
    for(i=0;i<4;++i) {
        out[i]=sum ? (U16)((U32)req[i]*total/sum) : 0;
        used+=out[i];
    }
    for(i=0;used<total;++i) {
        j=(first+i)%4;
        if(out[j]<req[j]) { ++out[j]; ++used; }
    }
}
static void record(World *w, U8 i, register Report *r)
{
    register Player *p=&w->player[i];
    U8 *h=p->history[(w->year-1)%5],b,t;
    U16 levels=0,sum=0;
    I32 value;
    value=40+(I32)((I32)r->income-r->cost)*100/(p->people+1);
    if(p->debt) {
        if(p->debt<=35791394UL) value-=(I32)p->debt*60/(p->people+1);
        else value-=(I32)(p->debt/(p->people+1))*60+(I32)(p->debt%(p->people+1))*60/(p->people+1);
    }
    h[0]=score(value);
    h[1]=small(r->coverage,100)*7U/10U+small((U16)((U32)p->grain*30/(p->people+1)),30);
    h[2]=score((I16)p->happy-(100-(I16)small(r->coverage,100)));
    for(b=0;b<BUILDINGS;++b) levels+=p->building[b];
    h[3]=p->debt>credit_limit(p) ? 0 : small(levels*100/12,100);
    h[4]=score((I32)p->people*25/1000+p->happy/4-(100-(I16)small(r->coverage,100)))+r->palace_points;
    for(b=0;b<5;++b) sum+=h[b];
    t=p->title;
    while(t<3 && sum>=title_threshold[t]*5U) ++t;
    r->promotion=t>p->title; p->title=t;
}
/* All obligations and refunds precede every hit. No pending order is public
 * until this phase resolves; the same funded stance defends against all rivals. */
static void actions(World *w,const Order o[PLAYERS],Report r[PLAYERS])
{
    U8 i,j,k,t,loss;
    register Player *p;
    register const Order *op;
    register Report *rp,*target;
    if(w->year%3) return;
    for(i=0,p=w->player,op=o,rp=r;i<PLAYERS;++i,++p,++op,++rp) {
        w->last_tactic[i]=0;
        if(!op->tactic) continue;
        rp->tactic=op->tactic; rp->target=op->target;
        if(p->cash<ACTION_FEE) { rp->action_result=4; continue; }
        p->cash-=ACTION_FEE; rp->action_cost=ACTION_FEE;
        w->last_tactic[i]=op->tactic;
    }
    for(j=0;j<PLAYERS;++j) for(k=0;k<PLAYERS-1;++k) {
        /* Rotate among this target's three rivals, not all four seats. */
        i=(j+1+(k+w->year/3-1)%(PLAYERS-1))%PLAYERS;
        t=w->last_tactic[i];
        if(!t || o[i].target!=j) continue;
        rp=&r[i]; target=&r[j];
        rp->action_result=1;
        if(w->last_tactic[j] && w->last_tactic[j]!=t%3+1) continue;
        if(target->action_attacker!=NONE) {
            rp->action_result=3; rp->action_cost=0;
            w->player[i].cash+=ACTION_FEE;
        } else {
            rp->action_result=2; target->action_attacker=i;
        }
    }
    for(j=0,p=w->player,rp=r;j<PLAYERS;++j,++p,++rp) if(rp->action_attacker!=NONE) {
        i=rp->action_attacker;
        loss=(U8)small(ACTION_DAMAGE,p->cash);
        p->cash-=loss; rp->action_loss=loss; r[i].action_damage=loss;
    }
    for(i=0,rp=r;i<PLAYERS;++i,++rp) rp->cost+=rp->action_cost+rp->action_loss;
    random_next(&w->action_seed);
}
void settle_year(Game *g, const Order input[4], Report reports[4])
{
    static Order o[4];
    static U16 buys[4],sells[4],bfill[4],sfill[4];
    U16 bs,ss,oldprice,prices[2];
    U32 roll;
    U8 i,k,weather,event,imperial_event,event_year=0,mask;
    World *w=&g->world;
    if(w->year>w->campaign_years) return;
    memcpy(prices,w->price,sizeof(prices));
    mask=emperor_mask(w);
    /* Normalize all orders BEFORE modifying any public state. */
    for(i=0;i<4;++i) normalize_order(w,i,&input[i],&o[i]);
    for(i=0;i<4;++i) begin(&w->player[i],&o[i],(mask&(1U<<i))!=0,&reports[i]);
    for(k=0;k<2;++k) {
        bs=ss=0;
        for(i=0;i<4;++i) {
            I16 q=k ? o[i].land : o[i].grain;
            buys[i]=q>0 ? q : 0; sells[i]=q<0 ? -q : 0;
            bs+=buys[i]; ss+=sells[i];
        }
        allocate(buys,small(bs,ss+w->supply[k]),(w->year-1)%4,bfill);
        allocate(sells,small(ss,bs+w->demand[k]),(w->year-1)%4,sfill);
        oldprice=w->price[k];
        for(i=0;i<4;++i) trade(&w->player[i],k,(I16)bfill[i]-(I16)sfill[i],oldprice,&reports[i]);
        if(bs>ss+w->supply[k]/4 && oldprice<(k ? 40 : 6)) ++w->price[k];
        else if(ss>bs+w->demand[k]/4 && oldprice>(k ? 10 : 1)) --w->price[k];
    }
    if(w->year-w->last_event_year>=3) event_year=1;
    else if(w->year-w->last_event_year==2) event_year=random_next(&g->rng)%4!=0;
    if(event_year) w->last_event_year=w->year;
    weather=weather_table[(U8)(random_next(&g->rng)%10)];
    for(i=0;i<4;++i) {
        event=0;
        if(event_year) {
            roll=random_next(&g->rng); event=1+(U8)(roll%15);
            /* New buildings become eligible next year; sold levels no longer count.
             * One draw only, with a quiet fallback to an ordinary event. */
            if(event>8 && (((roll>>8)%3)>=w->player[i].building[event-9] ||
               (event==14 && w->player[i].happy>=55) ||
               (event==12 && w->player[i].people<1000))) event=1+(U8)((roll>>16)%8);
        }
        imperial_event=event_year && (mask&(1U<<i)) ? 1+(U8)(random_next(&g->rng)%6) : 0;
        finish(&w->player[i],&o[i],weather,event,(mask&(1U<<i))!=0,imperial_event,&reports[i]);
        liquidate(&w->player[i],prices,&reports[i]);
    }
    actions(w,o,reports);
    for(i=0;i<4;++i) record(w,i,&reports[i]);
    ++w->year;
    if(w->year==ELECTION_INTERVAL+1 && w->campaign_years==YEARS) {
        elect(w,&w->first_election);
        for(i=0;i<PLAYERS;++i) w->first_totals[i]=total_rating(w,i);
    }
    refresh_market(g);
}
U8 rating(const World *w, U8 who, U8 elector)
{
    U8 n=small(w->year-1,5),i;
    U16 sum=0;
    if(!n) return 0;
    for(i=0;i<n;++i) sum+=w->player[who].history[i][elector];
    return sum/n;
}
U16 total_rating(const World *w, U8 who)
{
    U16 sum=0;
    U8 k;
    for(k=0;k<5;++k) sum+=rating(w,who,k);
    return sum;
}
static U8 ballot(const World *w, U8 k, U8 mask)
{
    U8 i,best=NONE,bscore=0,tied=0,s;
    U16 total,btotal=0;
    for(i=0;i<4;++i) if(mask&(1U<<i)) {
        s=rating(w,i,k); total=total_rating(w,i);
        if(best==NONE || s>bscore || (s==bscore && total>btotal)) {
            best=i; bscore=s; btotal=total; tied=0;
        } else if(s==bscore && total==btotal) tied=1;
    }
    return tied ? NONE : best;
}
void elect(const World *w, Election *e)
{
    U8 i,k,better,bestvotes=0;
    U16 totals[4],besttotal=0;
    memset(e,0,sizeof(*e));
    for(i=0;i<4;++i) totals[i]=total_rating(w,i);
    for(k=0;k<5;++k) {
        i=ballot(w,k,15); e->first[k]=e->final[k]=i;
        if(i!=NONE) ++e->votes[i];
    }
    for(i=0;i<4;++i) if(e->votes[i]>=3) { e->winners=1U<<i; e->candidates=15; return; }
    e->runoff=1;
    /* Include ties at the second qualifying rank; never choose by seat. */
    for(i=0;i<4;++i) {
        better=0;
        for(k=0;k<4;++k) if(e->votes[k]>e->votes[i] || (e->votes[k]==e->votes[i] && totals[k]>totals[i])) ++better;
        if(better<2) e->candidates|=1U<<i;
    }
    memset(e->votes,0,4);
    for(k=0;k<5;++k) {
        i=ballot(w,k,e->candidates); e->final[k]=i;
        if(i!=NONE) ++e->votes[i];
    }
    for(i=0;i<4;++i) if(e->candidates&(1U<<i)) {
        if(e->votes[i]>bestvotes || (e->votes[i]==bestvotes && totals[i]>besttotal)) {
            bestvotes=e->votes[i]; besttotal=totals[i]; e->winners=1U<<i;
        } else if(e->votes[i]==bestvotes && totals[i]==besttotal) e->winners|=1U<<i;
    }
}
U8 valid_game(const Game *g)
{
    U8 i,b,k,j;
    register const World *w=&g->world;
    register const Player *p;
    if(!g->rng || !w->action_seed || (w->campaign_years!=30 && w->campaign_years!=60) ||
       w->year<1 || w->year>w->campaign_years+1 || w->last_event_year>=w->year ||
       w->price[0]<1 || w->price[0]>6 || w->price[1]<10 || w->price[1]>40) return 0;
    if(w->campaign_years==YEARS && w->year>ELECTION_INTERVAL) {
        const Election *e=&w->first_election;
        U8 count[PLAYERS]={0,0,0,0};
        if(!e->winners || e->winners>15 || !e->candidates || e->candidates>15 || e->runoff>1 ||
           (e->winners&e->candidates)!=e->winners) return 0;
        for(k=0;k<ELECTORS;++k) {
            if((e->first[k]>=PLAYERS && e->first[k]!=NONE) || (e->final[k]>=PLAYERS && e->final[k]!=NONE)) return 0;
            if(e->final[k]!=NONE) {
                if(!(e->candidates&(1U<<e->final[k]))) return 0;
                ++count[e->final[k]];
            }
        }
        for(i=0;i<PLAYERS;++i) if(e->votes[i]!=count[i] || w->first_totals[i]>500) return 0;
    } else {
        const U8 *bytes=(const U8 *)&w->first_election;
        for(i=0;i<sizeof(Election);++i) if(bytes[i]) return 0;
        for(i=0;i<PLAYERS;++i) if(w->first_totals[i]) return 0;
    }
    for(k=0;k<2;++k) {
        if(w->supply[k]<(k ? 30 : 600) || w->supply[k]>(k ? 90 : 1800) ||
           w->demand[k]<(k ? 30 : 600) || w->demand[k]>(k ? 90 : 1800)) return 0;
    }
    for(i=0;i<4;++i) {
        if(w->last_tactic[i]>3) return 0;
        p=&w->player[i];
        if(p->people<MIN_POP || p->people>POP_MAX || p->land<MIN_LAND || p->land>LAND_MAX || p->grain>GRAIN_MAX || p->cash>MONEY_MAX || p->debt>DEBT_MAX || p->savings>MONEY_MAX || p->happy>100 || p->title>3 || p->human>1 || p->persona>2) return 0;
        for(b=0;b<BUILDINGS;++b) if(p->building[b]>3) return 0;
        for(j=0;j<5;++j) for(k=0;k<5;++k) if(p->history[j][k]>100) return 0;
    }
    return 1;
}
