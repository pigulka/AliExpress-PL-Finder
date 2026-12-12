using System.Linq;
using System;
using System.IO;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using Amlet3D;
internal static class AlphaTests {
 static void Eq(string expected,string actual) { if(expected!=actual) throw new Exception("Expected "+expected+" got "+actual); }
 [STAThread]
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
  Eq("ESP32-S3 development board USB-C 16MB 8MB PSRAM",SmartSearch.Build(new SearchEntry {term=" ESP32-S3 ",smart=true,kind="development board",requirements="USB-C  16MB 8MB PSRAM"}));
  Eq("ESP32 module",SmartSearch.Build(new SearchEntry {term="ESP32 module",smart=true,kind="module"}));
  Eq("ESP32 bare PCB",SmartSearch.Build(new SearchEntry {term="ESP32",smart=true,kind="bare PCB"}));
  Eq("ESP32  module",SmartSearch.Build(new SearchEntry {term="ESP32  module",smart=false,kind="chip"}));
  Eq("ESP32",SmartSearch.Build(new SearchEntry {term="ESP32",smart=true,kind="invalid"}));
  Eq("",SmartSearch.Build(new SearchEntry {term="  ",smart=true,kind="module"}));
  Eq(baseline,SearchUrl.Build(new SearchEntry {term="esp32",smart=false,kind="chip",requirements="USB-C"}));
  var smart = new SearchEntry {term="ESP32",smart=true,kind="module",requirements="3.3V",code="PL",sort="price_asc"};
  Eq("https://pl.aliexpress.com/w/wholesale-ESP32%20module%203.3V.html?g=y&SearchText=ESP32%20module%203.3V&sortType=price_asc&shpf_co=PL",SearchUrl.Build(smart));
  Eq(SearchUrl.Build(smart),SearchUrl.Build(json.Deserialize<SearchEntry>(json.Serialize(smart))));
  Eq("False",legacy.smart.ToString());
  Eq("ESP32 display module",SmartSearch.Build(new SearchEntry {term="ESP32 display",smart=true,kind="display module"}));
  Eq("pl",UiLanguage.Resolve(null,"pl"));
  Eq("en",UiLanguage.Resolve(null,"de"));
  Eq("en",UiLanguage.Resolve("en","pl"));
  Eq("pl",UiLanguage.Resolve("pl","en"));
  Eq("en",UiLanguage.Resolve("invalid","en"));
  Eq("Poland",UiLanguage.Translate("Polska","en"));
  Eq("Polska",UiLanguage.Translate("Polska","pl"));
  Eq("Development board",UiLanguage.Translate("Płytka deweloperska","en"));
  Eq("ESP32-S3",UiLanguage.Translate("ESP32-S3","en"));
  Eq(null,old.language);
  old.language="en";
  Eq("en",json.Deserialize<SearchData>(json.Serialize(old)).language);
  Eq(SearchUrl.Build(smart),SearchUrl.Build(json.Deserialize<SearchEntry>(json.Serialize(smart))));
  Eq(baseline+"&selectedSwitches=filterCode%3AeliteFilter",SearchUrl.Build(new SearchEntry {term="esp32",elite=true}));
  Eq(baseline+"&selectedSwitches=filterCode%3A4StarRating",SearchUrl.Build(new SearchEntry {term="esp32",rating4=true}));
  var both = new SearchEntry {term="esp32",elite=true,rating4=true,free=true,sort="price_asc",code="PL"};
  Eq(baseline+"&sortType=price_asc&selectedSwitches=filterCode%3Afreeshipping%2CfilterCode%3AeliteFilter%2CfilterCode%3A4StarRating&shpf_co=PL",SearchUrl.Build(both));
  Eq("4",Finder.CountFilters(both).ToString());
  Eq(SearchUrl.Build(both),SearchUrl.Build(json.Deserialize<SearchEntry>(json.Serialize(both))));
  Eq("False",legacy.elite.ToString());
  Eq("False",legacy.rating4.ToString());
  Eq("★★★★ & up",UiLanguage.Translate("★★★★ i więcej","en"));
  Eq("Elite -5%",UiLanguage.Translate("Elite -5%","en"));
  Eq("False",Finder.Same(both,new SearchEntry {term="esp32",rating4=true,free=true,sort="price_asc",code="PL"}).ToString());
  Eq("1",Finder.Prepend(new List<SearchEntry>{both},both,50).Count.ToString());
  var entries=new List<SearchEntry>();
  for(int i=0;i<60;i++) entries=Finder.Prepend(entries,new SearchEntry{term="item"+i,code="PL"},50);
  Eq("50",entries.Count.ToString()); Eq("item59",entries[0].term);
  string folder=Path.Combine(Path.GetTempPath(),"PLFinderTests-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(folder);
  string file=Path.Combine(folder,"searches.json");
  try {
   // Rzeczywisty odczyt starego JSON, atomowy zapis, kopia oraz ochrona uszkodzonych danych.
   string original=json.Serialize(old);
   File.WriteAllText(file,original);
   using(var form=new Finder(file,true)) {
    form.LoadData();
    Eq("True",form.SaveData().ToString());
    Eq(original,File.ReadAllText(file+".bak"));
    var roundtrip=json.Deserialize<SearchData>(File.ReadAllText(file));
    Eq("RS232",roundtrip.history[0].term);
    Eq("ESP32",roundtrip.favorites[0].term);
    Eq("en",roundtrip.language);
    // Test kontrolek bez uruchamiania przeglądarki.
    form.ApplyFilters(both);
    form.ApplyLanguage("en");
    var current=form.ReadFilters(); current.term=both.term;
    Eq(SearchUrl.Build(both),SearchUrl.Build(current));
    form.ApplyLanguage("pl");
    current=form.ReadFilters(); current.term=both.term;
    Eq(SearchUrl.Build(both),SearchUrl.Build(current));
    form.SetSmartExpanded(false); form.SetExpanded(false); int compact=form.ClientSize.Height;
    form.SetSmartExpanded(true); form.SetExpanded(true);
    Eq("True",(form.ClientSize.Height>compact).ToString());
    form.SetSmartExpanded(false); form.SetExpanded(false);
    Eq(compact.ToString(),form.ClientSize.Height.ToString());
   }
   File.WriteAllText(file,"{broken");
   using(var form=new Finder(file,true)) {
    form.LoadData();
    Eq("False",form.SaveData().ToString());
    Eq("{broken",File.ReadAllText(file));
   }
  } finally { Directory.Delete(folder,true); }
  Eq("classic",Themes.Normalize(null).id);
  Eq("classic",Themes.Normalize(new ThemeSettings{id="unknown"}).id);
  Eq("#176B91",Themes.Normalize(new ThemeSettings{id="custom",header="bad"}).header);
  var custom=Themes.Normalize(new ThemeSettings{id="custom",header="#FF4747",background="#FFF5EF",panel="#FFFFFF",action="#FF6600",text="#FFFFFF"});
  Eq("#FF4747",custom.header); Eq("#FF6600",custom.action);
  Eq("#000000",Themes.Hex(Themes.Ink(System.Drawing.Color.White,"#FFFFFF")));
  Eq("#FFFFFF",Themes.Hex(Themes.Ink(System.Drawing.Color.Black,null)));
  Eq("True",(Themes.Contrast(Themes.RGB(custom.action),Themes.Ink(Themes.RGB(custom.action),null))>=4.5).ToString());
  old.theme=custom;
  Eq("#FF6600",json.Deserialize<SearchData>(json.Serialize(old)).theme.action);
  using(var form=new Finder(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"),"searches.json"),true)) {
   form.ApplyFilters(both);
   form.ApplyTheme(custom);
   var current=form.ReadFilters(); current.term=both.term;
   Eq(SearchUrl.Build(both),SearchUrl.Build(current));
   form.ApplyTheme(Themes.Preset("classic"));
   Eq("#151D26",Themes.Hex(form.BackColor));
  }
  Eq("Custom theme",UiLanguage.Translate("Własny motyw","en"));
  // Dokładny schemat starszych danych: brak języka, motywu i Smart Search.
  var v15=json.Deserialize<SearchData>("{\"settings\":{\"code\":\"EU\",\"fast\":true,\"sort\":\"price_asc\"},\"history\":[{\"term\":\"ESP32\",\"code\":\"PL\",\"choice\":true}],\"favorites\":[{\"term\":\"RS232\",\"code\":\"EU\"}]}");
  Eq("classic",Themes.Normalize(v15.theme).id);
  Eq("False",v15.settings.smart.ToString());
  Eq("EU",v15.settings.code);
  var v16=json.Deserialize<SearchData>(json.Serialize(v15));
  Eq(SearchUrl.Build(v15.history[0]),SearchUrl.Build(v16.history[0]));
  Eq("RS232",v16.favorites[0].term);
#if STORE_RELEASE
  Eq(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"amlet3D","PLFinder","searches.json"),Finder.DataPath());
#else
  Eq("True",Finder.DataPath().EndsWith(System.IO.Path.Combine("PLFinder_RC16","searches.json")).ToString());
#endif
  string rc2dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
  try {
   Directory.CreateDirectory(rc2dir);
   string rc2file=Path.Combine(rc2dir,"searches.json");
   File.WriteAllText(rc2file,json.Serialize(v15));
   using(var form=new Finder(rc2file,true)) {
    form.LoadData(); form.ApplyFilters(both);
    Eq("1",form.Controls.OfType<ComboBox>().Count().ToString()); // Only warehouse remains on main form. 
    Eq("True",form.CommitSettings("en",custom).ToString());
    Eq("en",form.CurrentLanguage);
    var settings=json.Deserialize<SearchData>(File.ReadAllText(rc2file));
    Eq("en",settings.language);
    Eq("#FF6600",settings.theme.action);
    Eq("RS232",settings.favorites[0].term);
    var current=form.ReadFilters(); current.term=both.term;
    Eq(SearchUrl.Build(both),SearchUrl.Build(current));
    Eq("True",form.CommitSettings("pl",Themes.Preset("classic")).ToString());
    Eq("pl",form.CurrentLanguage);
   }
   File.WriteAllText(rc2file,"{broken");
   using(var form=new Finder(rc2file,true)) {
    form.LoadData(); form.ApplyLanguage("pl");
    Eq("False",form.CommitSettings("en",custom).ToString());
    Eq("pl",form.CurrentLanguage);
    Eq("{broken",File.ReadAllText(rc2file));
   }
  } finally { Directory.Delete(rc2dir,true); }
  string migrationDir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
  try {
   Directory.CreateDirectory(migrationDir);
   string migrationFile=Path.Combine(migrationDir,"searches.json");
   string legacyJson="{\"settings\":{\"code\":\"EU\",\"fast\":true,\"sort\":\"price_asc\"},\"history\":[{\"term\":\"ESP32\",\"code\":\"PL\",\"choice\":true}],\"favorites\":[{\"term\":\"RS232\",\"code\":\"EU\"}]}";
   File.WriteAllText(migrationFile,legacyJson);
   using(var form=new Finder(migrationFile,true)) {
    form.LoadData(); form.ApplyFilters(v15.settings);
    Eq("True",form.CommitSettings("en",Themes.Preset("classic")).ToString());
    Eq(legacyJson,File.ReadAllText(migrationFile+".bak"));
    var migrated=json.Deserialize<SearchData>(File.ReadAllText(migrationFile));
    Eq("ESP32",migrated.history[0].term);
    Eq("RS232",migrated.favorites[0].term);
    Eq("EU",migrated.settings.code);
    Eq("True",migrated.settings.fast.ToString());
    Eq("price_asc",migrated.settings.sort);
    Eq("classic",migrated.theme.id);
   }
  } finally { Directory.Delete(migrationDir,true); }
  Console.WriteLine("PASS: baseline 97 checks plus 8 final migration checks");
 }
}