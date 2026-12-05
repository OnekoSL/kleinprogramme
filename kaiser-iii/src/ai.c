#include "game.h"
#include "scratch.h"

/* Value productive land at normal weather, without peeking at future rolls. */
static U16 yield(const Player *p,U16 area)
{
    U32 n=(U32)area*4*(100U+p->building[1]*15U)/100U;
    if(p->happy<40) n=n*(60U+p->happy)/100U;
    return (U16)n;
}
void ai_order(register const World *w,U8 who,register Order *out)
{
#ifdef __C64__
#define next kaiser_scratch.thinking.next
#define report kaiser_scratch.thinking.report
#else
    static Player next;
    static Report report;
#endif
    register const Player *p=&w->player[who];
    Order o;
    U16 free,area,normal,need,expected,budget,reserve,cost,loss,levels=0,land,seed,leader=0;
    U8 b,years,target=45,election,rival=NONE,i;
    I32 annual,value,best=0;
    U32 mix;
    order_default(&o);
    o.tax=22+p->building[6]*2;
    if(p->happy<target) o.tax-=8;
    else if(p->happy>target+10) o.tax+=4;
    normal=normal_need(p); free=farmland(p); area=small(free,p->people/3);
    expected=(U16)((U32)yield(p,area)*70/100);
    o.ration=p->happy<target && (U32)p->grain+expected>normal*2U ? 120 : 100;
    seed=(area+9)/10;
    need=(U16)(((U32)normal*o.ration+(o.ration==120 ? 99U : 0U))/100)+seed;
    reserve=normal/4;
    if(p->savings && p->cash<2000) o.deposit=-(I16)small(p->savings,2000-p->cash);
    budget=p->cash-o.deposit;
    if(p->debt && budget>600) { o.loan=-(I16)small(bounded(p->debt,LOAN_MAX),budget-600); budget+=o.loan; }
    cost=(U32)p->grain+expected<need+reserve ? bounded((U32)need+reserve-p->grain-expected,TRADE_GRAIN_MAX) : 0;
    if(p->grain<seed && cost<seed-p->grain) cost=seed-p->grain;
    if(cost) {
        if(trade_cost(cost,w->price[0])>budget && ((U32)p->grain+expected<need || p->grain<seed)) {
            o.loan=credit_limit(p)>p->debt ? (U16)(credit_limit(p)-p->debt) : 0;
            budget=p->cash+o.loan-o.deposit;
        }
        o.grain=affordable(budget,w->price[0],cost);
    } else if((U32)p->grain+expected>need+reserve+300) {
        o.grain=-(I16)small(p->grain/2,(U16)(p->grain+expected-need-reserve-200));
    }
    normalize_order(w,who,&o,out);
    preview_normalized(w,who,out,70,&next,&report);
    /* Keep a year's upkeep and a shock buffer. Debt and poor coverage take
     * priority over expansion. Market fills remain uncertain in this forecast. */
    reserve=upkeep(p)+200U;
    budget=next.cash>reserve ? next.cash-reserve : 0;
    if(next.debt || report.coverage<100) return;
    years=(U8)small(w->campaign_years-w->year,8);
    election=(w->year<=30 ? 30 : w->campaign_years)-w->year;
    for(b=0;b<BUILDINGS;++b) levels+=p->building[b];
    /* Land competes with every building on the same cash-return scale. */
    land=free<p->people/3+50 ? affordable(budget,w->price[1],30) : 0;
    if(land) {
        value=(I32)yield(p,small(land,p->people/3>area ? p->people/3-area : 0))*w->price[0]*years-trade_cost(land,w->price[1]);
        if(value>best) { best=value; out->land=land; }
    }
    for(b=0;b<BUILDINGS;++b) {
        cost=build_cost(p,b);
        if(!cost || cost>budget || free<building_land[b]) continue;
        loss=yield(p,area)-yield(p,small(free-building_land[b],p->people/3));
        if((loss*7U+9U)/10U>next.grain) continue;
        annual=-(I32)loss*w->price[0]-(I32)building_upkeep[b]*(2U*p->building[b]+1U);
        switch(b) {
        case 0: annual+=(I32)small(report.loss,1200)*w->price[0]/2; break;
        case 1: annual+=(I32)area*3*w->price[0]/5; break;
        case 2: annual+=65; break;
        case 3: annual+=p->people/100; break;
        case 4:
            /* Births need food as well: require spare production after losing
             * the building land, including another 10% population buffer. */
            if((U32)(yield(p,area)-loss)*70/100<normal+normal/10) continue;
            annual+=(I32)p->people*w->price[0]*2/25; break;
        case 5: if(election>5) continue; break;
        default: annual+=p->happy<95 ? p->people/50 : 0; break;
        }
        value=annual*years-cost;
        if(levels<12) value+=800;
        if(b==5) {
            need=bounded((U32)p->people*25/1000+p->happy/4+p->building[5]*5,100);
            if(need<100) value+=(I32)small(100-need,5)*40*small(election,5);
        }
        if(b==6 && p->happy<95) value+=(95-p->happy)*8;
        /* Modest preferences, with the same solvency/food gates for all. */
        if((p->persona==0 && b==0) || (p->persona==1 && b==2) || (p->persona==2 && (b==3 || b==6))) value+=b==0 ? 1 : 5;
        if(value>best) { best=value; out->build=b; out->land=0; }
    }
    /* Bank orders execute before trade: never deposit money reserved for food. */
    cost=out->grain>0 ? trade_cost(out->grain,w->price[0]) : 0;
    if(out->build==NO_BUILD && !out->land && !p->debt && p->cash>cost+2500U) out->deposit=small(p->cash-cost-2000U,LOAN_MAX);
    normalize_order(w,who,out,&o); *out=o;
    if(w->year%3) return;
    /* Spend only the surplus after food, building and bank plans. Public
     * previous choices inform a mixed counter policy, never pending orders. */
    preview_normalized(w,who,out,70,&next,&report);
    if(next.debt || report.coverage<100 || next.cash<upkeep(&next)+300U+ACTION_FEE) return;
    mix=(U16)(w->year*251U+who*997U+p->cash*3U+p->grain+p->people*7U);
    mix^=w->action_seed;
    random_next(&mix);
    best=-1;
    for(b=0;b<PLAYERS;++b) {
        i=(b+(U8)(mix>>8))%PLAYERS;
        if(i==who) continue;
        /* Public rough liquidity after ordinary income/upkeep. Low starting
         * cash alone must not make a wealthy rival untargetable. */
        value=(I32)w->player[i].cash+w->player[i].people/5+w->player[i].building[2]*65U-upkeep(&w->player[i]);
        if(value<ACTION_DAMAGE) continue;
        cost=total_rating(w,i); if(cost>leader) leader=cost;
        value=(I32)cost*16+small((U16)value,2000)/10;
        if(value>best) { best=value; rival=i; }
    }
    if(rival==NONE) return;
    /* A mixed choice keeps conserving cash viable. Act more often when the
     * rival previously passed, or when our own lead calls for protection. */
    if((mix>>24)%4>=(!w->last_tactic[rival] || total_rating(w,who)>=leader ? 3U : 2U)) return;
    out->target=rival;
    out->tactic=w->last_tactic[rival] && ((mix>>8)%3) ? (w->last_tactic[rival]+1)%3+1 : 1+(U8)((mix>>16)%3);
}
