#include "game.h"
#include "save.h"
#include "scratch.h"
#include <conio.h>
#include <cbm.h>
#include <stdarg.h>
#include <string.h>
#include <stdlib.h>
#include <time.h>

static Game game;
static Order orders[4],draft,normalized;
/* Saving, AI planning and views are separate C64 phases. */
#define ui kaiser_scratch.viewing
#define reports ui.reports
#define forecast ui.preview.report
#define projected ui.preview.player
#define election ui.election
static U8 active,who;
static const char *names[4]={"ADLERFELS","LINDENAU","FALKENMARK","ROSENHEIM"};
static const char *titles[4]={"FREIHERR","GRAF","FUERST","HERZOG"};
static const char *tactics[4]={"NICHTS TUN","INTRIGE","GELEITSCHUTZ","BOYKOTT"};
static const char *action_results[5]={"NICHTS GETAN","ABGEWEHRT","DURCHGESETZT","ZIELLIMIT: 40 TALER ERSTATTET","ZU WENIG GELD: NICHT AUSGEFUEHRT"};
static const char *buildings[BUILDINGS]={"KORNSPEICHER","MUEHLE","MARKTHALLE","HOSPITAL","DORF","PALAST","KIRCHE"};
static const char *effects[BUILDINGS]={"+1200 LAGER, WENIGER VERDERB","+15% ERTRAG BEI NORMALER ERNTE","+65 TALER JAHRESEINKOMMEN","GERINGERE KRANKHEITSVERLUSTE","-8% KORN, +0.5%-PUNKT WACHSTUM","+5 REICHSPUNKTE, HOHER UNTERHALT","+1 ZUFRIEDENHEIT PRO JAHR"};
static const char *electors[5]={"SCHATZMEISTER","LANDESHUETER","BUERGERVERTRETER","BAUMEISTER","REICHSVERWALTER"};
static const char *events[16]={"RUHIGES JAHR","KRANKHEIT","UNWETTERSCHAEDEN","HANDELSCHANCE","REICHE ERNTE","DUERRE","ZUWANDERUNG","VORRATSSCHAEDLINGE","SCHATZFUND","RATTENPLAGE","MUEHLENBRAND","MARKTKRISE","HOSPITAL UEBERLASTET","PEST IM DORF","SOZIALE UNRUHEN","HEXENVERFOLGUNG"};
static const char *imperial_events[7]={"KEIN BESONDERES HOFERREIGNIS","GRENZKRIEG","REICHSTRIBUT","HOFINTRIGE","REICHSTAG","KAISERHOCHZEIT","FRIEDENSVERTRAG"};
static const char *errors[8]={"SPIELSTAND GESICHERT","KEIN SPIELSTAND VORHANDEN","SPIELSTAND BESCHAEDIGT","SCHREIB-/LESEFEHLER","DISKETTE VOLL","DISKETTE SCHREIBGESCHUETZT","LAUFWERK 8 NICHT BEREIT","ANDERE SPIELSTAND-VERSION"};

/* UI-only subset: strings, decimal integers, sign and field alignment.
 * Compared with the standard formatter on the C64 character map in build. */
static void ui_printf(const char *format,...)
{
    va_list ap;
    const char *s;
    char digits[12];
    U32 n;
    I16 signed_n;
    U8 c,width,left,plus,wide,len;
    va_start(ap,format);
    while((c=*format++)!=0) {
        if(c!='%') { cputc(c); continue; }
        left=plus=width=wide=0; c=*format++;
        if(c=='-') { left=1; c=*format++; }
        if(c=='+') { plus=1; c=*format++; }
        while(c>='0' && c<='9') { width=width*10+c-'0'; c=*format++; }
        if(c=='l') { wide=1; c=*format++; }
        if(c=='%') { cputc('%'); continue; }
        if(c=='s') s=va_arg(ap,const char *);
        else {
            digits[0]=plus ? '+' : 0;
            if(c=='d') {
                signed_n=va_arg(ap,int);
                if(signed_n<0) { digits[0]='-'; n=-(I32)signed_n; }
                else n=signed_n;
            } else n=wide ? va_arg(ap,U32) : va_arg(ap,unsigned);
            ultoa(n,digits+(digits[0]!=0),10); s=digits;
        }
        len=strlen(s);
        while(!left && width>len) { cputc(' '); --width; }
        cputs(s);
        while(left && width>len) { cputc(' '); --width; }
    }
    va_end(ap);
}

/* Fixed text column avoids repeating two-argument cursor setup. */
static void __fastcall__ row(U8 y) { gotoxy(2,y); }
static void __fastcall__ line(U8 y)
{
    textcolor(COLOR_BLUE); gotoxy(1,y); chline(38); textcolor(COLOR_WHITE);
}
static void __fastcall__ text(U8 y,const char *s) { row(y); cputs(s); }
static void __fastcall__ textxy(U8 x,U8 y,const char *s) { gotoxy(x,y); cputs(s); }
static void __fastcall__ footer(const char *s)
{
    line(22); textcolor(COLOR_CYAN); text(23,s); textcolor(COLOR_WHITE);
}
static void __fastcall__ year_header(U8 year)
{
    textcolor(COLOR_GRAY2); gotoxy(24,0);
    ui_printf("JAHR %2u / %u",year,game.world.campaign_years);
    textcolor(COLOR_WHITE);
}
static void __fastcall__ screen(const char *title)
{
    clrscr(); textcolor(COLOR_YELLOW); text(0,"KAISER III");
    textcolor(COLOR_CYAN); text(2,title); line(3);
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
static void __fastcall__ message(const char *s) { screen("MELDUNG"); text(9,s); pause_page(); }
static U8 __fastcall__ yes(const char *s)
{
    U8 c;
    screen("BITTE BESTAETIGEN"); text(8,s); footer("J: JA     N: NEIN");
    do { c=key(); } while(c!='J' && c!='N');
    return c=='J';
}
static I16 __fastcall__ number(const char *label,I16 old,I16 min,I16 max)
{
    char buf[8];
    U8 n=0,c;
    long v;
    screen(label);
    row(6); ui_printf("BISHER: %d",old);
    row(8); ui_printf("BEREICH: %d BIS %d",min,max);
    text(11,"NEUER WERT: "); footer("RETURN: OK   Z: ABBRECHEN");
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
            v=0;
            for(c=buf[0]=='-' ? 1 : 0;c<n;++c) v=v*10+buf[c]-'0';
            if(buf[0]=='-') v=-v;
            if(v>=min && v<=max) { cursor(0); return (I16)v; }
            textcolor(COLOR_LIGHTRED); text(15,"WERT AUSSERHALB DES BEREICHS."); textcolor(COLOR_WHITE);
        }
    }
}
static void __fastcall__ overview(U8 i)
{
    const Player *p=&game.world.player[i];
    U8 b;
    screen(names[i]); textcolor(COLOR_YELLOW); text(5,titles[p->title]); textcolor(COLOR_WHITE);
    row(7); ui_printf("EINWOHNER %5u    LAND %5u",p->people,p->land);
    row(9); ui_printf("TALER     %5u   KORN %5u",p->cash,p->grain);
    row(11); ui_printf("ZUFRIEDENHEIT %3u / 100",p->happy);
    row(13); ui_printf("KREDIT %6lu   ANLAGE %5u",p->debt,p->savings);
    row(14); ui_printf("ACKER %u / BEBAUT %u",farmland(p),occupied_land(p));
    text(15,"GEBAEUDE / STUFE");
    for(b=0;b<BUILDINGS;++b) { gotoxy(b<4 ? 2 : 21,16+(b&3)); ui_printf("%-12s %u",buildings[b],p->building[b]); }
    pause_page();
}
static void market(void)
{
    World *w=&game.world;
    U8 k;
    screen("GEMEINSAMER MARKT");
    textcolor(COLOR_CYAN); text(5,"GUT          PREIS ANGEBOT NACHFRAGE"); textcolor(COLOR_WHITE);
    for(k=0;k<2;++k) {
        row(7+2*k); ui_printf("%-12s %3u   %4u    %4u",k ? "LAND" : "GETREIDE",w->price[k],w->supply[k],w->demand[k]);
    }
    text(12,"ANGEBOT/NACHFRAGE: NUR AUSSENMARKT.");
    text(14,"GEBUEHR: 5% JE KAUF UND VERKAUF.");
    text(16,"KNAPPHEIT: ANTEILIGE ZUTEILUNG.");
    text(18,"PREISE GELTEN FUER DIESES JAHR.");
    text(20,"+ MENGE KAUFEN / - MENGE VERKAUFEN"); pause_page();
}
static U8 __fastcall__ building_menu(U8 current)
{
    U8 b,c,y,page=0,selling=draft.sell!=0;
    Player *p=&game.world.player[who];
    while(1) {
        screen(selling ? "GEBAEUDEVERKAUF" : "BAUVORHABEN");
        for(b=page;b<BUILDINGS && b<page+4;++b) {
            y=5+3*(b-page);
            row(y); ui_printf("%u %-13s STUFE %u/3",b+1,buildings[b],p->building[b]);
            gotoxy(4,y+1);
            if(selling) ui_printf("%u TALER ERLOES",sale_value(p,b));
            else if(p->building[b]<3) ui_printf("%u TALER + %u LAND",build_cost(p,b),building_land[b]);
            else cputs("VOLL AUSGEBAUT");
            textcolor(COLOR_GRAY2); textxy(4,y+2,effects[b]); textcolor(COLOR_WHITE);
        }
        text(18,selling ? "OBERSTE STUFE: WIRKUNG ENDET SOFORT." : "WIRKUNG AB DEM FOLGENDEN JAHR.");
        text(19,"STUFEN ERHOEHEN DAS EREIGNISRISIKO.");
        text(20,"N: SEITE  V: BAU/VERKAUF");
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
        row(5); ui_printf("KASSE %u   ANLAGE %u",p->cash,p->savings);
        row(7); ui_printf("KREDIT %lu   LIMIT %u",p->debt,credit_limit(p));
        row(11); ui_printf("1 KREDIT / TILGUNG   %+d",draft.loan);
        row(13); ui_printf("2 ANLAGE / ENTNAHME  %+d",draft.deposit);
        text(17,"ZINS: KREDIT 10% / ANLAGE 5%");
        text(19,"+ AUFNEHMEN / ANLEGEN");
        text(20,"- TILGEN / ENTNEHMEN");
        footer("1-2: BEARBEITEN  Z: ZURUECK");
        c=key(); if(c=='Z') return;
        if(c=='1') draft.loan=number("KREDIT: + AUFNAHME / - TILGUNG",draft.loan,-LOAN_MAX,LOAN_MAX);
        if(c=='2') draft.deposit=number("ANLAGE: + EINZAHLEN / - ENTNEHMEN",draft.deposit,-LOAN_MAX,LOAN_MAX);
    }
}
static void action_menu(void)
{
    U8 c,i,t;
    screen("GEHEIME AKTION");
    text(5,"0 NICHTS TUN (0 TALER)");
    for(i=1;i<4;++i) { row(5+i*2); ui_printf("%u %s (40 TALER)",i,tactics[i]); }
    text(13,"INTRIGE > GELEITSCHUTZ > BOYKOTT");
    text(14,"BOYKOTT > INTRIGE. GLEICH: ABWEHR.");
    text(16,"ALLE 3 JAHRE. AKTIV SCHLAEGT NICHTS.");
    text(18,"MAX. 80 TALER SCHADEN JE ZIEL.");
    text(20,"MEHRFACHTREFFER: EINSATZ ZURUECK.");
    footer("0-3: TAKTIK   Z: ZURUECK");
    do { c=key(); } while(c!='Z' && (c<'0' || c>'3'));
    if(c=='Z') return;
    t=c-'0';
    if(!t) { draft.tactic=0; draft.target=NONE; return; }
    screen("GEGNER WAEHLEN");
    for(i=0;i<4;++i) if(i!=who) {
        row(5+i*3); ui_printf("%u %-11s %s",i+1,names[i],tactics[game.world.last_tactic[i]]);
    }
    text(18,"LETZTE TAKTIKEN SIND OEFFENTLICH.");
    text(20,"HEUTIGE AUFTRAEGE BLEIBEN GEHEIM.");
    footer("1-4: GEGNER   Z: ZURUECK");
    do { c=key(); } while(c!='Z' && (c<'1' || c>'4' || c-'1'==who));
    if(c!='Z') { draft.tactic=t; draft.target=c-'1'; }
}
static void council(void)
{
    U8 k,i,c;
    elect(&game.world,&election);
    screen("DIE FUENF KURFUERSTEN");
    text(5,"WERTUNG: MITTEL DER LETZTEN 5 JAHRE");
    textcolor(COLOR_CYAN); textxy(20,7,"ADL LIN FAL ROS"); textcolor(COLOR_WHITE);
    for(k=0;k<5;++k) {
        row(9+2*k); ui_printf("%-17s",electors[k]);
        for(i=0;i<4;++i) { gotoxy(20+4*i,9+2*k); ui_printf("%3u",rating(&game.world,i,k)); }
    }
    text(20,"KAISERWAHL NACH JAHR 30 UND 60."); footer("RETURN: STIMMEN   Z: ZURUECK");
    do { c=key(); } while(c!='Z' && c!=CH_ENTER);
    if(c=='Z') return;
    screen("AKTUELLE UNTERSTUETZUNG");
    for(k=0;k<5;++k) {
        textcolor(COLOR_CYAN); text(5+k*3,electors[k]); textcolor(COLOR_WHITE);
        i=election.first[k]; textxy(4,6+k*3,i==NONE ? "ENTHALTUNG / GLEICHSTAND" : names[i]);
    }
    pause_page();
}
static void help(void)
{
    static const struct { U8 y; const char *s; } pages[]={
        {0,"SO REGIERST DU"},
        {5,"60 JAHRE. ZWEI GENERATIONEN."},
        {7,"1. VORRAETE UND SCHULDEN PRUEFEN."},
        {9,"2. STEUERN UND VERSORGUNG FESTLEGEN."},
        {11,"3. HANDEL, AUSBAU UND AKTION PLANEN."},
        {13,"4. VORSCHAU LESEN, JAHR BESTAETIGEN."},
        {15,"GETREIDE: NAHRUNG UND SAATGUT."},
        {17,"LAND BRAUCHT ARBEITSKRAEFTE:"},
        {18,"3 EINWOHNER BEWIRTSCHAFTEN 1 LAND."},
        {20,"JEDES JAHR ENTSCHEIDEN ALLE GEHEIM."},
        {255,""},
        {0,"KRISEN UND AUFSTIEG"},
        {5,"HOHE STEUERN SENKEN ZUFRIEDENHEIT."},
        {7,"NAHRUNG: 1 KORN/KOPF, DORF SPART."},
        {9,"SAATGUT: 1 KORN JE 10 LAND."},
        {11,"KREDITLIMIT: 40% DER EINWOHNERZAHL."},
        {12,"ZINS: KREDIT 10% / ANLAGE 5%."},
        {13,"ANLAGEZINS BLEIBT AUF DER BANK."},
        {15,"BEI LIMIT: KASSE, ANLAGE, GEBAEUDE,"},
        {16,"DANN KORN UND FREIES LAND VERKAUFEN."},
        {18,"GEBAEUDEVERKAUF: 60% DES BAUPREISES."},
        {20,"RESTSCHULD BLEIBT. KEIN AUSSCHIEDEN."},
        {255,""},
        {0,"DIE WAHL GEWINNEN"},
        {5,"SCHATZ: EINKOMMEN, WENIG SCHULDEN."},
        {7,"LAND: VERSORGUNG UND VORRAETE."},
        {9,"BUERGER: ZUFRIEDENHEIT, KEIN HUNGER."},
        {11,"BAU: STUFEN DER SIEBEN GEBAEUDE."},
        {13,"REICH: BEVOELKERUNG UND PALAST."},
        {15,"DREI STIMMEN SIND DIE MEHRHEIT."},
        {17,"SONST FOLGT EINE STICHWAHL."},
        {19,"GLEICHE LEISTUNG: GETEILTER SIEG."},
        {255,""},
        {0,"KAISERAMT UND ERBE"},
        {5,"JAHR 30: ERSTE WAHL, DANN DER ERBE."},
        {7,"BESITZ UND SCHULDEN BLEIBEN ERHALTEN."},
        {9,"JAHR 60: NACHFOLGEWAHL UM DIE KRONE."},
        {11,"ALLE 2-3 JAHRE: LANDESEREIGNIS."},
        {12,"GEBAEUDE KOENNEN KRISEN AUSLOESEN."},
        {13,"KAISERHAUS: ZUSAETZLICHE EREIGNISSE,"},
        {14,"Z.B. KRIEG, TRIBUT ODER HOFINTRIGE."},
        {16,"KAISERZULAGE: 180 TALER PRO JAHR."},
        {18,"HOFSTAAT: 120 TALER PLUS JE 25"},
        {19,"EINWOHNER EIN WEITERER TALER."},
        {20,"DIE BEIDEN WAHLEN ZAEHLEN ZUSAMMEN."},
        {255,""},
        {0,0}
    };
    U8 n;
    for(n=0;pages[n].s;++n) {
        if(!pages[n].y) screen(pages[n].s);
        else if(pages[n].y==255) pause_page();
        else text(pages[n].y,pages[n].s);
    }
}

static U8 __fastcall__ slots(U8 saving)
{
    U8 c,err;
    screen(saving ? "SPIEL SPEICHERN" : "SPIEL LADEN");
    text(6,"1  SPIELSTAND EINS"); text(9,"2  SPIELSTAND ZWEI"); text(12,"3  SPIELSTAND DREI");
    text(17,"LAUFWERK 8 / KAISER-III-DISKETTE"); footer("1-3: AUSWAEHLEN   Z: ZURUECK");
    do { c=key(); } while(c!='Z' && (c<'1' || c>'3'));
    if(c=='Z') return 0;
    if(saving && !yes("DIESEN SPEICHERPLATZ VERWENDEN?")) return 0;
    if(!saving && active && !yes("LAUFENDE PARTIE DURCH LADEN ERSETZEN?")) return 0;
    screen("DISKETTENZUGRIFF"); text(10,"BITTE WARTEN ...");
    err=saving ? storage_save(c-'1',&game) : storage_load(c-'1',&game);
    if(err>7) err=IO_WRITE;
    if(!err && !saving) {
        active=1;
        for(c=0;c<4;++c) order_default(&orders[c]);
        message("SPIELSTAND GELADEN."); return 1;
    }
    message(errors[err]); return 0;
}
static void __fastcall__ building_effects(const Report *r,U8 y)
{
    row(y-2); ui_printf("NORMALBEDARF: %u KORN",r->normal_need);
    row(y); ui_printf("DORF: -%u KORN / +%u EINW.",r->village_food,r->village_people);
    row(y+4); ui_printf("KIRCHE +%u GLUECK / PALAST +%u PKT",r->church_happy,r->palace_points);
}
static void forecast_page(void)
{
    normalize_order(&game.world,who,&draft,&normalized);
    preview(&game.world,who,&normalized,100,&projected,&forecast);
    screen("VORSCHAU - SCHAETZUNG");
    textcolor(COLOR_YELLOW); text(5,"NORMALE ERNTE, VOLLER HANDEL,"); text(6,"OHNE EREIGNISSE UND AKTIONEN."); textcolor(COLOR_WHITE);
    row(7); ui_printf("GEPLANTE BAUKOSTEN: %u",normalized.build<BUILDINGS ? build_cost(&game.world.player[who],normalized.build) : 0);
    row(8); ui_printf("STEUERN %u   EINKOMMEN %u",forecast.tax,forecast.income);
    row(10); ui_printf("KOSTEN %lu",forecast.cost);
    row(12); ui_printf("ERNTE %u   SAATGUT %u",forecast.harvest,forecast.seed);
    row(14); ui_printf("NAHRUNG %u VON %u",forecast.food,forecast.need);
    row(16); ui_printf("REST: %u TALER / %u KORN",projected.cash,projected.grain);
    row(17); ui_printf("KREDIT %lu   ANLAGE %u",projected.debt,projected.savings);
    row(18); ui_printf("EINWOHNER %+d  ZUFRIEDENHEIT %u",forecast.population,projected.happy);
    building_effects(&forecast,15);
    if(memcmp(&draft,&normalized,sizeof(draft))) text(20,"BUDGET/GRENZEN KUERZEN DEN AUFTRAG!");
    pause_page();
}
static void decide(void)
{
    U8 c;
    draft=orders[who]; draft.grain=draft.land=draft.loan=draft.deposit=0; draft.build=NO_BUILD; draft.sell=draft.tactic=0; draft.target=NONE;
    while(1) {
        screen(names[who]);
        row(5); ui_printf("1 STEUERN             %u%%",draft.tax);
        row(7); ui_printf("2 VERSORGUNG          %u%%",draft.ration);
        row(9); ui_printf("3 GETREIDEHANDEL      %+d",draft.grain);
        row(11); ui_printf("4 LANDHANDEL          %+d",draft.land);
        row(13); ui_printf("5 %s: %s",draft.sell ? "VERKAUF" : "BAU",draft.sell ? buildings[draft.sell-1] : (draft.build<BUILDINGS ? buildings[draft.build] : "KEIN AUSBAU"));
        row(15); ui_printf("6 FINANZEN           %+d / %+d",draft.loan,draft.deposit);
        if(!(game.world.year%3)) { row(17); ui_printf("A %s -> %s",tactics[draft.tactic],draft.target<4 ? names[draft.target] : "KEINER"); }
        text(18,"7 VORSCHAU   8 MARKT   9 LANDESDATEN");
        text(20,"0 KURFUERSTEN   H HILFE"); footer("RETURN: AUFTRAEGE BESTAETIGEN");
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
        if(c=='A' && !(game.world.year%3)) action_menu();
        if(c==CH_ENTER) {
            normalize_order(&game.world,who,&draft,&normalized);
            if(memcmp(&draft,&normalized,sizeof(draft))) {
                draft=normalized; message("AUFTRAEGE AN BUDGET ANGEPASST.");
            } else if(yes("DIESE JAHRESAUFTRAEGE ABGEBEN?")) { orders[who]=draft; return; }
        }
    }
}
static void __fastcall__ event_effects(U8 y,I16 cash,I16 grain,I16 people,I16 happy)
{
    row(y); ui_printf("EREIGNIS: %+d TALER / %+d KORN",cash,grain);
    row(y+1); ui_printf("MENSCHEN %+d / ZUFRIEDENHEIT %+d",people,happy);
}
static void __fastcall__ report_page(U8 i)
{
    register Report *r=&reports[i];
    screen(names[i]);
    year_header(game.world.year-1);
    row(5); ui_printf("WETTER: %u%%   %s",r->weather,r->weather<100 ? "SCHWACHE ERNTE" : "ERNTEZEIT");
    textcolor(COLOR_YELLOW); text(6,events[r->event]); textcolor(COLOR_WHITE);
    if(r->event) event_effects(7,r->event_cash,r->event_grain,r->event_people,r->event_happy);
    row(9); ui_printf("HANDEL: KORN %+d  LAND %+d",r->traded[0],r->traded[1]);
    row(11); ui_printf("ERNTE %u   VERBRAUCH %u/%u",r->harvest,r->food,r->need);
    row(13); ui_printf("EINKOMMEN %u / KOSTEN %lu",r->income,r->cost);
    row(15); ui_printf("EINWOHNER %+d   LAGERVERLUST %u",r->population,r->loss);
    building_effects(r,12);
    row(17); ui_printf("BAU: %s",r->built<BUILDINGS ? buildings[r->built] : "KEIN AUSBAU");
    if(orders[i].build<BUILDINGS && r->built==NO_BUILD) text(18,"BAU: GELD, LAND ODER KREDITLIMIT.");
    if(r->coverage<100) text(19,"ZU WENIG NAHRUNG: ABWANDERUNG.");
    else if(game.world.player[i].debt>credit_limit(&game.world.player[i])) text(19,"RESTKREDIT LIEGT UEBER DEM LIMIT.");
    else if(orders[i].tax>20) text(19,"HOHE STEUERN SENKEN ZUFRIEDENHEIT.");
    else text(19,"GUTE VERSORGUNG STAERKT DAS LAND.");
    if(r->promotion) { textcolor(COLOR_YELLOW); text(20,"NEUER ADELSTITEL!"); textcolor(COLOR_WHITE); }
    pause_page();
    if(!((game.world.year-1)%3)) {
        screen("AKTIONSBERICHT"); year_header(game.world.year-1); text(4,names[i]);
        row(6); ui_printf("TAKTIK: %s",tactics[r->tactic]);
        text(8,action_results[r->action_result]);
        row(10); ui_printf("GEGNER: %s",r->target<4 ? names[r->target] : "KEINER");
        row(12); ui_printf("EINSATZ %u / SCHADEN %u",r->action_cost,r->action_damage);
        row(14); ui_printf("ERLITTENER SCHADEN: %u",r->action_loss);
        row(16); ui_printf("ANGREIFER: %s",r->action_attacker<4 ? names[r->action_attacker] : "KEINER");
        text(19,"EIGENER EINSATZ UND EINGANGSSCHADEN");
        text(20,"SIND BEREITS IN DEN JAHRESKOSTEN.");
        pause_page();
    }
    if(r->credit_interest || r->savings_interest || r->loan || r->deposit || r->sold<BUILDINGS || r->repaid || r->forced_income || r->forced_savings) {
        screen("FINANZBERICHT"); year_header(game.world.year-1);
        text(4,names[i]);
        row(5); ui_printf("KASSE %u   ANLAGE %u",game.world.player[i].cash,game.world.player[i].savings);
        row(7); ui_printf("KREDIT %lu",game.world.player[i].debt);
        row(9); ui_printf("ZINS: KREDIT %lu / ANLAGE %u",r->credit_interest,r->savings_interest);
        row(11); ui_printf("AUFTRAG: KREDIT %+d / ANLAGE %+d",r->loan,r->deposit);
        row(13); ui_printf("VERKAUF: %s / %u",r->sold<BUILDINGS ? buildings[r->sold] : "KEINER",r->sale_income);
        row(15); ui_printf("AUTO-TILGUNG: %lu",r->repaid);
        row(16); ui_printf("ANLAGE ENTNOMMEN: %u",r->forced_savings);
        row(17); ui_printf("SPEI/MUE/MARK/HOSP: %u/%u/%u/%u",r->forced_buildings[0],r->forced_buildings[1],r->forced_buildings[2],r->forced_buildings[3]);
        row(18); ui_printf("DORF/PALAST/KIRCHE: %u/%u/%u",r->forced_buildings[4],r->forced_buildings[5],r->forced_buildings[6]);
        row(19); ui_printf("ZWANG: KORN %u / LAND %u",r->forced_grain,r->forced_land);
        row(20); ui_printf("ZWANGSERLOES: %lu",r->forced_income);
        pause_page();
    }
    if(r->court_cost || r->imperial_event) {
        screen("DAS KAISERAMT");
        year_header(game.world.year-1);
        text(5,names[i]); text(7,imperial_events[r->imperial_event]);
        row(10); ui_printf("KAISERZULAGE: %u TALER",r->imperial_income);
        row(12); ui_printf("HOFSTAAT: %u TALER",r->court_cost);
        event_effects(15,r->imperial_cash,r->imperial_grain,r->imperial_people,r->imperial_happy);
        pause_page();
    }
}
static void __fastcall__ results(U8 first)
{
    U8 i,k;
    U16 points;
    if(first) election=game.world.first_election;
    else elect(&game.world,&election);
    screen("KAISERWAHL - DAS ERGEBNIS");
    year_header(first ? ELECTION_INTERVAL : game.world.campaign_years);
    text(5,election.runoff ? "ENTSCHEIDUNG NACH STICHWAHL" : "MEHRHEIT IM ERSTEN WAHLGANG");
    for(k=0;k<5;++k) {
        row(7+2*k); ui_printf("%-17s %s",electors[k],election.final[k]==NONE ? "ENTHAELT SICH" : names[election.final[k]]);
    }
    pause_page();
    screen("DIE KRONE DES REICHES");
    year_header(first ? ELECTION_INTERVAL : game.world.campaign_years);
    for(i=0;i<4;++i) {
        textcolor(election.winners&(1U<<i) ? COLOR_YELLOW : COLOR_GRAY2);
        row(5+i*3); ui_printf("%-11s %u STIMMEN  %3u PUNKTE",names[i],election.votes[i],first ? game.world.first_totals[i] : total_rating(&game.world,i));
        if(election.winners&(1U<<i)) textxy(4,6+i*3,"KAISERWUERDE ERRUNGEN!");
    }
    textcolor(COLOR_WHITE); text(19,"STIMMENGLEICH: GESAMTWERT ENTSCHEIDET.");
    text(20,"BEI GLEICHSTAND: GETEILTER SIEG.");
    pause_page();
    if(first) message("DER ERBE UEBERNIMMT. WEITER BIS 60.");
    else {
        if(game.world.campaign_years==YEARS) {
            screen("DIE BILANZ DER DYNASTIEN");
            text(5,"WAHLPUNKTE NACH JAHR 30 UND 60");
            for(i=0;i<4;++i) {
                points=total_rating(&game.world,i);
                row(8+3*i); ui_printf("%-11s %3u + %3u = %4u",names[i],game.world.first_totals[i],points,game.world.first_totals[i]+points);
                if(election.winners&(1U<<i)) {
                    textcolor(COLOR_YELLOW);
                    textxy(4,9+3*i,game.world.first_election.winners&(1U<<i) ? "DER SOHN BEHAELT DIE KRONE!" : "NEUES KAISERHAUS!");
                    textcolor(COLOR_WHITE);
                } else if(game.world.first_election.winners&(1U<<i)) textxy(4,9+3*i,"KAISERKRONE VERLOREN.");
            }
            text(20,"HOECHSTENS 1000 DYNASTIEPUNKTE.");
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
            row(5+i*2); ui_printf("%u %-11s %s",i+1,names[i],game.world.player[i].human ? "MENSCH" : "COMPUTER");
        }
        textcolor(COLOR_WHITE);
        text(15,"5 MARKT   6 KURFUERSTEN   H HILFE");
        text(17,"S SPEICHERN   L LADEN   M HAUPTMENUE");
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
                screen("SPIELERWECHSEL"); textcolor(COLOR_YELLOW); text(10,names[who]); textcolor(COLOR_WHITE);
                text(12,"BITTE DIE TASTATUR UEBERNEHMEN."); pause_page(); decide();
            }
        }
        screen("DAS JAHR WIRD BERECHNET"); text(10,"DIE FUERSTEN BERATEN SICH ...");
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
        textxy(12,5,"*     *     *"); textxy(12,6,"|  *  |  *  |"); textxy(12,7,"|__|__|__|__|"); textxy(12,8,"=============");
        textcolor(COLOR_WHITE);
        textxy(8,11,"1  NEUES SPIEL"); textxy(8,13,"2  SPIEL LADEN"); textxy(8,15,"3  SO WIRD GESPIELT"); textxy(8,17,"4  COMPUTER BEOBACHTEN");
        textcolor(COLOR_GRAY2); textxy(6,20,"60 JAHRE. VATER UND ERBE."); footer("1-4: AUSWAEHLEN");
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
