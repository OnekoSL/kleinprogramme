#include "game.h"
#include <string.h>

/* Central balance parameters. Integer rounding is always downward unless
 * explicitly stated (fees, seed, interest). All players use these values. */
const U16 building_base[4] = {180, 220, 260, 180};
const U8 building_upkeep[4] = {3, 5, 6, 4};
const U8 building_land[4] = {10, 20, 15, 10};
const U8 title_threshold[3] = {45, 60, 75};
const U8 weather_table[10] = {70,85,85,100,100,100,100,115,115,130};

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
    memset(o,0,sizeof(*o)); o->tax=20; o->ration=100; o->build=NO_BUILD;
}
U16 credit_limit(const Player *p) { return p->people * 2U / 5U; }
U16 build_cost(const Player *p, U8 b)
{
    U16 level;
    if (b>=4 || p->building[b]>=3) return 0;
    level=p->building[b]+1;
    return building_base[b]*level*level;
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
U8 emperor_mask(const World *w)
{
    return w->campaign_years==YEARS && w->year>ELECTION_INTERVAL ? w->first_election.winners : 0;
}
U16 upkeep(const Player *p)
{
    U16 n=p->people/25;
    U8 b;
    for(b=0;b<4;++b) n+=building_upkeep[b]*p->building[b]*p->building[b];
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
void normalize_order(const World *w, U8 who, const Order *in, Order *out)
{
    const Player *p=&w->player[who];
    U16 budget,limit,n;
    *out=*in;
    out->tax=small(in->tax,40);
    if(in->ration!=80 && in->ration!=100 && in->ration!=120) out->ration=100;
    if(out->build>=4 || p->arrears || !build_cost(p,out->build)) out->build=NO_BUILD;
    budget=p->cash;
    if(out->loan>0) {
        limit=credit_limit(p);
        n=limit>p->debt ? limit-p->debt : 0;
        out->loan=small((U16)out->loan,small(n,MONEY_MAX-budget));
        budget+=out->loan;
    } else if(out->loan<0) {
        n=bounded((U32)p->debt+p->arrears,MONEY_MAX);
        n=small(n,budget);
        out->loan=-(I16)small((U16)(-(I32)out->loan),small(n,LOAN_MAX));
        budget-=(U16)(-out->loan);
    }
    if(out->grain<0) out->grain=-(I16)small((U16)(-(I32)out->grain),small(p->grain,TRADE_GRAIN_MAX));
    else {
        n=small(out->grain,small(TRADE_GRAIN_MAX,GRAIN_MAX-p->grain));
        out->grain=affordable(budget,w->price[0],n);
        budget-=trade_cost(out->grain,w->price[0]);
    }
    if(out->land<0) {
        limit=occupied_land(p);
        if(limit<MIN_LAND) limit=MIN_LAND;
        n=p->land>limit ? p->land-limit : 0;
        out->land=-(I16)small((U16)(-(I32)out->land),small(n,TRADE_LAND_MAX));
    }
    else {
        n=small(out->land,small(TRADE_LAND_MAX,LAND_MAX-p->land));
        out->land=affordable(budget,w->price[1],n);
    }
}
static void pay(Player *p, U16 amount)
{
    if(p->cash>=amount) p->cash-=amount;
    else { p->arrears=bounded((U32)p->arrears+amount-p->cash,MONEY_MAX); p->cash=0; }
}
static void begin(Player *p, const Order *o, U8 emperor, Report *r)
{
    U16 amount;
    memset(r,0,sizeof(*r)); r->built=NO_BUILD;
    if(o->loan>0) { p->debt+=o->loan; p->cash+=o->loan; }
    else if(o->loan<0) {
        amount=-o->loan; p->cash-=amount;
        if(amount>p->arrears) { amount-=p->arrears; p->arrears=0; p->debt-=amount; }
        else p->arrears-=amount;
    }
    r->tax=(U16)((U32)p->people*o->tax/100);
    r->income=r->tax+p->building[2]*65;
    p->cash=bounded((U32)p->cash+r->income,MONEY_MAX);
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
static void finish(Player *p, const Order *o, U8 weather, U8 event, U8 emperor, U8 imperial_event, Report *r)
{
    U8 old[4],b,cov;
    U16 area,n,capacity,startpop,basegrain;
    I16 delta,growth;
    U32 harvest;
    memcpy(old,p->building,4);
    startpop=p->people;
    r->weather=weather; r->event=event; r->imperial_event=imperial_event;
    if(o->build<4 && !p->arrears) {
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
    if(event==5) { n=(U16)(harvest/5); harvest-=n; r->event_grain=-(I16)n; }
    r->harvest=(U16)harvest;
    p->grain=bounded((U32)p->grain+harvest,GRAIN_MAX);
    if(event==4) r->event_grain=(I16)(p->grain-basegrain);
    if(event==1) {
        n=small(p->people-MIN_POP,p->people*(4U-old[3])/100);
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
    if(event==7) {
        n=(U16)((U32)p->grain*(10U-old[0]*2U)/100U);
        p->grain-=n; r->loss+=n; r->event_grain=-(I16)n;
    }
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
    r->need=(U16)((U32)p->people*o->ration/100);
    r->food=small(p->grain,r->need); p->grain-=r->food;
    cov=(U8)small((U16)((U32)r->food*100/p->people),120);
    r->coverage=cov;
    /* Round the tax penalty down as in the C64 build's arithmetic shift. */
    delta=o->tax>20 ? -(I16)((o->tax-20+1)/2) : (20-o->tax)/5;
    if(cov>=120) delta+=3;
    else if(cov>=100) delta+=1;
    else delta-=(100-cov)/4+1;
    n=p->people/25;
    for(b=0;b<4;++b) n+=building_upkeep[b]*old[b]*old[b];
    n+=(p->debt+9U)/10U;
    if(emperor) { r->court_cost=120+p->people/25; n+=r->court_cost; }
    r->cost+=n; pay(p,n);
    if(p->arrears) delta-=4;
    p->happy=score((I16)p->happy+delta);
    if(cov<95) growth=-(I16)((U32)p->people*(100U-cov)/400U+1);
    else if(p->happy<40) growth=-(I16)((U32)p->people*(41U-p->happy)/500U+1);
    else growth=(I16)(p->people*(2U+(p->happy-40U)/20U)/100U);
    if(p->arrears && growth>0) growth=0;
    if(growth>0) {
        capacity=small(p->land*5U,POP_MAX);
        if(p->people>=capacity) growth=0;
        else growth=small(growth,capacity-p->people);
    }
    delta=(I16)p->people+growth;
    p->people=delta<MIN_POP ? MIN_POP : small(delta,POP_MAX);
    r->population=(I16)p->people-startpop;
    capacity=1000U+old[0]*1200U;
    r->loss+=p->grain>capacity ? p->grain-capacity : 0;
    p->grain=small(p->grain,capacity);
    n=p->grain*(10U-old[0]*3U)/100U;
    p->grain-=n; r->loss+=n;
}
void preview(const World *w, U8 who, const Order *input, U8 weather, Player *p, Report *r)
{
    Order o;
    normalize_order(w,who,input,&o);
    *p=w->player[who];
    begin(p,&o,(emperor_mask(w)&(1U<<who))!=0,r);
    trade(p,0,o.grain,w->price[0],r);
    trade(p,1,o.land,w->price[1],r);
    finish(p,&o,weather,0,(emperor_mask(w)&(1U<<who))!=0,0,r);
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
static void record(World *w, U8 i, Report *r)
{
    Player *p=&w->player[i];
    U8 *h=p->history[(w->year-1)%5],b,t;
    U16 levels=0,sum=0;
    I32 value;
    value=40+(I32)((I32)r->income-r->cost)*100/(p->people+1);
    value-=(I32)p->debt*60/(p->people+1);
    value-=(I32)p->arrears*100/(p->people+1);
    h[0]=score(value);
    h[1]=small(r->coverage,100)*7U/10U+small((U16)((U32)p->grain*30/(p->people+1)),30);
    h[2]=score((I16)p->happy-(100-(I16)small(r->coverage,100)));
    for(b=0;b<4;++b) levels+=p->building[b];
    h[3]=p->arrears ? 0 : levels*100/12;
    h[4]=score((I32)p->people*25/1000+p->happy/4-(100-(I16)small(r->coverage,100)));
    for(b=0;b<5;++b) sum+=h[b];
    t=p->title;
    while(t<3 && sum>=title_threshold[t]*5U) ++t;
    r->promotion=t>p->title; p->title=t;
}
void settle_year(Game *g, const Order input[4], Report reports[4])
{
    static Order o[4];
    static U16 buys[4],sells[4],bfill[4],sfill[4];
    U16 bs,ss,oldprice;
    U8 i,k,weather,event,imperial_event,event_year=0,mask;
    World *w=&g->world;
    if(w->year>w->campaign_years) return;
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
        event=event_year ? 1+(U8)(random_next(&g->rng)%8) : 0;
        imperial_event=event_year && (mask&(1U<<i)) ? 1+(U8)(random_next(&g->rng)%6) : 0;
        finish(&w->player[i],&o[i],weather,event,(mask&(1U<<i))!=0,imperial_event,&reports[i]);
        record(w,i,&reports[i]);
    }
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
    const World *w=&g->world;
    const Player *p;
    if(!g->rng || (w->campaign_years!=30 && w->campaign_years!=60) ||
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
        p=&w->player[i];
        if(p->people<MIN_POP || p->people>POP_MAX || p->land<MIN_LAND || p->land>LAND_MAX || p->grain>GRAIN_MAX || p->cash>MONEY_MAX || p->debt>MONEY_MAX || p->arrears>MONEY_MAX || p->happy>100 || p->title>3 || p->human>1 || p->persona>2) return 0;
        for(b=0;b<4;++b) if(p->building[b]>3) return 0;
        for(j=0;j<5;++j) for(k=0;k<5;++k) if(p->history[j][k]>100) return 0;
    }
    return 1;
}
