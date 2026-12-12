using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Reflection;

[assembly: AssemblyTitle("amlet3D PL Finder")]
[assembly: AssemblyCompany("amlet3D")]
[assembly: AssemblyProduct("amlet3D PL Finder")]
[assembly: AssemblyVersion("1.6.0.0")]
[assembly: AssemblyFileVersion("1.6.0.0")]

namespace Amlet3D {
    // Zachowanie nazw pól zapewnia zgodność z JSON z wersji PowerShell.
    public sealed class SearchEntry {
        public string term { get; set; }
        public string code { get; set; }
        // Brak nowych pól w JSON V1.4 oznacza brak filtrów.
        public bool fast { get; set; }
        public bool choice { get; set; }
        public bool free { get; set; }
        public bool discount { get; set; }
        public bool superprice { get; set; }
        public string sort { get; set; }
        public bool smart { get; set; }
        public string kind { get; set; }
        public string requirements { get; set; }
    }
    public sealed class SearchData {
        // Ustawienia ostatniej sesji; starszy JSON nie musi zawierać tego pola.
        public SearchEntry settings { get; set; }
        public List<SearchEntry> history { get; set; }
        public List<SearchEntry> favorites { get; set; }
        public SearchData() { history = new List<SearchEntry>(); favorites = new List<SearchEntry>(); }
    }
    // Lokalny katalog: stabilne klucze niezależne od etykiet interfejsu.
    internal static class SmartSearch {
        internal static readonly string[] Names = { "Dowolny", "Płytka deweloperska", "Moduł elektroniczny", "Płytka PCB bez elementów", "Układ scalony", "Płytka rozszerzeń", "Wyświetlacz", "Obudowa", "Zestaw", "Złącze", "Czujnik", "Adapter" };
        internal static readonly string[] Kinds = { "", "development board", "module", "bare PCB", "chip", "expansion board", "display module", "enclosure", "starter kit", "connector", "sensor", "adapter" };
        internal static string Normalize(string value) { return Regex.Replace(value ?? "", @"\s+", " ").Trim(); }
        internal static string NormalizeKind(string kind) { return Kinds.Contains(kind) ? kind : ""; }
        internal static string Build(SearchEntry e) {
            // Tryb zwykły zachowuje dokładnie dotychczasowe zachowanie URL.
            if (!e.smart) return e.term;
            string term = Normalize(e.term);
            if (term.Length == 0) return "";
            string kind = NormalizeKind(e.kind);
            var words = new List<string>(term.Split(' '));
            Append(words, kind);
            Append(words, Normalize(e.requirements));
            return String.Join(" ", words);
        }
        // Usuwamy tylko powtórzenia całych fraz lub przylegające powtórzenia.
        // Nie usuwamy globalnie tokenów: 16MB Flash 8MB PSRAM i podobne
        // oznaczenia muszą pozostać bez zmiany znaczenia.
        static void Append(List<string> words, string value) {
            if (String.IsNullOrEmpty(value)) return;
            var extra = value.Split(' ');
            for (int i = 0; i <= words.Count - extra.Length; i++) {
                if (words.Skip(i).Take(extra.Length).SequenceEqual(extra, StringComparer.OrdinalIgnoreCase)) return;
            }
            int overlap = Math.Min(words.Count, extra.Length);
            while (overlap > 0 && !words.Skip(words.Count - overlap).SequenceEqual(extra.Take(overlap), StringComparer.OrdinalIgnoreCase)) overlap--;
            words.AddRange(extra.Skip(overlap));
        }
    }
    internal static class SearchUrl {
        internal static readonly string[] Sorts = { "", "price_asc", "price_desc", "total_tranpro_desc" };
        internal static string NormalizeSort(string sort) { return Sorts.Contains(sort) ? sort : ""; }
        internal static string Build(SearchEntry e) {
            // Adres polskiego sklepu; tekst kodowany osobno w ścieżce i zapytaniu.
            string term = Uri.EscapeDataString(SmartSearch.Build(e));
            string url = "https://pl.aliexpress.com/w/wholesale-" + term + ".html?g=y&SearchText=" + term;
            string sort = NormalizeSort(e.sort);
            if (sort.Length != 0) url += "&sortType=" + sort;
            var switches = new List<string>();
            if (e.free) switches.Add("filterCode:freeshipping");
            if (e.fast) switches.Add("filterCode:shipfrom");
            if (e.choice) switches.Add("filterCode:choice_atm");
            if (e.discount) switches.Add("filterCode:bigsale");
            if (e.superprice) switches.Add("filterCode:directDiscount");
            if (switches.Count > 0) url += "&selectedSwitches=" + Uri.EscapeDataString(String.Join(",", switches));
            // EU potwierdzone. Kody poszczególnych krajów wymagają testu w przeglądarce.
            if (!String.IsNullOrEmpty(e.code)) url += "&shpf_co=" + Uri.EscapeDataString(e.code);
            return url;
        }
    }
    internal static class Program {
        [STAThread]
        static void Main() {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Finder());
        }
    }
    internal sealed class Finder : Form {
        static readonly string[] Names = { "Polska", "Czechy", "Niemcy", "Słowacja", "Hiszpania", "Francja", "Włochy", "Unia Europejska", "Belgia", "Wielka Brytania", "Turcja", "Chiny", "Wszystkie" };
        static readonly string[] Codes = { "PL", "CZ", "DE", "SK", "ES", "FR", "IT", "EU", "BE", "UK", "TR", "CN", "" };
        static readonly Color Orange = ColorTranslator.FromHtml("#176B91"), Dark = ColorTranslator.FromHtml("#151D26"), Field = ColorTranslator.FromHtml("#263544");
        readonly TextBox query;
        readonly TextBox requirements, preview;
        readonly ComboBox kind;
        readonly Panel smartPanel;
        readonly Button smartToggle;
        readonly Label countryLabel;
        readonly CheckBox smartEnabled;
        bool smartExpanded;
        readonly ComboBox country;
        readonly ComboBox sort;
        readonly CheckBox fast, choice, free, discount, superprice;
        readonly Panel advanced;
        readonly Button toggle, search;
        readonly Button[] actions;
        readonly Label note;
        bool expanded;
        readonly string file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "amlet3D", "PLFinder_Alpha16", "searches.json");
        readonly JavaScriptSerializer json = new JavaScriptSerializer();
        SearchData data = new SearchData();
        bool storageReadable = true;
        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        public Finder() {
            Text = "amlet3D PL Finder 1.6 ALPHA 1";
            Font = new Font("Segoe UI", 10);
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(340, 366);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            BackColor = Dark; ForeColor = Color.WhiteSmoke; TopMost = true;
            Label title = Put(new Label(), "amlet3D PL Finder", 0, 0, 242, 38);
            title.Font = new Font("Segoe UI", 14, FontStyle.Bold); title.BackColor = Orange;
            title.ForeColor = Color.White; title.TextAlign = ContentAlignment.MiddleCenter;
            Label logo = Put(new Label(), "amlet3D", 242, 0, 98, 38);
            logo.Font = new Font("Segoe UI", 11, FontStyle.Bold); logo.BackColor = ColorTranslator.FromHtml("#124B68");
            logo.ForeColor = Color.White; logo.TextAlign = ContentAlignment.MiddleCenter;
            CheckBox pin = Put(new CheckBox(), "Na wierzchu", 12, 43, 200, 24);
            pin.Checked = true; pin.CheckedChanged += delegate { TopMost = pin.Checked; };
            Put(new Label(), "Szukany produkt", 12, 75, 310, 20);
            query = Put(new TextBox(), "", 12, 98, 316, 28); query.BackColor = Field; query.ForeColor = ForeColor;
            smartToggle = MakeButton("Smart Search  ▼", 12, 135, 316, 29, Field);
            smartPanel = new Panel { BackColor = Field };
            smartPanel.SetBounds(12, 169, 316, 169); Controls.Add(smartPanel);
            smartEnabled = new CheckBox { Text = "Włącz precyzyjne wyszukiwanie", ForeColor = ForeColor };
            smartEnabled.SetBounds(8, 4, 300, 24); smartPanel.Controls.Add(smartEnabled);
            var kindLabel = new Label { Text = "Rodzaj produktu", ForeColor = ForeColor };
            kindLabel.SetBounds(8, 31, 300, 20); smartPanel.Controls.Add(kindLabel);
            kind = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            kind.SetBounds(8, 53, 300, 28); kind.Items.AddRange(SmartSearch.Names); kind.SelectedIndex = 0; smartPanel.Controls.Add(kind);
            var reqLabel = new Label { Text = "Dodatkowe wymagania", ForeColor = ForeColor };
            reqLabel.SetBounds(8, 84, 300, 20); smartPanel.Controls.Add(reqLabel);
            requirements = new TextBox { BackColor = Dark, ForeColor = ForeColor };
            requirements.SetBounds(8, 105, 300, 25); smartPanel.Controls.Add(requirements);
            var previewLabel = new Label { Text = "Podgląd frazy", ForeColor = ForeColor };
            previewLabel.SetBounds(8, 132, 300, 18); smartPanel.Controls.Add(previewLabel);
            preview = new TextBox { ReadOnly = true, BackColor = Dark, ForeColor = ForeColor, TabStop = false };
            preview.SetBounds(8, 151, 300, 25); smartPanel.Controls.Add(preview);
            smartPanel.Height = 184;
            countryLabel = Put(new Label(), "Magazyn wysyłkowy", 12, 135, 310, 20);
            country = Put(new ComboBox(), "", 12, 158, 316, 28);
            country.DropDownStyle = ComboBoxStyle.DropDownList; country.Items.AddRange(Names); country.SelectedIndex = 0;
            toggle = MakeButton("Dodatkowe filtry  ▼", 12, 193, 316, 29, Field);
            toggle.Click += delegate { SetExpanded(!expanded); };
            advanced = new Panel { BackColor = Field };
            advanced.SetBounds(12, 227, 316, 146); Controls.Add(advanced);
            fast = Filter("Szybko i za darmo", 8, 6, 166);
            choice = Filter("Choice", 179, 6, 127);
            free = Filter("Darmowa dostawa", 8, 33, 166);
            discount = Filter("Zniżka", 179, 33, 127);
            superprice = Filter("Supercena", 8, 60, 166);
            Label sortLabel = new Label { Text = "Sortowanie", ForeColor = ForeColor };
            sortLabel.SetBounds(8, 87, 110, 22); advanced.Controls.Add(sortLabel);
            sort = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            sort.Items.AddRange(new[] { "Najlepsze dopasowanie", "Cena rosnąco", "Cena malejąco", "Liczba zamówień" });
            sort.SelectedIndex = 0; sort.SetBounds(8, 110, 192, 28); advanced.Controls.Add(sort);
            Button reset = new Button { Text = "Resetuj", FlatStyle = FlatStyle.Flat, ForeColor = ForeColor, BackColor = Dark };
            reset.SetBounds(208, 110, 100, 28); advanced.Controls.Add(reset);
            reset.Click += delegate { fast.Checked = choice.Checked = free.Checked = discount.Checked = superprice.Checked = false; sort.SelectedIndex = 0; country.SelectedIndex = 0; };
            search = MakeButton("Szukaj na AliExpress", 12, 230, 316, 36, Orange);
            search.Click += delegate { Search(); }; AcceptButton = search;
            actions = new[] { MakeButton("★ Zapisz", 12, 274, 100, 32, Field), MakeButton("Ulubione", 120, 274, 100, 32, Field), MakeButton("Historia", 228, 274, 100, 32, Field) };
            actions[0].Click += delegate { SaveFavorite(); };
            actions[1].Click += delegate { ShowSaved(true); };
            actions[2].Click += delegate { ShowSaved(false); };
            note = Put(new Label(), "Niezależna aplikacja. AliExpress może\n pominąć filtry. Sprawdź ofertę.".Replace("\n ", "\n"), 12, 314, 316, 43);
            note.ForeColor = Color.Silver;
            foreach (CheckBox c in new[] { fast, choice, free, discount, superprice }) c.CheckedChanged += delegate { UpdateFilterCount(); };
            sort.SelectedIndexChanged += delegate { UpdateFilterCount(); };
            smartToggle.Click += delegate { SetSmartExpanded(!smartExpanded); };
            smartEnabled.CheckedChanged += delegate { UpdateSmart(); };
            kind.SelectedIndexChanged += delegate { UpdateSmart(); };
            requirements.TextChanged += delegate { UpdateSmart(); };
            query.TextChanged += delegate { UpdateSmart(); };
            SetSmartExpanded(false);
            FormClosing += delegate { if (storageReadable) { data.settings = ReadFilters(); SaveData(); } };
            Shown += delegate { SetExpanded(expanded); int orange = 0x00916B17, white = 0x00FFFFFF;
                try { DwmSetWindowAttribute(Handle, 35, ref orange, 4); DwmSetWindowAttribute(Handle, 36, ref white, 4); } catch (Exception) { }
                LoadData(); if (data.settings != null) ApplyFilters(data.settings); query.Focus();
            };
        }
        CheckBox Filter(string title, int x, int y, int width) {
            var c = new CheckBox { Text = title, ForeColor = ForeColor };
            c.SetBounds(x, y, width, 25); advanced.Controls.Add(c); return c;
        }
        // Używamy aktualnych wymiarów kontrolek, także po skalowaniu DPI.
        void UpdateSmart() {
            kind.Enabled = requirements.Enabled = smartEnabled.Checked;
            preview.Text = SmartSearch.Build(new SearchEntry { term = query.Text.Trim(), smart = smartEnabled.Checked, kind = SmartSearch.Kinds[Math.Max(0, kind.SelectedIndex)], requirements = requirements.Text });
            smartToggle.Text = "Smart Search" + (smartEnabled.Checked ? " (ON)" : "") + (smartExpanded ? "  ▲" : "  ▼");
        }
        void SetSmartExpanded(bool value) {
            smartExpanded = value;
            smartPanel.Visible = value;
            UpdateSmart();
            SetExpanded(expanded);
        }
        void SetExpanded(bool value) {
            expanded = value;
            advanced.Visible = value;
            UpdateFilterCount();
            int gap = Math.Max(1, toggle.Height / 4);
            // Przeliczamy pozycje z aktualnych wymiarów, także po zmianie DPI.
            smartPanel.Top = smartToggle.Bottom + gap;
            countryLabel.Top = (smartExpanded ? smartPanel.Bottom : smartToggle.Bottom) + gap;
            country.Top = countryLabel.Bottom + Math.Max(1, gap / 2);
            toggle.Top = country.Bottom + gap;
            advanced.Top = toggle.Bottom + gap;
            search.Top = value ? advanced.Bottom + gap : toggle.Bottom + gap;
            foreach (Button b in actions) b.Top = search.Bottom + gap;
            note.Top = actions[0].Bottom + gap;
            ClientSize = new Size(ClientSize.Width, note.Bottom + gap);
        }
        // Licznik dotyczy tylko dodatkowych przełączników i sortowania.
        internal static int CountFilters(SearchEntry e) {
            return new[] { e.fast, e.choice, e.free, e.discount, e.superprice, SearchUrl.NormalizeSort(e.sort).Length != 0 }.Count(x => x);
        }
        void UpdateFilterCount() {
            int count = CountFilters(ReadFilters());
            toggle.Text = "Dodatkowe filtry" + (count > 0 ? " (" + count + ")" : "") + (expanded ? "  ▲" : "  ▼");
        }
        // Bez zapisywania wpisanego tekstu, dopóki użytkownik nie wyszuka lub nie zapisze.
        SearchEntry ReadFilters() {
            return new SearchEntry { code = Codes[Math.Max(0, country.SelectedIndex)], fast = fast.Checked, choice = choice.Checked, free = free.Checked, discount = discount.Checked, superprice = superprice.Checked, sort = SearchUrl.Sorts[Math.Max(0, sort.SelectedIndex)], smart = smartEnabled.Checked, kind = SmartSearch.Kinds[Math.Max(0, kind.SelectedIndex)], requirements = requirements.Text };
        }
        void ApplyFilters(SearchEntry e) {
            int index = Array.IndexOf(Codes, e.code);
            country.SelectedIndex = index < 0 ? 0 : index;
            fast.Checked = e.fast; choice.Checked = e.choice; free.Checked = e.free; discount.Checked = e.discount; superprice.Checked = e.superprice;
            sort.SelectedIndex = Array.IndexOf(SearchUrl.Sorts, SearchUrl.NormalizeSort(e.sort));
            kind.SelectedIndex = Array.IndexOf(SmartSearch.Kinds, SmartSearch.NormalizeKind(e.kind));
            requirements.Text = e.requirements ?? "";
            smartEnabled.Checked = e.smart;
            SetSmartExpanded(e.smart);
            UpdateFilterCount();
        }
        T Put<T>(T c, string text, int x, int y, int w, int h) where T : Control {
            c.Text = text; c.SetBounds(x,y,w,h); Controls.Add(c); return c;
        }
        Button MakeButton(string text, int x, int y, int w, int h, Color background) {
            Button b = Put(new Button(), text,x,y,w,h); b.FlatStyle = FlatStyle.Flat; b.BackColor = background; b.ForeColor = Color.WhiteSmoke; return b;
        }
        void Error(string message) { MessageBox.Show(this, message, "amlet3D", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        static List<SearchEntry> Clean(List<SearchEntry> items) {
            return (items ?? new List<SearchEntry>()).Where(e => e != null && !String.IsNullOrWhiteSpace(e.term) && Codes.Contains(e.code)).ToList();
        }
        void LoadData() {
            if (!File.Exists(file)) return;
            try {
                data = json.Deserialize<SearchData>(File.ReadAllText(file, Encoding.UTF8));
                if (data == null) throw new InvalidDataException("Pusty plik danych.");
                data.history = Clean(data.history).Take(50).ToList(); data.favorites = Clean(data.favorites);
            } catch (Exception ex) {
                // Nie nadpisuj uszkodzonego lub niedostępnego pliku.
                data = new SearchData(); storageReadable = false;
                Error("Nie można odczytać danych. Zapis wyłączony do następnego uruchomienia.\n" + ex.Message);
            }
        }
        bool SaveData() {
            if (!storageReadable) { Error("Zapis wyłączony: nie udało się odczytać poprzednich danych."); return false; }
            string tmp = Path.Combine(Path.GetDirectoryName(file), "searches." + Guid.NewGuid().ToString("N") + ".tmp");
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(tmp, json.Serialize(data), new UTF8Encoding(true));
                // Atomowa zamiana, z zachowaniem kopii poprzedniego pliku.
                if (File.Exists(file)) File.Replace(tmp, file, file + ".bak"); else File.Move(tmp, file);
                return true;
            } catch (Exception ex) { Error("Błąd zapisu: " + ex.Message); return false; }
            finally { try { if (File.Exists(tmp)) File.Delete(tmp); } catch (Exception) { } }
        }
        SearchEntry Current() {
            string term = query.Text.Trim();
            if (term.Length == 0 || country.SelectedIndex < 0) { query.Focus(); return null; }
            var entry = ReadFilters(); entry.term = term; return entry;
        }
        static bool Same(SearchEntry a, SearchEntry b) { return String.Equals(a.term,b.term,StringComparison.OrdinalIgnoreCase) && a.code == b.code && a.fast == b.fast && a.choice == b.choice && a.free == b.free && a.discount == b.discount && a.superprice == b.superprice && SearchUrl.NormalizeSort(a.sort) == SearchUrl.NormalizeSort(b.sort) && a.smart == b.smart && (!a.smart || (SmartSearch.NormalizeKind(a.kind) == SmartSearch.NormalizeKind(b.kind) && String.Equals(SmartSearch.Normalize(a.requirements), SmartSearch.Normalize(b.requirements), StringComparison.OrdinalIgnoreCase))); }
        static List<SearchEntry> Prepend(List<SearchEntry> items, SearchEntry entry, int limit) {
            return new[] {entry}.Concat(items.Where(e => !Same(e,entry))).Take(limit).ToList();
        }
        void SaveFavorite() {
            SearchEntry entry = Current(); if (entry == null) return;
            var old = data.favorites; data.favorites = Prepend(old,entry,Int32.MaxValue);
            if (!SaveData()) data.favorites = old;
        }
        void Search() {
            SearchEntry entry = Current(); if (entry == null) return;
            try {
                string url = SearchUrl.Build(entry);
                // Otwórz wyłącznie adres HTTPS w domyślnej przeglądarce, bez powłoki skryptowej.
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
                var old = data.history; data.history = Prepend(old,entry,50);
                if (!SaveData()) data.history = old;
            } catch (Exception ex) { Error(ex.Message); }
        }
        void ShowSaved(bool favorite) {
            var items = favorite ? data.favorites : data.history;
            using (Form dlg = new Form()) {
                dlg.Text = favorite ? "Ulubione wyszukiwania" : "Historia wyszukiwania";
                dlg.Font = Font; dlg.AutoScaleDimensions = new SizeF(96,96); dlg.AutoScaleMode = AutoScaleMode.Dpi;
                dlg.ClientSize = new Size(340,280); dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog; dlg.MaximizeBox = false; dlg.MinimizeBox = false;
                dlg.BackColor = Dark; dlg.ForeColor = ForeColor; dlg.TopMost = TopMost;
                ListBox list = new ListBox { BackColor = Field, ForeColor = ForeColor };
                list.SetBounds(10,10,320,215); dlg.Controls.Add(list);
                foreach (var e in items) {
                    var tags = new List<string>();
                    if (e.fast) tags.Add("Szybko"); if (e.choice) tags.Add("Choice"); if (e.free) tags.Add("Dostawa"); if (e.discount) tags.Add("Zniżka"); if (e.superprice) tags.Add("Supercena");
                    string order = SearchUrl.NormalizeSort(e.sort);
                    if (order.Length > 0) tags.Add(order == "price_asc" ? "Cena ↑" : order == "price_desc" ? "Cena ↓" : "Zamówienia");
                    list.Items.Add("[" + (e.code.Length == 0 ? "ALL" : e.code) + "] " + SmartSearch.Build(e) + (tags.Count == 0 ? "" : " | " + String.Join(", ", tags)));
                }
                list.HorizontalScrollbar = true;
                Button load = DialogButton(dlg,"Wczytaj",10,DialogResult.OK);
                Button del = DialogButton(dlg,"Usuń wpis",120,DialogResult.Abort);
                Button cancel = DialogButton(dlg,"Zamknij",230,DialogResult.Cancel);
                dlg.AcceptButton = load; dlg.CancelButton = cancel;
                load.Enabled = del.Enabled = list.Items.Count > 0;
                if (list.Items.Count > 0) list.SelectedIndex = 0;
                DialogResult result = dlg.ShowDialog(this); int idx = list.SelectedIndex;
                if (idx < 0 || idx >= items.Count) return;
                SearchEntry selected = items[idx];
                if (result == DialogResult.OK) { query.Text = selected.term; ApplyFilters(selected); if (selected.fast || selected.choice || selected.free || selected.discount || selected.superprice || sort.SelectedIndex > 0) SetExpanded(true); query.Focus(); }
                else if (result == DialogResult.Abort) {
                    var updated = items.Where(e => !Same(e,selected)).ToList();
                    if (favorite) data.favorites = updated; else data.history = updated;
                    if (!SaveData()) { if (favorite) data.favorites = items; else data.history = items; }
                }
            }
        }
        Button DialogButton(Form dlg,string text,int x,DialogResult result) {
            Button b = new Button { Text = text, DialogResult = result, FlatStyle = FlatStyle.Flat, BackColor = Field, ForeColor = ForeColor };
            b.SetBounds(x,235,100,32); dlg.Controls.Add(b); return b;
        }
    }
}
