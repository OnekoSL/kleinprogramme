#include "study-common.c"

int main(int argc,char**argv) {
    static U32 seeds[10000];U8 p[4];Run base,variant;
    unsigned n=0,si,code,x,i,k,ph,counts[3],distinct,campaigns=0,cfcount=0;
    const char* names[]={"points","people","happy","cash","savings","debt","underfed","hungry","overlimit","forced","village_food","village_people","palace_points","church_happy","treasury","food","citizens","builder","realm","deficit","normal_sum","ration120","full120","missed120"};
    const char* action_names[]={"phases","active","fees","damage","incoming","leader","debt_gate","food_gate","reserve_gate","counterable","counters"};
    char path[512];unsigned long seed;int mode;FILE*f;
    if(argc!=4)return 1;mode=atoi(argv[3]);disable_actions=mode==2;
    f=fopen(argv[1],"r");if(!f)return 1;
    while(fscanf(f,"%lu",&seed)==1){if(n==10000 || !seed)return 1;for(i=0;i<n;i++)if(seeds[i]==seed)return 1;seeds[n++]=(U32)seed;}
    fclose(f);if(!n)return 1;
    snprintf(path,sizeof(path),"%splayers.csv",argv[2]);f=fopen(path,"r");if(f)return 1;players=fopen(path,"w");
    snprintf(path,sizeof(path),"%sbuildings.csv",argv[2]);buildings=fopen(path,"w");
    snprintf(path,sizeof(path),"%scounterfactual.csv",argv[2]);pairs=fopen(path,"w");
    if(mode!=1){snprintf(path,sizeof(path),"%seconomic-trace.bin",argv[2]);trace=fopen(path,"wb");if(!trace)return 1;}
    if(!players||!buildings||!pairs)return 1;
    fputs("study,seed_index,seed,composition,seat,persona,win30,win60,dynasty_top",players);
    for(ph=1;ph<=2;ph++)for(k=0;k<24;k++)fprintf(players,",%s%u",names[k],ph);
    for(ph=1;ph<=2;ph++) {
        for(k=0;k<11;k++)fprintf(players,",%s%u",action_names[k],ph);
        for(k=0;k<4;k++)fprintf(players,",choice%u_%u,funded%u_%u",ph,k,ph,k);
        for(k=0;k<5;k++)fprintf(players,",result%u_%u",ph,k);
    }
    fputc('\n',players);
    fputs("study,seed_index,composition,seat,persona,building,first_year,last_year,built1,held1,level1,spent1,upkeep1,built2,held2,level2,spent2,upkeep2\n",buildings);
    fputs("seed_index,seed,composition,seat,persona,delta_win30,delta_win60,delta_points30,delta_points60,delta_hunger,delta_forced,delta_incoming,delta_fees,delta_people60,base_first_mask,pass_first_mask\n",pairs);
    for(si=0;si<n;si++)for(code=0;code<81;code++) {
        x=code;memset(counts,0,sizeof(counts));
        for(i=0;i<4;i++){p[i]=x%3;x/=3;counts[p[i]]++;}
        distinct=(counts[0]>0)+(counts[1]>0)+(counts[2]>0);
        if(distinct!=3 && distinct!=1 && !(distinct==2 && counts[0]!=1 && counts[1]!=1 && counts[2]!=1))continue;
        run(seeds[si],p,-1,-1,0,&base);campaigns++;
        emit(distinct==3?"mixed":(distinct==2?"duel":"homogeneous"),si,seeds[si],code,p,&base);
        if(mode==1 && distinct==3)for(i=0;i<4;i++) {
            const Stats*a=&base.p[i];const Stats*z;
            run(seeds[si],p,i,-1,0,&variant);z=&variant.p[i];cfcount++;
            fprintf(pairs,"%u,%lu,%u,%u,%u,%.9f,%.9f,%d,%d,%d,%d,%d,%d,%d,%u,%u\n",si,(unsigned long)seeds[si],code,i,p[i],
                z->win[0]-a->win[0],z->win[1]-a->win[1],(int)z->points[0]-(int)a->points[0],(int)z->points[1]-(int)a->points[1],
                (int)(z->hungry[0]+z->hungry[1])-(int)(a->hungry[0]+a->hungry[1]),
                (int)(z->forced[0]+z->forced[1])-(int)(a->forced[0]+a->forced[1]),
                (int)(z->incoming[0]+z->incoming[1])-(int)(a->incoming[0]+a->incoming[1]),
                (int)(z->fees[0]+z->fees[1])-(int)(a->fees[0]+a->fees[1]),
                (int)z->people[1]-(int)a->people[1],base.first_mask,variant.first_mask);
        }
    }
    fclose(players);fclose(buildings);fclose(pairs);if(trace)fclose(trace);
    printf("PASS seeds=%u baseline=%u focal_pass=%u\n",n,campaigns,cfcount);return 0;
}
