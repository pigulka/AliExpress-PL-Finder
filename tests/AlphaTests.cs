using System;
using System.Web.Script.Serialization;
using Amlet3D;
internal static class AlphaTests {
 static void Eq(string expected,string actual) { if(expected!=actual) throw new Exception("Expected "+expected+" got "+actual); }
 public static void Main() {
  const string baseline="https://pl.aliexpress.com/w/wholesale-esp32.html?g=y&SearchText=esp32";
  Eq(baseline,SearchUrl.Build(new SearchEntry {term="esp32",code=""}));
  Eq(baseline+"&shpf_co=EU",SearchUrl.Build(new SearchEntry {term="esp32",code="EU"}));
  Eq(baseline+"&sortType=price_asc&selectedSwitches=filterCode%3Afreeshipping%2CfilterCode%3Ashipfrom%2CfilterCode%3Achoice_atm&shpf_co=EU",SearchUrl.Build(new SearchEntry {term="esp32",code="EU",sort="price_asc",free=true,fast=true,choice=true}));
  Eq(baseline+"&selectedSwitches=filterCode%3Abigsale%2CfilterCode%3AdirectDiscount",SearchUrl.Build(new SearchEntry {term="esp32",discount=true,superprice=true}));
  Eq(baseline+"&sortType=price_desc",SearchUrl.Build(new SearchEntry {term="esp32",sort="price_desc"}));
  Eq(baseline+"&sortType=total_tranpro_desc",SearchUrl.Build(new SearchEntry {term="esp32",sort="total_tranpro_desc"}));
  var json=new JavaScriptSerializer();
  var legacy=json.Deserialize<SearchEntry>("{\"term\":\"esp32\",\"code\":\"PL\"}");
  Eq(baseline+"&shpf_co=PL",SearchUrl.Build(legacy));
  var saved=new SearchEntry {term="esp32",code="EU",fast=true,free=true,choice=true,discount=true,superprice=true,sort="price_desc"};
  Eq(SearchUrl.Build(saved),SearchUrl.Build(json.Deserialize<SearchEntry>(json.Serialize(saved))));
  Eq("https://pl.aliexpress.com/w/wholesale-a%26b%20%2F%20%C5%82.html?g=y&SearchText=a%26b%20%2F%20%C5%82",SearchUrl.Build(new SearchEntry{term="a&b / ł"}));
  // Pełna struktura JSON V1.4, bez nowych pól.
  var old=json.Deserialize<SearchData>("{\"history\":[{\"term\":\"RS232\",\"code\":\"PL\"}],\"favorites\":[{\"term\":\"ESP32\",\"code\":\"SK\"}]}");
  if(old.settings!=null || old.history.Count!=1 || old.favorites.Count!=1 || old.history[0].fast || old.favorites[0].code!="SK") throw new Exception("Legacy data lost");
  old.settings=saved;
  var restored=json.Deserialize<SearchData>(json.Serialize(old));
  Eq(SearchUrl.Build(saved),SearchUrl.Build(restored.settings));
  Eq("RS232",restored.history[0].term); Eq("SK",restored.favorites[0].code);
  Eq("6",Finder.CountFilters(saved).ToString()); Eq("0",Finder.CountFilters(legacy).ToString());
  foreach(string code in new[]{"BE","UK","TR","CN"}) Eq(baseline+"&shpf_co="+code,SearchUrl.Build(new SearchEntry{term="esp32",code=code}));
  Console.WriteLine("PASS: 20 URL, JSON, legacy and filter count checks");
 }
}