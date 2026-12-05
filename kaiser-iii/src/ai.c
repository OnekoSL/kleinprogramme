#include "game.h"
#include <string.h>

static U16 building_utility(const Player *p, U8 b)
{
    switch(b) {
    case 0: return p->grain/10;
    case 1: return p->people/4;
    case 2: return p->persona==1 ? 170 : 80;
    case 3: return p->persona==2 ? 170 : 70;
    case 4: return p->people/5;
    case 5: return p->persona==1 ? 180 : 90;
    default: return (100U-p->happy)*3U+(p->persona==2 ? 100 : 40);
    }
}
/* Small fixed candidate set; no access to Game or its random generator. */
void ai_order(const World *w, U8 who, Order *out)
{
    static Player avg,bad;
    static Report ar,br;
    Order base,o,norm;
    const Player *p=&w->player[who];
    U16 reserve,area,expected,need,budget,cost,priority[3],normal,free_area;
    U8 b,j,k,selected[3],count=0,persona=p->persona;
    I32 val,best=-2147483647L;
    order_default(&base);
    base.tax=persona==1 ? 25 : 20;
    if(p->happy<45) base.tax=10;
    if(p->cash<100 && p->happy>65) base.tax=30;
    normal=normal_need(p);
    base.ration=persona==2 && p->grain>normal ? 120 : 100;
    if(p->cash<1000 && p->savings) base.deposit=-(I16)small(p->savings,1000-p->cash);
    if(p->debt) {
        need=small(p->cash/3,LOAN_MAX);
        base.loan=-(I16)need;
    }
    free_area=farmland(p);
    area=small(free_area,p->people/3);
    expected=(U16)((U32)area*4*(100U+p->building[1]*15U)*70/10000UL);
    need=(U16)((U32)normal*base.ration/100)+(area+9)/10;
    reserve=normal/(persona==0 ? 2 : 3);
    budget=p->cash;
    if(base.deposit<0) budget-=(I16)base.deposit;
    if(base.loan<0) budget-=small(-base.loan,budget);
    if((U32)p->grain+expected<need+reserve) {
        cost=bounded((U32)need+reserve-p->grain-expected,TRADE_GRAIN_MAX);
        if(trade_cost(cost,w->price[0])>budget && p->grain+expected<need) {
            base.loan=credit_limit(p)>p->debt ? (U16)(credit_limit(p)-p->debt) : 0;
            budget=bounded((U32)p->cash+base.loan-base.deposit,MONEY_MAX);
        }
        base.grain=affordable(budget,w->price[0],cost);
        budget-=trade_cost(base.grain,w->price[0]);
    } else if((U32)p->grain+expected>need+reserve+300) {
        base.grain=-(I16)small(p->grain/2,(U16)(p->grain+expected-need-reserve-200));
    }
    /* Rank affordable buildings cheaply; at most three get full forecasts.
     * The bounded set keeps seven building choices responsive on a C64. */
    for(b=0;b<BUILDINGS;++b) {
        cost=build_cost(p,b);
        if(!cost || p->debt>credit_limit(p) || cost+150U>budget || free_area<building_land[b]) continue;
        need=building_utility(p,b)+600U-cost/10U;
        for(j=0;j<count && priority[j]>=need;++j) {}
        if(j>=3) continue;
        if(count<3) ++count;
        for(k=count-1;k>j;--k) { selected[k]=selected[k-1]; priority[k]=priority[k-1]; }
        selected[j]=b; priority[j]=need;
    }
    /* Candidate 0: keep money, 1..count: shortlisted building, last: land. */
    for(b=0;b<count+2;++b) {
        o=base;
        if(b==0 && !p->debt && budget>2000) o.deposit=small(budget-1500,LOAN_MAX);
        if(b>=1 && b<=count) o.build=selected[b-1];
        if(b==count+1) {
            if(free_area>=p->people/3+50 || budget<300) continue;
            o.land=affordable(budget-150,w->price[1],30);
        }
        normalize_order(w,who,&o,&norm);
        preview_normalized(w,who,&norm,100,&avg,&ar);
        preview_normalized(w,who,&norm,70,&bad,&br);
        val=(I32)avg.happy*(persona==2 ? 12 : 7);
        val+=(I32)avg.people*(persona==2 ? 2 : 1);
        val+=bounded((U32)avg.cash+avg.savings,2500)/(persona==0 ? 6 : 10);
        val+=small(avg.grain,avg.people)/(persona==0 ? 5 : 9);
        val-=(I32)(100-small(br.coverage,100))*70;
        val-=(I32)avg.debt;
        if(avg.debt>credit_limit(&avg)) val-=(I32)(avg.debt-credit_limit(&avg))*4;
        if(norm.build<BUILDINGS && ar.built==norm.build) {
            /* Capital utility falls as the election approaches. */
            cost=((w->year<=ELECTION_INTERVAL ? ELECTION_INTERVAL : w->campaign_years)+2-w->year)*6;
            if(norm.build==0) cost+=ar.loss/2;
            if(norm.build==1) cost+=p->people/4;
            if(norm.build==2) cost+=persona==1 ? 170 : 80;
            if(norm.build==3) cost+=persona==2 ? 170 : 70;
            if(norm.build>=4) cost+=building_utility(p,norm.build);
            val+=cost;
        }
        if(norm.land>0) val+=norm.land*8;
        /* Public-state tie break, independent of hidden events. */
        if(val>best || (val==best && (w->year+who+b)%3==0)) { best=val; *out=norm; }
    }
}
