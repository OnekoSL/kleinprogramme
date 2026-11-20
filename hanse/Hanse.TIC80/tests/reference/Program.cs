using Hanse.Engine;
using System.Text.Json;

var data=Stammdaten.Laden(Path.GetFullPath(args[0]));
// Modify only this process's reference data, never the source JSON or Windows saves.
foreach(var w in data.Waren.Values) { w.Verderblich=false; w.FrischeMonate=0; w.VerderbAnteil=0; }
var goods=data.Waren.Keys.ToArray(); var cities=data.Staedte.Keys.ToArray();
GameEngine New(int month=3,uint seed=2463534242) {
 var e=GameEngine.NeuesSpiel(data,autosave:_=>{});
 e.Stand.Startmonat=month; e.Stand.Zufallszustand=seed; return e;
}
void Ok((bool ok,string msg) r) { if(!r.ok) throw new Exception(r.msg); }
var prices=new List<object>(); var trips=new List<object>(); var months=new List<object>(); var sales=new List<object>();
foreach(int m in new[]{3,6,9,12}) {
 var e=New(m); for(int g=0;g<goods.Length;g++) foreach(int sat in new[]{0,1,149,599,600})
  prices.Add(new[]{m,g+1,sat,e.Preis(goods[g],sat)});
 for(int city=1;city<cities.Length;city++) foreach(int salt in new[]{1,50,100}) {
  e=New(m); e.Stand.Spieler.Geld=100000; Ok(e.KontorBauen(cities[city]));
  var q=e.FahrtVorschau(new("s1",cities[city],salt));
  trips.Add(new object[]{m,city+1,salt,q.Kosten,q.Warenmenge,Array.IndexOf(goods,q.Ware)+1,q.ErloesHeute,q.Risiko});
 }
 foreach(uint seed in new uint[]{1,32,12345,2463534242,uint.MaxValue}) {
  e=New(m,seed); e.Stand.Spieler.Geld=100000; Ok(e.KontorBauen("bergen"));
  e.Stand.KontorBestand["luebeck"]["rohfisch"]=1035;
  for(int i=0;i<3;i++) Ok(e.SchiffAussenden("s"+(i+1),"bergen",100));
  e.RundeBeenden();
  months.Add(new object[]{m,seed,e.Stand.Spieler.Geld,e.Stand.Runde,e.Stand.Zufallszustand,e.Stand.KontorBestand["luebeck"]["rohfisch"],e.Besitzwert(),e.Stand.Bankrott});
 }
 for(int g=0;g<goods.Length;g++) {
  e=New(m); e.Stand.KontorBestand["luebeck"][goods[g]]=850;
  var q=e.VerkaufVorschau(goods[g],850); Ok(e.WareVerkaufen(goods[g],850));
  sales.Add(new object[]{m,g+1,q.Erloes,e.Stand.Spieler.Geld,e.Stand.Saettigung[goods[g]]});
 }
}
// Force event branches with injected draws; production RNG remains compared above.
var events=new List<object>();
foreach(var draws in new[]{new[]{0.0,0.0},new[]{0.0,0.9,0.9},new[]{0.99}}) {
 int index=0; var e=GameEngine.NeuesSpiel(data,()=>draws[Math.Min(index++,draws.Length-1)],_=>{});
 e.Stand.Spieler.Geld=100000; Ok(e.KontorBauen("bergen")); Ok(e.SchiffAussenden("s1","bergen",100));
 e.RundeBeenden(); events.Add(new object[]{draws,e.Stand.KontorBestand["luebeck"]["rohfisch"],index});
}
var upgrades=new List<object>(); var purchases=new List<object>(); var assets=new List<object>();
var advancedTrips=new List<object>(); var advancedEvents=new List<object>(); var ranks=new List<object>();
for(int target=0;target<cities.Length;target++) {
 var e=New(); e.Stand.Spieler.Geld=1000000;
 if(target>0) Ok(e.KontorBauen(cities[target]));
 for(int level=1;level<=3;level++) {
  long cost=level<3?e.KontorAusbauKosten(cities[target]):0;
  upgrades.Add(new object[]{target+1,level,cost,e.KontorRestwert(cities[target]),e.Kapazitaet(cities[target])});
  if(level<3) Ok(e.KontorAusbauen(cities[target]));
 }
}
for(int level=1;level<=3;level++) for(int kind=0;kind<3;kind++) {
 var e=New(); e.Stand.Spieler.Geld=1000000;
 while(e.Stufe()<level) Ok(e.KontorAusbauen("luebeck"));
 var before=e.Stand.Spieler.Geld; var result=e.SchiffKaufen(data.Ausbau.Schiffe[kind].Id);
 purchases.Add(new object[]{level,kind+1,result.ok,before-e.Stand.Spieler.Geld,result.ok?e.Stand.Schiffe.Last().LadungMax:0});
}
for(int kind=0;kind<3;kind++) for(int guns=0;guns<=3;guns++) {
 var e=New(); e.Stand.Spieler.Geld=1000000; e.Stand.Schiffe[0].Typ=data.Ausbau.Schiffe[kind].Id;
 e.Stand.Schiffe[0].LadungMax=data.Ausbau.Schiffe[kind].Ladung; e.Stand.Schiffe[0].Geschuetze=guns;
 assets.Add(new object[]{kind+1,guns,e.SchiffRestwert("s1"),e.Besitzwert()});
 foreach(double final in new[]{0.998,0.9999}) {
  var draws=new[]{0.0,0.9,final}; int n=0;
  var pirate=new GameEngine(data,e.Stand,()=>draws[Math.Min(n++,2)],_=>{});
  Ok(pirate.KontorBauen("bergen")); Ok(pirate.SchiffAussenden("s1","bergen",data.Ausbau.Schiffe[kind].Ladung)); pirate.RundeBeenden();
  advancedEvents.Add(new object[]{kind+1,guns,final,pirate.Stand.KontorBestand["luebeck"]["rohfisch"],n});
  // Restore the initial reference instance for the next injected case.
  e=New(); e.Stand.Spieler.Geld=1000000; e.Stand.Schiffe[0].Typ=data.Ausbau.Schiffe[kind].Id;
  e.Stand.Schiffe[0].LadungMax=data.Ausbau.Schiffe[kind].Ladung; e.Stand.Schiffe[0].Geschuetze=guns;
 }
}
foreach(int month in new[]{3,6,9,12}) for(int target=1;target<cities.Length;target++) for(int kind=0;kind<3;kind++) for(int level=1;level<=3;level++) {
 var e=New(month); e.Stand.Spieler.Geld=1000000; Ok(e.KontorBauen(cities[target]));
 while(e.Stufe(cities[target])<level) Ok(e.KontorAusbauen(cities[target]));
 e.Stand.Schiffe[0].Typ=data.Ausbau.Schiffe[kind].Id; e.Stand.Schiffe[0].LadungMax=data.Ausbau.Schiffe[kind].Ladung;
 foreach(bool manufacture in level==3?new[]{false,true}:new[]{false}) {
  var q=e.FahrtVorschau(new("s1",cities[target],e.Stand.Schiffe[0].LadungMax,manufacture));
  advancedTrips.Add(new object[]{month,target+1,kind+1,level,manufacture,q.Kosten,q.Warenmenge,Array.IndexOf(goods,q.Ware)+1,q.ErloesHeute});
 }
}
foreach(long value in new long[]{-1,19999,20000,74999,75000,199999,200000,499999,500000,999999,1000000}) {
 var e=New(); ranks.Add(new object[]{value,GameEngine.RangName(e.RangFuer(value))});
}
Console.WriteLine(JsonSerializer.Serialize(new{prices,trips,months,sales,events,upgrades,purchases,assets,advancedTrips,advancedEvents,ranks}));
