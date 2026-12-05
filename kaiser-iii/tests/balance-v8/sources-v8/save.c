#include "save.h"
#include "scratch.h"
#include <string.h>

/* Explicit little-endian wire encoding. No compiler padding or pointers. */
static U8 *cursor;
static void put8(U8 n) { *cursor++=n; }
static void put16(U16 n) { put8((U8)n); put8((U8)(n>>8)); }
static void put32(U32 n) { put16((U16)n); put16((U16)(n>>16)); }
static U8 get8(void) { return *cursor++; }
static U16 get16(void) { U16 n=get8(); return n|((U16)get8()<<8); }
static U32 get32(void) { U32 n=get16(); return n|((U32)get16()<<16); }
U16 checksum(const U8 *data, U16 count)
{
    U16 crc=0xffff;
    U8 b;
    while(count--) {
        crc^=(U16)*data++<<8;
        for(b=0;b<8;++b) crc=crc&0x8000 ? (crc<<1)^0x1021 : crc<<1;
    }
    return crc;
}
void encode_save(const Game *g, U32 generation, U8 *data)
{
    U8 i,b,k;
    const Player *p;
    cursor=data;
    put8(0x4b); put8(0x33); put8(0x53); put8(0x56);
    put8(SAVE_VERSION); put16(SAVE_SIZE); put32(generation);
    put8(g->world.year); put32(g->rng);
    for(i=0;i<2;++i) { put16(g->world.price[i]); put16(g->world.supply[i]); put16(g->world.demand[i]); }
    for(i=0;i<4;++i) {
        p=&g->world.player[i];
        put16(p->people); put16(p->land); put16(p->grain); put16(p->cash); put32(p->debt); put16(p->savings);
        put8(p->happy); put8(p->title);
        for(b=0;b<BUILDINGS;++b) put8(p->building[b]);
        put8(p->human); put8(p->persona);
        for(b=0;b<5;++b) for(k=0;k<5;++k) put8(p->history[b][k]);
    }
    put8(g->world.campaign_years); put8(g->world.last_event_year);
    for(i=0;i<ELECTORS;++i) put8(g->world.first_election.first[i]);
    for(i=0;i<ELECTORS;++i) put8(g->world.first_election.final[i]);
    for(i=0;i<PLAYERS;++i) put8(g->world.first_election.votes[i]);
    put8(g->world.first_election.candidates); put8(g->world.first_election.winners); put8(g->world.first_election.runoff);
    for(i=0;i<PLAYERS;++i) put16(g->world.first_totals[i]);
    for(i=0;i<PLAYERS;++i) put8(g->world.last_tactic[i]);
    put32(g->world.action_seed);
    put16(checksum(data,SAVE_SIZE-2));
}
U8 decode_save(const U8 *data, Game *g, U32 *generation)
{
    U8 i,b,k;
    U16 crc,size,legacy_debt,legacy_arrears;
    Player *p;
    if(data[0]!=0x4b || data[1]!=0x33 || data[2]!=0x53 || data[3]!=0x56) return IO_CORRUPT;
    if(data[4]<1 || data[4]>SAVE_VERSION) return IO_VERSION;
    size=(U16)data[5]|((U16)data[6]<<8);
    if(size!=(data[4]>=8 ? SAVE_SIZE : (data[4]>=5 ? BUILDING_SAVE_SIZE : (data[4]==4 ? FINANCE_SAVE_SIZE : (data[4]==3 ? DYNASTY_SAVE_SIZE : LEGACY_SAVE_SIZE))))) return IO_CORRUPT;
    crc=(U16)data[size-2]|((U16)data[size-1]<<8);
    if(checksum(data,size-2)!=crc) return IO_CORRUPT;
    cursor=(U8 *)data+5;
    get16();
    *generation=get32();
    memset(g,0,sizeof(*g));
    g->world.year=get8(); g->rng=get32();
    for(i=0;i<2;++i) { g->world.price[i]=get16(); g->world.supply[i]=get16(); g->world.demand[i]=get16(); }
    for(i=0;i<4;++i) {
        p=&g->world.player[i];
        p->people=get16(); p->land=get16(); p->grain=get16(); p->cash=get16();
        if(data[4]>=4) { p->debt=get32(); p->savings=get16(); }
        else {
            legacy_debt=get16(); legacy_arrears=get16();
            if(legacy_debt>MONEY_MAX || legacy_arrears>MONEY_MAX) return IO_CORRUPT;
            p->debt=(U32)legacy_debt+legacy_arrears;
        }
        p->happy=get8(); p->title=get8();
        for(b=0;b<(data[4]>=5 ? BUILDINGS : 4);++b) p->building[b]=get8();
        p->human=get8(); p->persona=get8();
        for(b=0;b<5;++b) for(k=0;k<5;++k) p->history[b][k]=get8();
    }
    if(data[4]>=3) {
        g->world.campaign_years=get8(); g->world.last_event_year=get8();
        for(i=0;i<ELECTORS;++i) g->world.first_election.first[i]=get8();
        for(i=0;i<ELECTORS;++i) g->world.first_election.final[i]=get8();
        for(i=0;i<PLAYERS;++i) g->world.first_election.votes[i]=get8();
        g->world.first_election.candidates=get8(); g->world.first_election.winners=get8(); g->world.first_election.runoff=get8();
        for(i=0;i<PLAYERS;++i) g->world.first_totals[i]=get16();
        if(data[4]>=8) for(i=0;i<PLAYERS;++i) g->world.last_tactic[i]=get8();
        if(data[4]>=8) g->world.action_seed=get32();
    } else {
        if(g->world.year<1 || g->world.year>31) return IO_CORRUPT;
        g->world.campaign_years=g->world.year==31 ? ELECTION_INTERVAL : YEARS;
        g->world.last_event_year=g->world.year-1;
    }
    if(data[4]<8) g->world.action_seed=tactic_seed(g->rng);
    return valid_game(g) ? IO_OK : IO_CORRUPT;
}

#ifdef __C64__
KaiserScratch kaiser_scratch;
#define buffer kaiser_scratch.saving.buffer
#define loaded kaiser_scratch.saving.loaded
#else
static U8 buffer[SAVE_SIZE];
static Game loaded;
#endif
static char names[2][7] = {"k3-1-a","k3-1-b"};
static U8 status[2];
static U32 generation[2];
static U8 read_save_file(const char *name)
{
    U8 err;
    U16 size=SAVE_SIZE;
    memset(buffer,0,SAVE_SIZE);
    err=disk_read(name,buffer,SAVE_SIZE);
    if(err==IO_CORRUPT) {
        memset(buffer,0,SAVE_SIZE);
        size=BUILDING_SAVE_SIZE;
        err=disk_read(name,buffer,size);
    }
    if(err==IO_CORRUPT) {
        memset(buffer,0,SAVE_SIZE);
        size=FINANCE_SAVE_SIZE;
        err=disk_read(name,buffer,size);
    }
    if(err==IO_CORRUPT) {
        memset(buffer,0,SAVE_SIZE);
        size=DYNASTY_SAVE_SIZE;
        err=disk_read(name,buffer,size);
    }
    if(err==IO_CORRUPT) {
        memset(buffer,0,SAVE_SIZE);
        size=LEGACY_SAVE_SIZE;
        err=disk_read(name,buffer,size);
    }
    if(!err && ((U16)buffer[5]|((U16)buffer[6]<<8))!=size) return IO_CORRUPT;
    return err;
}
static U8 inspect(U8 slot)
{
    U8 i;
    for(i=0;i<2;++i) {
        names[i][3]='1'+slot;
        generation[i]=0;
        status[i]=read_save_file(names[i]);
        if(!status[i]) status[i]=decode_save(buffer,&loaded,&generation[i]);
    }
    if(!status[0] && !status[1]) return generation[1]>generation[0] ? 1 : 0;
    if(!status[0]) return 0;
    if(!status[1]) return 1;
    return NONE;
}
U8 storage_load(U8 slot, Game *g)
{
    U8 current,err;
    U32 gen;
    if(slot>2) return IO_MISSING;
    current=inspect(slot);
    if(current==NONE) return status[0]!=IO_MISSING ? status[0] : status[1];
    err=read_save_file(names[current]);
    if(!err) err=decode_save(buffer,&loaded,&gen);
    if(!err) *g=loaded;
    return err;
}
U8 storage_save(U8 slot, const Game *g)
{
    U8 current,target,err;
    U32 gen,readgen;
    if(slot>2 || !valid_game(g)) return IO_CORRUPT;
    current=inspect(slot);
    /* Do not erase an unrecognized newer-format save. */
    if(status[0]==IO_VERSION || status[1]==IO_VERSION) return IO_VERSION;
    if(status[0]==IO_DEVICE || status[1]==IO_DEVICE) return IO_DEVICE;
    target=current==NONE ? 0 : 1-current;
    gen=current==NONE ? 1 : generation[current]+1;
    err=disk_remove(names[target]);
    if(err && err!=IO_MISSING) return err;
    encode_save(g,gen,buffer);
    err=disk_write(names[target],buffer,SAVE_SIZE);
    if(err) return err;
    err=disk_read(names[target],buffer,SAVE_SIZE);
    if(!err) err=decode_save(buffer,&loaded,&readgen);
    if(!err && (readgen!=gen || memcmp(g,&loaded,sizeof(*g)))) err=IO_WRITE;
    return err;
}
