#include "game.h"
#include <string.h>

/* Small fixed candidate set; no access to Game or its random generator. */
void ai_order(const World *w, U8 who, Order *out)
{
    static Player avg,bad;
    static Report ar,br;
    Order base,o,norm;
    const Player *p=&w->player[who];
    U16 reserve,area,expected,need,budget,cost;
    U8 b,persona=p->persona;
    I32 val,best=-2147483647L;
    order_default(&base);
    base.tax=persona==1 ? 25 : 20;
    if(p->happy<45) base.tax=10;
    if(p->cash<100 && p->happy>65) base.tax=30;
    base.ration=persona==2 && p->grain>p->people ? 120 : 100;
    if(p->cash<1000 && p->savings) base.deposit=-(I16)small(p->savings,1000-p->cash);
    if(p->debt) {
        need=small(p->cash/3,LOAN_MAX);
        base.loan=-(I16)need;
    }
    area=small(farmland(p),p->people/3);
    expected=(U16)((U32)area*4*(100U+p->building[1]*15U)*70/10000UL);
    need=(U16)((U32)p->people*base.ration/100)+(area+9)/10;
    reserve=p->people/(persona==0 ? 2 : 3);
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
    /* Candidate 0: keep money, candidates 1..4: one building, 5: land. */
    for(b=0;b<6;++b) {
        o=base;
        if(b==0 && !p->debt && budget>2000) o.deposit=small(budget-1500,LOAN_MAX);
        if(b>=1 && b<=4) {
            cost=build_cost(p,b-1);
            if(!cost || p->debt>credit_limit(p) || cost+150U>budget) continue;
            o.build=b-1;
        }
        if(b==5) {
            if(farmland(p)>=p->people/3+50 || budget<300) continue;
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
        if(norm.build<4 && ar.built==norm.build) {
            /* Capital utility falls as the election approaches. */
            cost=((w->year<=ELECTION_INTERVAL ? ELECTION_INTERVAL : w->campaign_years)+2-w->year)*6;
            if(norm.build==0) cost+=ar.loss/2;
            if(norm.build==1) cost+=p->people/4;
            if(norm.build==2) cost+=persona==1 ? 170 : 80;
            if(norm.build==3) cost+=persona==2 ? 170 : 70;
            val+=cost;
        }
        if(norm.land>0) val+=norm.land*8;
        /* Public-state tie break, independent of hidden events. */
        if(val>best || (val==best && (w->year+who+b)%3==0)) { best=val; *out=norm; }
    }
}
