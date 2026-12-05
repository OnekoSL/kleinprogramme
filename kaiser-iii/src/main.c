#include "game.h"
#include "save.h"
#include <conio.h>
#include <cbm.h>
#include <stdio.h>
#include <string.h>
#include <stdlib.h>
#include <time.h>

static Game game;
static Order orders[4],draft,normalized;
static Report reports[4],forecast;
static Player projected;
static Election election;
static U8 active,who;
static const char *names[4]={"ADLERFELS","LINDENAU","FALKENMARK","ROSENHEIM"};
static const char *titles[4]={"FREIHERR","GRAF","FUERST","HERZOG"};
static const char *buildings[BUILDINGS]={"KORNSPEICHER","MUEHLE","MARKTHALLE","HOSPITAL","DORF","PALAST","KIRCHE"};
static const char *effects[BUILDINGS]={"+1200 LAGER, WENIGER VERDERB","+15% ERTRAG BEI NORMALER ERNTE","+65 TALER JAHRESEINKOMMEN","GERINGERE KRANKHEITSVERLUSTE","-5% KORN, +1%-PUNKT WACHSTUM","+5 REICHSPUNKTE, HOHER UNTERHALT","+1 ZUFRIEDENHEIT PRO JAHR"};
static const char *electors[5]={"SCHATZMEISTER","LANDESHUETER","BUERGERVERTRETER","BAUMEISTER","REICHSVERWALTER"};
static const char *events[9]={"RUHIGES JAHR","KRANKHEIT","UNWETTERSCHAEDEN","HANDELSCHANCE","REICHE ERNTE","DUERRE","ZUWANDERUNG","VORRATSSCHAEDLINGE","SCHATZFUND"};
static const char *imperial_events[7]={"KEIN BESONDERES HOFERREIGNIS","GRENZKRIEG","REICHSTRIBUT","HOFINTRIGE","REICHSTAG","KAISERHOCHZEIT","FRIEDENSVERTRAG"};
static const char *errors[8]={"SPIELSTAND GESICHERT","KEIN SPIELSTAND VORHANDEN","SPIELSTAND BESCHAEDIGT","SCHREIB-/LESEFEHLER","DISKETTE VOLL","DISKETTE SCHREIBGESCHUETZT","LAUFWERK 8 NICHT BEREIT","ANDERE SPIELSTAND-VERSION"};

static void line(U8 y)
{
    textcolor(COLOR_BLUE); gotoxy(1,y); chline(38); textcolor(COLOR_WHITE);
}
static void text(U8 x,U8 y,const char *s) { gotoxy(x,y); cputs(s); }
static void footer(const char *s)
{
    line(22); textcolor(COLOR_CYAN); text(2,23,s); textcolor(COLOR_WHITE);
}
static void year_header(U8 year)
{
    textcolor(COLOR_GRAY2); gotoxy(24,0);
    cprintf("JAHR %2u / %u",year,game.world.campaign_years);
    textcolor(COLOR_WHITE);
}
static void screen(const char *title)
{
    clrscr(); textcolor(COLOR_YELLOW); text(2,0,"KAISER III");
    textcolor(COLOR_CYAN); text(2,2,title); line(3);
    textcolor(COLOR_GRAY2); gotoxy(24,0);
    if(active) year_header((U8)small(game.world.year,game.world.campaign_years)); else cputs("C64 EDITION");
    textcolor(COLOR_WHITE);
}
static U8 key(void)
{
    U8 c=cgetc();
    if(c>='a' && c<='z') c-=('a'-'A');
    return c;
}
static void pause_page(void) { footer("RETURN: WEITER"); while(key()!=CH_ENTER) {} }
static void message(const char *s) { screen("MELDUNG"); text(2,9,s); pause_page(); }
static U8 yes(const char *s)
{
    U8 c;
    screen("BITTE BESTAETIGEN"); text(2,8,s); footer("J: JA     N: NEIN");
    do { c=key(); } while(c!='J' && c!='N');
    return c=='J';
}
static I16 number(const char *label,I16 old,I16 min,I16 max)
{
    char buf[8];
    U8 n=0,c;
    long v;
    screen(label);
    gotoxy(2,6); cprintf("BISHER: %d",old);
    gotoxy(2,8); cprintf("BEREICH: %d BIS %d",min,max);
    text(2,11,"NEUER WERT: "); footer("RETURN: OK   Z: ABBRECHEN");
    cursor(1);
    while(1) {
        gotoxy(14,11); cclear(8); gotoxy(14,11);
        buf[n]=0; cputs(buf); c=key();
        if(c=='Z' || c==CH_ESC) { cursor(0); return old; }
        if(c==CH_DEL && n) --n;
        else if(c>='0' && c<='9' && n<6) buf[n++]=c;
        else if(c=='-' && !n && min<0) buf[n++]=c;
        else if(c==CH_ENTER) {
            if(!n) { cursor(0); return old; }
            buf[n]=0; v=atol(buf);
            if(v>=min && v<=max) { cursor(0); return (I16)v; }
            textcolor(COLOR_LIGHTRED); text(2,15,"WERT AUSSERHALB DES BEREICHS."); textcolor(COLOR_WHITE);
        }
    }
}
static void overview(U8 i)
{
    const Player *p=&game.world.player[i];
    U8 b;
    screen(names[i]); textcolor(COLOR_YELLOW); text(2,5,titles[p->title]); textcolor(COLOR_WHITE);
    gotoxy(2,7); cprintf("EINWOHNER %5u    LAND %5u",p->people,p->land);
    gotoxy(2,9); cprintf("TALER     %5u   KORN %5u",p->cash,p->grain);
    gotoxy(2,11); cprintf("ZUFRIEDENHEIT %3u / 100",p->happy);
    gotoxy(2,13); cprintf("KREDIT %6lu   ANLAGE %5u",p->debt,p->savings);
    gotoxy(2,14); cprintf("ACKER %u / BEBAUT %u",farmland(p),occupied_land(p));
    text(2,15,"GEBAEUDE / STUFE");
    for(b=0;b<BUILDINGS;++b) { gotoxy(b<4 ? 2 : 21,16+(b&3)); cprintf("%-12s %u",buildings[b],p->building[b]); }
    pause_page();
}
static void market(void)
{
    World *w=&game.world;
    U8 k;
    screen("GEMEINSAMER MARKT");
    textcolor(COLOR_CYAN); text(2,5,"GUT          PREIS ANGEBOT NACHFRAGE"); textcolor(COLOR_WHITE);
    for(k=0;k<2;++k) {
        gotoxy(2,7+2*k); cprintf("%-12s %3u   %4u    %4u",k ? "LAND" : "GETREIDE",w->price[k],w->supply[k],w->demand[k]);
    }
    text(2,12,"ANGEBOT/NACHFRAGE: NUR AUSSENMARKT.");
    text(2,14,"GEBUEHR: 5% JE KAUF UND VERKAUF.");
    text(2,16,"KNAPPHEIT: ANTEILIGE ZUTEILUNG.");
    text(2,18,"PREISE GELTEN FUER DIESES JAHR.");
    text(2,20,"+ MENGE KAUFEN / - MENGE VERKAUFEN"); pause_page();
}
static U8 building_menu(U8 current)
{
    U8 b,c,y,page=0,selling=draft.sell!=0;
    Player *p=&game.world.player[who];
    while(1) {
        screen(selling ? "GEBAEUDEVERKAUF" : "BAUVORHABEN");
        for(b=page;b<BUILDINGS && b<page+4;++b) {
            y=5+3*(b-page);
            gotoxy(2,y); cprintf("%u %-13s STUFE %u/3",b+1,buildings[b],p->building[b]);
            gotoxy(4,y+1);
            if(selling) cprintf("%u TALER ERLOES",sale_value(p,b));
            else if(p->building[b]<3) cprintf("%u TALER + %u LAND",build_cost(p,b),building_land[b]);
            else cputs("VOLL AUSGEBAUT");
            textcolor(COLOR_GRAY2); text(4,y+2,effects[b]); textcolor(COLOR_WHITE);
        }
        text(2,18,selling ? "OBERSTE STUFE: WIRKUNG ENDET SOFORT." : "WIRKUNG AB DEM FOLGENDEN JAHR.");
        text(2,20,"N: SEITE  V: BAU/VERKAUF");
        footer("1-7: WAHL  0: KEINS  Z: ZURUECK");
        c=key(); if(c=='Z') return current;
        if(c=='V') selling=!selling;
        if(c=='N') page=page ? 0 : 4;
        if(c=='0') { draft.sell=0; return NO_BUILD; }
        if(c>='1' && c<='7') {
            b=c-'1';
            if(selling && p->building[b]) { draft.sell=b+1; return NO_BUILD; }
            if(!selling && p->building[b]<3) { draft.sell=0; return b; }
        }
    }
}
static void finance_menu(void)
{
    U8 c;
    Player *p=&game.world.player[who];
    while(1) {
        screen("FINANZEN");
        gotoxy(2,5); cprintf("KASSE %u   ANLAGE %u",p->cash,p->savings);
        gotoxy(2,7); cprintf("KREDIT %lu   LIMIT %u",p->debt,credit_limit(p));
        gotoxy(2,11); cprintf("1 KREDIT / TILGUNG   %+d",draft.loan);
        gotoxy(2,13); cprintf("2 ANLAGE / ENTNAHME  %+d",draft.deposit);
        text(2,17,"ZINS: KREDIT 10% / ANLAGE 5%");
        text(2,19,"+ AUFNEHMEN / ANLEGEN");
        text(2,20,"- TILGEN / ENTNEHMEN");
        footer("1-2: BEARBEITEN  Z: ZURUECK");
        c=key(); if(c=='Z') return;
        if(c=='1') draft.loan=number("KREDIT: + AUFNAHME / - TILGUNG",draft.loan,-LOAN_MAX,LOAN_MAX);
        if(c=='2') draft.deposit=number("ANLAGE: + EINZAHLEN / - ENTNEHMEN",draft.deposit,-LOAN_MAX,LOAN_MAX);
    }
}
static void council(void)
{
    U8 k,i,c;
    elect(&game.world,&election);
    screen("DIE FUENF KURFUERSTEN");
    text(2,5,"WERTUNG: MITTEL DER LETZTEN 5 JAHRE");
    textcolor(COLOR_CYAN); text(20,7,"ADL LIN FAL ROS"); textcolor(COLOR_WHITE);
    for(k=0;k<5;++k) {
        gotoxy(2,9+2*k); cprintf("%-17s",electors[k]);
        for(i=0;i<4;++i) { gotoxy(20+4*i,9+2*k); cprintf("%3u",rating(&game.world,i,k)); }
    }
    text(2,20,"KAISERWAHL NACH JAHR 30 UND 60."); footer("RETURN: STIMMEN   Z: ZURUECK");
    do { c=key(); } while(c!='Z' && c!=CH_ENTER);
    if(c=='Z') return;
    screen("AKTUELLE UNTERSTUETZUNG");
    for(k=0;k<5;++k) {
        textcolor(COLOR_CYAN); text(2,5+k*3,electors[k]); textcolor(COLOR_WHITE);
        i=election.first[k]; text(4,6+k*3,i==NONE ? "ENTHALTUNG / GLEICHSTAND" : names[i]);
    }
    pause_page();
}
static void help(void)
{
    screen("SO REGIERST DU");
    text(2,5,"60 JAHRE. ZWEI GENERATIONEN.");
    text(2,7,"1. VORRAETE UND SCHULDEN PRUEFEN.");
    text(2,9,"2. STEUERN UND VERSORGUNG FESTLEGEN.");
    text(2,11,"3. HANDEL UND EINEN AUSBAU PLANEN.");
    text(2,13,"4. VORSCHAU LESEN, JAHR BESTAETIGEN.");
    text(2,15,"GETREIDE: NAHRUNG UND SAATGUT.");
    text(2,17,"LAND BRAUCHT ARBEITSKRAEFTE:");
    text(2,18,"3 EINWOHNER BEWIRTSCHAFTEN 1 LAND.");
    text(2,20,"JEDES JAHR ENTSCHEIDEN ALLE GEHEIM."); pause_page();
    screen("KRISEN UND AUFSTIEG");
    text(2,5,"HOHE STEUERN SENKEN ZUFRIEDENHEIT.");
    text(2,7,"NAHRUNG: 1 KORN/KOPF, DORF SPART.");
    text(2,9,"SAATGUT: 1 KORN JE 10 LAND.");
    text(2,11,"KREDITLIMIT: 40% DER EINWOHNERZAHL.");
    text(2,12,"ZINS: KREDIT 10% / ANLAGE 5%.");
    text(2,13,"ANLAGEZINS BLEIBT AUF DER BANK.");
    text(2,15,"BEI LIMIT: KASSE, ANLAGE, GEBAEUDE,");
    text(2,16,"DANN KORN UND FREIES LAND VERKAUFEN.");
    text(2,18,"GEBAEUDEVERKAUF: 60% DES BAUPREISES.");
    text(2,20,"RESTSCHULD BLEIBT. KEIN AUSSCHIEDEN."); pause_page();
    screen("DIE WAHL GEWINNEN");
    text(2,5,"SCHATZ: EINKOMMEN, WENIG SCHULDEN.");
    text(2,7,"LAND: VERSORGUNG UND VORRAETE.");
    text(2,9,"BUERGER: ZUFRIEDENHEIT, KEIN HUNGER.");
    text(2,11,"BAU: STUFEN DER SIEBEN GEBAEUDE.");
    text(2,13,"REICH: BEVOELKERUNG UND PALAST.");
    text(2,15,"DREI STIMMEN SIND DIE MEHRHEIT.");
    text(2,17,"SONST FOLGT EINE STICHWAHL.");
    text(2,19,"GLEICHE LEISTUNG: GETEILTER SIEG."); pause_page();
    screen("KAISERAMT UND ERBE");
    text(2,5,"JAHR 30: ERSTE WAHL, DANN DER ERBE.");
    text(2,7,"BESITZ UND SCHULDEN BLEIBEN ERHALTEN.");
    text(2,9,"JAHR 60: NACHFOLGEWAHL UM DIE KRONE.");
    text(2,11,"ALLE 2-3 JAHRE: LANDESEREIGNIS.");
    text(2,13,"KAISERHAUS: ZUSAETZLICHE EREIGNISSE,");
    text(2,14,"Z.B. KRIEG, TRIBUT ODER HOFINTRIGE.");
    text(2,16,"KAISERZULAGE: 180 TALER PRO JAHR.");
    text(2,18,"HOFSTAAT: 120 TALER PLUS JE 25");
    text(2,19,"EINWOHNER EIN WEITERER TALER.");
    text(2,20,"DIE BEIDEN WAHLEN ZAEHLEN ZUSAMMEN."); pause_page();
}
static U8 slots(U8 saving)
{
    U8 c,err;
    screen(saving ? "SPIEL SPEICHERN" : "SPIEL LADEN");
    text(2,6,"1  SPIELSTAND EINS"); text(2,9,"2  SPIELSTAND ZWEI"); text(2,12,"3  SPIELSTAND DREI");
    text(2,17,"LAUFWERK 8 / KAISER-III-DISKETTE"); footer("1-3: AUSWAEHLEN   Z: ZURUECK");
    do { c=key(); } while(c!='Z' && (c<'1' || c>'3'));
    if(c=='Z') return 0;
    if(saving && !yes("DIESEN SPEICHERPLATZ VERWENDEN?")) return 0;
    if(!saving && active && !yes("LAUFENDE PARTIE DURCH LADEN ERSETZEN?")) return 0;
    screen("DISKETTENZUGRIFF"); text(2,10,"BITTE WARTEN ...");
    err=saving ? storage_save(c-'1',&game) : storage_load(c-'1',&game);
    if(err>7) err=IO_WRITE;
    if(!err && !saving) {
        active=1;
        for(c=0;c<4;++c) order_default(&orders[c]);
        message("SPIELSTAND GELADEN."); return 1;
    }
    message(errors[err]); return 0;
}
static void building_effects(const Report *r,U8 y)
{
    gotoxy(2,y-2); cprintf("NORMALBEDARF: %u KORN",r->normal_need);
    gotoxy(2,y); cprintf("DORF: -%u KORN / +%u EINW.",r->village_food,r->village_people);
    gotoxy(2,y+4); cprintf("KIRCHE +%u GLUECK / PALAST +%u PKT",r->church_happy,r->palace_points);
}
static void forecast_page(void)
{
    normalize_order(&game.world,who,&draft,&normalized);
    preview(&game.world,who,&normalized,100,&projected,&forecast);
    screen("VORSCHAU - SCHAETZUNG");
    textcolor(COLOR_YELLOW); text(2,5,"NORMALE ERNTE, VOLLER HANDEL,"); text(2,6,"KEINE ZUFALLSEREIGNISSE."); textcolor(COLOR_WHITE);
    gotoxy(2,7); cprintf("GEPLANTE BAUKOSTEN: %u",normalized.build<BUILDINGS ? build_cost(&game.world.player[who],normalized.build) : 0);
    gotoxy(2,8); cprintf("STEUERN %u   EINKOMMEN %u",forecast.tax,forecast.income);
    gotoxy(2,10); cprintf("KOSTEN %lu",forecast.cost);
    gotoxy(2,12); cprintf("ERNTE %u   SAATGUT %u",forecast.harvest,forecast.seed);
    gotoxy(2,14); cprintf("NAHRUNG %u VON %u",forecast.food,forecast.need);
    gotoxy(2,16); cprintf("REST: %u TALER / %u KORN",projected.cash,projected.grain);
    gotoxy(2,17); cprintf("KREDIT %lu   ANLAGE %u",projected.debt,projected.savings);
    gotoxy(2,18); cprintf("EINWOHNER %+d  ZUFRIEDENHEIT %u",forecast.population,projected.happy);
    building_effects(&forecast,15);
    if(memcmp(&draft,&normalized,sizeof(draft))) text(2,20,"BUDGET/GRENZEN KUERZEN DEN AUFTRAG!");
    pause_page();
}
static void decide(void)
{
    U8 c;
    draft=orders[who]; draft.grain=draft.land=draft.loan=draft.deposit=0; draft.build=NO_BUILD; draft.sell=0;
    while(1) {
        screen(names[who]);
        gotoxy(2,5); cprintf("1 STEUERN             %u%%",draft.tax);
        gotoxy(2,7); cprintf("2 VERSORGUNG          %u%%",draft.ration);
        gotoxy(2,9); cprintf("3 GETREIDEHANDEL      %+d",draft.grain);
        gotoxy(2,11); cprintf("4 LANDHANDEL          %+d",draft.land);
        gotoxy(2,13); cprintf("5 %s: %s",draft.sell ? "VERKAUF" : "BAU",draft.sell ? buildings[draft.sell-1] : (draft.build<BUILDINGS ? buildings[draft.build] : "KEIN AUSBAU"));
        gotoxy(2,15); cprintf("6 FINANZEN           %+d / %+d",draft.loan,draft.deposit);
        text(2,18,"7 VORSCHAU   8 MARKT   9 LANDESDATEN");
        text(2,20,"0 KURFUERSTEN   H HILFE"); footer("RETURN: AUFTRAEGE BESTAETIGEN");
        c=key();
        if(c=='1') { draft.tax=number("STEUERSATZ IN PROZENT",draft.tax,0,40); }
        if(c=='2') draft.ration=draft.ration==120 ? 80 : draft.ration+20;
        if(c=='3') draft.grain=number("GETREIDE: + KAUF / - VERKAUF",draft.grain,-TRADE_GRAIN_MAX,TRADE_GRAIN_MAX);
        if(c=='4') draft.land=number("LAND: + KAUF / - VERKAUF",draft.land,-TRADE_LAND_MAX,TRADE_LAND_MAX);
        if(c=='5') draft.build=building_menu(draft.build);
        if(c=='6') finance_menu();
        if(c=='7') forecast_page();
        if(c=='8') market();
        if(c=='9') overview(who);
        if(c=='0') council();
        if(c=='H') help();
        if(c==CH_ENTER) {
            normalize_order(&game.world,who,&draft,&normalized);
            if(memcmp(&draft,&normalized,sizeof(draft))) {
                draft=normalized; message("AUFTRAEGE AN BUDGET ANGEPASST.");
            } else if(yes("DIESE JAHRESAUFTRAEGE ABGEBEN?")) { orders[who]=draft; return; }
        }
    }
}
static void report_page(U8 i)
{
    Report *r=&reports[i];
    screen(names[i]);
    year_header(game.world.year-1);
    gotoxy(2,5); cprintf("WETTER: %u%%   %s",r->weather,r->weather<100 ? "SCHWACHE ERNTE" : "ERNTEZEIT");
    textcolor(COLOR_YELLOW); text(2,7,events[r->event]); textcolor(COLOR_WHITE);
    gotoxy(2,9); cprintf("HANDEL: KORN %+d  LAND %+d",r->traded[0],r->traded[1]);
    gotoxy(2,11); cprintf("ERNTE %u   VERBRAUCH %u/%u",r->harvest,r->food,r->need);
    gotoxy(2,13); cprintf("EINKOMMEN %u / KOSTEN %lu",r->income,r->cost);
    gotoxy(2,15); cprintf("EINWOHNER %+d   LAGERVERLUST %u",r->population,r->loss);
    building_effects(r,12);
    gotoxy(2,17); cprintf("BAU: %s",r->built<BUILDINGS ? buildings[r->built] : "KEIN AUSBAU");
    if(orders[i].build<BUILDINGS && r->built==NO_BUILD) text(2,18,"BAU: GELD, LAND ODER KREDITLIMIT.");
    if(r->coverage<100) text(2,19,"ZU WENIG NAHRUNG: ABWANDERUNG.");
    else if(game.world.player[i].debt>credit_limit(&game.world.player[i])) text(2,19,"RESTKREDIT LIEGT UEBER DEM LIMIT.");
    else if(orders[i].tax>20) text(2,19,"HOHE STEUERN SENKEN ZUFRIEDENHEIT.");
    else text(2,19,"GUTE VERSORGUNG STAERKT DAS LAND.");
    if(r->promotion) { textcolor(COLOR_YELLOW); text(2,20,"NEUER ADELSTITEL!"); textcolor(COLOR_WHITE); }
    pause_page();
    if(r->credit_interest || r->savings_interest || r->loan || r->deposit || r->sold<BUILDINGS || r->repaid || r->forced_income || r->forced_savings) {
        screen("FINANZBERICHT"); year_header(game.world.year-1);
        text(2,4,names[i]);
        gotoxy(2,5); cprintf("KASSE %u   ANLAGE %u",game.world.player[i].cash,game.world.player[i].savings);
        gotoxy(2,7); cprintf("KREDIT %lu",game.world.player[i].debt);
        gotoxy(2,9); cprintf("ZINS: KREDIT %lu / ANLAGE %u",r->credit_interest,r->savings_interest);
        gotoxy(2,11); cprintf("AUFTRAG: KREDIT %+d / ANLAGE %+d",r->loan,r->deposit);
        gotoxy(2,13); cprintf("VERKAUF: %s / %u",r->sold<BUILDINGS ? buildings[r->sold] : "KEINER",r->sale_income);
        gotoxy(2,15); cprintf("AUTO-TILGUNG: %lu",r->repaid);
        gotoxy(2,16); cprintf("ANLAGE ENTNOMMEN: %u",r->forced_savings);
        gotoxy(2,17); cprintf("SPEI/MUE/MARK/HOSP: %u/%u/%u/%u",r->forced_buildings[0],r->forced_buildings[1],r->forced_buildings[2],r->forced_buildings[3]);
        gotoxy(2,18); cprintf("DORF/PALAST/KIRCHE: %u/%u/%u",r->forced_buildings[4],r->forced_buildings[5],r->forced_buildings[6]);
        gotoxy(2,19); cprintf("ZWANG: KORN %u / LAND %u",r->forced_grain,r->forced_land);
        gotoxy(2,20); cprintf("ZWANGSERLOES: %lu",r->forced_income);
        pause_page();
    }
    if(r->court_cost || r->imperial_event) {
        screen("DAS KAISERAMT");
        year_header(game.world.year-1);
        text(2,5,names[i]); text(2,7,imperial_events[r->imperial_event]);
        gotoxy(2,10); cprintf("KAISERZULAGE: %u TALER",r->imperial_income);
        gotoxy(2,12); cprintf("HOFSTAAT: %u TALER",r->court_cost);
        gotoxy(2,15); cprintf("EREIGNIS: %+d TALER / %+d KORN",r->imperial_cash,r->imperial_grain);
        gotoxy(2,17); cprintf("MENSCHEN %+d / ZUFRIEDENHEIT %+d",r->imperial_people,r->imperial_happy);
        pause_page();
    }
}
static void results(U8 first)
{
    U8 i,k;
    U16 points;
    if(first) election=game.world.first_election;
    else elect(&game.world,&election);
    screen("KAISERWAHL - DAS ERGEBNIS");
    year_header(first ? ELECTION_INTERVAL : game.world.campaign_years);
    text(2,5,election.runoff ? "ENTSCHEIDUNG NACH STICHWAHL" : "MEHRHEIT IM ERSTEN WAHLGANG");
    for(k=0;k<5;++k) {
        gotoxy(2,7+2*k); cprintf("%-17s %s",electors[k],election.final[k]==NONE ? "ENTHAELT SICH" : names[election.final[k]]);
    }
    pause_page();
    screen("DIE KRONE DES REICHES");
    year_header(first ? ELECTION_INTERVAL : game.world.campaign_years);
    for(i=0;i<4;++i) {
        textcolor(election.winners&(1U<<i) ? COLOR_YELLOW : COLOR_GRAY2);
        gotoxy(2,5+i*3); cprintf("%-11s %u STIMMEN  %3u PUNKTE",names[i],election.votes[i],first ? game.world.first_totals[i] : total_rating(&game.world,i));
        if(election.winners&(1U<<i)) text(4,6+i*3,"KAISERWUERDE ERRUNGEN!");
    }
    textcolor(COLOR_WHITE); text(2,19,"STIMMENGLEICH: GESAMTWERT ENTSCHEIDET.");
    text(2,20,"BEI GLEICHSTAND: GETEILTER SIEG.");
    pause_page();
    if(first) message("DER ERBE UEBERNIMMT. WEITER BIS 60.");
    else {
        if(game.world.campaign_years==YEARS) {
            screen("DIE BILANZ DER DYNASTIEN");
            text(2,5,"WAHLPUNKTE NACH JAHR 30 UND 60");
            for(i=0;i<4;++i) {
                points=total_rating(&game.world,i);
                gotoxy(2,8+3*i); cprintf("%-11s %3u + %3u = %4u",names[i],game.world.first_totals[i],points,game.world.first_totals[i]+points);
                if(election.winners&(1U<<i)) {
                    textcolor(COLOR_YELLOW);
                    text(4,9+3*i,game.world.first_election.winners&(1U<<i) ? "DER SOHN BEHAELT DIE KRONE!" : "NEUES KAISERHAUS!");
                    textcolor(COLOR_WHITE);
                } else if(game.world.first_election.winners&(1U<<i)) text(4,9+3*i,"KAISERKRONE VERLOREN.");
            }
            text(2,20,"HOECHSTENS 1000 DYNASTIEPUNKTE.");
            pause_page();
        }
        active=0;
    }
}
static void play(void)
{
    U8 c,i,humans,succession_shown=0;
    while(active) {
        if(game.world.year>game.world.campaign_years) { results(0); return; }
        if(game.world.year==31 && game.world.campaign_years==YEARS && !succession_shown) {
            results(1); succession_shown=1;
        }
        screen("DER JAHRESANFANG");
        for(i=0;i<4;++i) {
            textcolor(game.world.player[i].human ? COLOR_YELLOW : COLOR_CYAN);
            gotoxy(2,5+i*2); cprintf("%u %-11s %s",i+1,names[i],game.world.player[i].human ? "MENSCH" : "COMPUTER");
        }
        textcolor(COLOR_WHITE);
        text(2,15,"5 MARKT   6 KURFUERSTEN   H HILFE");
        text(2,17,"S SPEICHERN   L LADEN   M HAUPTMENUE");
        footer("1-4: LAND   RETURN: JAHR PLANEN");
        c=key();
        if(c>='1' && c<='4') overview(c-'1');
        if(c=='5') market();
        if(c=='6') council();
        if(c=='H') help();
        if(c=='S') slots(1);
        if(c=='L' && slots(0)) succession_shown=0;
        if(c=='M' && yes("PARTIE VERLASSEN? VORHER GESPEICHERT?")) { active=0; return; }
        if(c!=CH_ENTER) continue;
        humans=0;
        for(i=0;i<4;++i) if(game.world.player[i].human) ++humans;
        for(who=0;who<4;++who) {
            if(game.world.player[who].human) {
                screen("SPIELERWECHSEL"); textcolor(COLOR_YELLOW); text(2,10,names[who]); textcolor(COLOR_WHITE);
                text(2,12,"BITTE DIE TASTATUR UEBERNEHMEN."); pause_page(); decide();
            }
        }
        screen("DAS JAHR WIRD BERECHNET"); text(2,10,"DIE FUERSTEN BERATEN SICH ...");
        for(i=0;i<4;++i) if(!game.world.player[i].human) ai_order(&game.world,i,&orders[i]);
        settle_year(&game,orders,reports);
        for(i=0;i<4;++i) if(game.world.player[i].human || !humans) report_page(i);
    }
}
int main(void)
{
    U8 c,i,humans;
    U32 seed;
    bordercolor(COLOR_BLACK); bgcolor(COLOR_BLACK); textcolor(COLOR_WHITE); cursor(0);
    while(1) {
        active=0; screen("WIRTSCHAFT. VERANTWORTUNG. MACHT.");
        textcolor(COLOR_YELLOW);
        text(12,5,"*     *     *"); text(12,6,"|  *  |  *  |"); text(12,7,"|__|__|__|__|"); text(12,8,"=============");
        textcolor(COLOR_WHITE);
        text(8,11,"1  NEUES SPIEL"); text(8,13,"2  SPIEL LADEN"); text(8,15,"3  SO WIRD GESPIELT"); text(8,17,"4  COMPUTER BEOBACHTEN");
        textcolor(COLOR_GRAY2); text(6,20,"60 JAHRE. VATER UND ERBE."); footer("1-4: AUSWAEHLEN");
        c=key();
        if(c=='3') help();
        if(c=='2' && slots(0)) play();
        if(c=='1' || c=='4') {
            humans=c=='4' ? 0 : (U8)number("ANZAHL MENSCHLICHER SPIELER",1,1,4);
            seed=(U32)clock()+1;
            game_init(&game,humans,seed);
            for(i=0;i<4;++i) order_default(&orders[i]);
            active=1; play();
        }
    }
}
