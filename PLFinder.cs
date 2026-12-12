using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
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
[assembly: AssemblyVersion("1.6.0.6")]
[assembly: AssemblyFileVersion("1.6.0.6")]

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
        // Nowe filtry; brak pól w starszym JSON oznacza false.
        public bool elite { get; set; }
        public bool rating4 { get; set; }
        public string sort { get; set; }
        public bool smart { get; set; }
        public string kind { get; set; }
        public string requirements { get; set; }
    }
    public sealed class SearchData {
        // Ustawienia ostatniej sesji; starszy JSON nie musi zawierać tego pola.
        public SearchEntry settings { get; set; }
        public string language { get; set; }
        public ThemeSettings theme { get; set; }
        public List<SearchEntry> history { get; set; }
        public List<SearchEntry> favorites { get; set; }
        public SearchData() { history = new List<SearchEntry>(); favorites = new List<SearchEntry>(); }
    }
    // Lokalny katalog: stabilne klucze niezależne od etykiet interfejsu.
    // Słownik interfejsu; klucze wyszukiwania pozostają niezależne od języka.
    // Motywy są wyłącznie lokalnymi ustawieniami wyglądu.
    public sealed class ThemeSettings {
        public string id { get; set; }
        public string header { get; set; }
        public string background { get; set; }
        public string panel { get; set; }
        public string action { get; set; }
        public string text { get; set; } // null = automatyczny kontrast
    }
    internal static class Themes {
        internal static readonly string[] Ids = { "classic", "carbon", "green", "ocean", "light", "custom" };
        internal static readonly string[] Names = { "amlet3D Classic", "Dark Carbon", "Cyber Green", "Ocean Blue", "Light", "Własny motyw" };
        internal static ThemeSettings Preset(string id) {
            switch(id) {
                case "carbon": return Make(id,"#505050","#151515","#303030","#505050");
                case "green": return Make(id,"#147D49","#102019","#20382D","#147D49");
                case "ocean": return Make(id,"#245CC4","#12223D","#223B60","#245CC4");
                case "light": return Make(id,"#176B91","#F0F2F5","#FFFFFF","#176B91");
                default: return Make("classic","#176B91","#151D26","#263544","#176B91");
            }
        }
        static ThemeSettings Make(string id,string h,string b,string p,string a) { return new ThemeSettings { id=id, header=h, background=b, panel=p, action=a }; }
        internal static bool Valid(string s) { return s != null && Regex.IsMatch(s, @"\A#[0-9a-fA-F]{6}\z"); }
        internal static ThemeSettings Normalize(ThemeSettings value) {
            if(value == null || value.id != "custom") return Preset(value == null ? null : value.id);
            var d=Preset("classic");
            return new ThemeSettings { id="custom", header=Valid(value.header)?value.header:d.header, background=Valid(value.background)?value.background:d.background, panel=Valid(value.panel)?value.panel:d.panel, action=Valid(value.action)?value.action:d.action, text=Valid(value.text)?value.text:null };
        }
        internal static Color RGB(string s) { return ColorTranslator.FromHtml(s); }
        internal static string Hex(Color c) { return String.Format("#{0:X2}{1:X2}{2:X2}",c.R,c.G,c.B); }
        static double Linear(int c) { double v=c/255.0; return v<=0.04045?v/12.92:Math.Pow((v+0.055)/1.055,2.4); }
        static double Lum(Color c) { return 0.2126*Linear(c.R)+0.7152*Linear(c.G)+0.0722*Linear(c.B); }
        internal static double Contrast(Color a,Color b) { double x=Lum(a),y=Lum(b); return (Math.Max(x,y)+0.05)/(Math.Min(x,y)+0.05); }
        internal static Color Ink(Color bg,string preferred) {
            // Ręczny kolor stosujemy tylko tam, gdzie pozostaje czytelny.
            if(Valid(preferred) && Contrast(bg,RGB(preferred))>=4.5) return RGB(preferred);
            return Contrast(bg,Color.Black)>=Contrast(bg,Color.White)?Color.Black:Color.White;
        }
    }
    internal static class UiLanguage {
        static readonly Dictionary<string,string> English = new Dictionary<string,string>(StringComparer.Ordinal) {
            { "Na wierzchu", "Always on top" },
            { "Szukany produkt", "Search product" },
            { "Włącz precyzyjne wyszukiwanie", "Enable precise search" },
            { "Rodzaj produktu", "Product type" },
            { "Dodatkowe wymagania", "Additional requirements" },
            { "Podgląd frazy", "Search preview" },
            { "Magazyn wysyłkowy", "Ship from" },
            { "Szybko i za darmo", "Fast & free" },
            { "Choice", "Choice" },
            { "Darmowa dostawa", "Free shipping" },
            { "Zniżka", "Discount" },
            { "Supercena", "Super deals" },
            { "Elite -5%", "Elite -5%" },
            { "★★★★ i więcej", "★★★★ & up" },
            { "Sortowanie", "Sort by" },
            { "Najlepsze dopasowanie", "Best match" },
            { "Cena rosnąco", "Price ascending" },
            { "Cena malejąco", "Price descending" },
            { "Liczba zamówień", "Orders" },
            { "Resetuj", "Reset" },
            { "Szukaj na AliExpress", "Search on AliExpress" },
            { "★ Zapisz", "★ Save" },
            { "Ulubione", "Favorites" },
            { "Historia", "History" },
            { "Dodatkowe filtry", "Additional filters" },
            { "Niezależna aplikacja. AliExpress może\npominąć filtry. Sprawdź ofertę.", "Independent app. AliExpress may ignore\nfilters. Check the listing." },
            { "Pusty plik danych.", "Empty data file." },
            { "Nie można odczytać danych. Zapis wyłączony do następnego uruchomienia.\n", "Cannot read data. Saving disabled until restart.\n" },
            { "Zapis wyłączony: nie udało się odczytać poprzednich danych.", "Saving disabled: previous data could not be read." },
            { "Błąd zapisu: ", "Save error: " },
            { "Ulubione wyszukiwania", "Favorite searches" },
            { "Historia wyszukiwania", "Search history" },
            { "Szybko", "Fast" },
            { "Dostawa", "Shipping" },
            { "Cena ↑", "Price ↑" },
            { "Cena ↓", "Price ↓" },
            { "Zamówienia", "Orders" },
            { "Wczytaj", "Load" },
            { "Usuń wpis", "Delete" },
            { "Zamknij", "Close" },
            { "Polska", "Poland" },
            { "Czechy", "Czechia" },
            { "Niemcy", "Germany" },
            { "Słowacja", "Slovakia" },
            { "Hiszpania", "Spain" },
            { "Francja", "France" },
            { "Włochy", "Italy" },
            { "Unia Europejska", "European Union" },
            { "Belgia", "Belgium" },
            { "Wielka Brytania", "United Kingdom" },
            { "Turcja", "Türkiye" },
            { "Chiny", "China" },
            { "Wszystkie", "All" },
            { "Dowolny", "Any" },
            { "Płytka deweloperska", "Development board" },
            { "Moduł elektroniczny", "Electronic module" },
            { "Płytka PCB bez elementów", "Bare PCB" },
            { "Układ scalony", "Integrated circuit" },
            { "Płytka rozszerzeń", "Expansion board" },
            { "Wyświetlacz", "Display" },
            { "Obudowa", "Enclosure" },
            { "Zestaw", "Kit" },
            { "Złącze", "Connector" },
            { "Czujnik", "Sensor" },
            { "Adapter", "Adapter" },
            { "Smart Search", "Smart Search" },
            { " (ON)", " (ON)" },
            { "Motywy", "Themes" },
            { "Ustawienia", "Settings" },
            { "Język aplikacji / Language", "Language / Język aplikacji" },
            { "Motyw kolorystyczny", "Color theme" },
            { "Własny motyw", "Custom theme" },
            { "Nagłówek", "Header" },
            { "Tło", "Background" },
            { "Panele i pola", "Panels and fields" },
            { "Przycisk wyszukiwania", "Search button" },
            { "Kolor tekstu", "Text color" },
            { "Automatyczny kontrast", "Automatic contrast" },
            { "Zastosuj", "Apply" },
            { "Anuluj", "Cancel" },
            { "Przywróć Classic", "Restore Classic" },
            { "Kolor tekstu jest korygowany, gdy kontrast jest zbyt niski.", "Text color is adjusted when contrast is too low." }
        };
        internal static string Resolve(string saved, string windowsLanguage) {
            if (saved == "pl" || saved == "en") return saved;
            return String.Equals(windowsLanguage, "pl", StringComparison.OrdinalIgnoreCase) ? "pl" : "en";
        }
        internal static string Translate(string key, string language) {
            string value;
            return language == "en" && English.TryGetValue(key, out value) ? value : key;
        }
    }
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
            // Parametry potwierdzone w adresach URL z przeglądarki użytkownika.
            if (e.elite) switches.Add("filterCode:eliteFilter");
            if (e.rating4) switches.Add("filterCode:4StarRating");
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
        readonly Label headerTitle, headerLogo;
        readonly Button themeButton;
        readonly Button resetButton;
        ThemeSettings currentTheme = Themes.Preset("classic");
        readonly Dictionary<Control,string> captions = new Dictionary<Control,string>();
        string language = UiLanguage.Resolve(null, CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
        bool applyingLanguage;
        readonly TextBox requirements, preview;
        readonly ComboBox kind;
        readonly Panel smartPanel;
        readonly Button smartToggle;
        readonly Label countryLabel;
        readonly CheckBox smartEnabled;
        bool smartExpanded;
        readonly ComboBox country;
        readonly ComboBox sort;
        readonly CheckBox fast, choice, free, discount, superprice, elite, rating4;
        readonly Panel advanced;
        readonly Button toggle, search;
        readonly Button[] actions;
        readonly Label note;
        bool expanded;
        readonly string file;
        readonly bool testMode;
        readonly JavaScriptSerializer json = new JavaScriptSerializer();
        SearchData data = new SearchData();
        bool storageReadable = true;
        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        // RC1 pozostaje odseparowany od produkcji i wcześniejszych wersji testowych.
        internal static string DataPath() {
#if RC_TEST
            const string folder = "PLFinder_RC16";
#elif STORE_RELEASE
            const string folder = "PLFinder";
#else
            const string folder = "PLFinder_Alpha16";
#endif
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "amlet3D", folder, "searches.json");
        }
        public Finder() : this(DataPath(), false) { }
        // Testy używają wyłącznie tymczasowego pliku, nigdy danych użytkownika.
        internal Finder(string dataFile, bool testMode) {
            this.file = dataFile; this.testMode = testMode;
            Text = "amlet3D PL Finder 1.6 RC2";
            Font = new Font("Segoe UI", 10);
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(340, 366);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            BackColor = Dark; ForeColor = Color.WhiteSmoke; TopMost = true;
            Label title = headerTitle = Put(new Label(), "amlet3D PL Finder", 0, 0, 242, 38);
            title.Font = new Font("Segoe UI", 14, FontStyle.Bold); title.BackColor = Orange;
            title.ForeColor = Color.White; title.TextAlign = ContentAlignment.MiddleCenter;
            Label logo = headerLogo = Put(new Label(), "amlet3D", 242, 0, 98, 38);
            logo.Font = new Font("Segoe UI", 11, FontStyle.Bold); logo.BackColor = ColorTranslator.FromHtml("#124B68");
            logo.ForeColor = Color.White; logo.TextAlign = ContentAlignment.MiddleCenter;
            CheckBox pin = Put(new CheckBox(), "Na wierzchu", 12, 43, 260, 24);
            themeButton = MakeButton("⚙", 296, 43, 32, 25, Field);
            themeButton.Font = new Font("Segoe UI Symbol", 11);
            themeButton.Click += delegate { ShowSettings(); };
            captions[pin] = pin.Text;
            pin.Checked = true; pin.CheckedChanged += delegate { TopMost = pin.Checked; };
            Put(new Label(), "Szukany produkt", 12, 75, 310, 20);
            query = Put(new TextBox(), "", 12, 98, 316, 28); query.BackColor = Field; query.ForeColor = ForeColor;
            smartToggle = MakeButton("Smart Search  ▼", 12, 135, 316, 29, Field);
            smartPanel = new Panel { BackColor = Field };
            smartPanel.SetBounds(12, 169, 316, 169); Controls.Add(smartPanel);
            smartEnabled = new CheckBox { Text = "Włącz precyzyjne wyszukiwanie", ForeColor = ForeColor };
            smartEnabled.SetBounds(8, 4, 300, 24); smartPanel.Controls.Add(smartEnabled); captions[smartEnabled] = smartEnabled.Text;
            var kindLabel = new Label { Text = "Rodzaj produktu", ForeColor = ForeColor };
            kindLabel.SetBounds(8, 31, 300, 20); smartPanel.Controls.Add(kindLabel); captions[kindLabel] = kindLabel.Text;
            kind = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            kind.SetBounds(8, 53, 300, 28); kind.Items.AddRange(SmartSearch.Names); kind.SelectedIndex = 0; smartPanel.Controls.Add(kind);
            var reqLabel = new Label { Text = "Dodatkowe wymagania", ForeColor = ForeColor };
            reqLabel.SetBounds(8, 84, 300, 20); smartPanel.Controls.Add(reqLabel); captions[reqLabel] = reqLabel.Text;
            requirements = new TextBox { BackColor = Dark, ForeColor = ForeColor };
            requirements.SetBounds(8, 105, 300, 25); smartPanel.Controls.Add(requirements);
            var previewLabel = new Label { Text = "Podgląd frazy", ForeColor = ForeColor };
            previewLabel.SetBounds(8, 132, 300, 18); smartPanel.Controls.Add(previewLabel); captions[previewLabel] = previewLabel.Text;
            preview = new TextBox { ReadOnly = true, BackColor = Dark, ForeColor = ForeColor, TabStop = false };
            preview.SetBounds(8, 151, 300, 25); smartPanel.Controls.Add(preview);
            smartPanel.Height = 184;
            countryLabel = Put(new Label(), "Magazyn wysyłkowy", 12, 135, 310, 20);
            country = Put(new ComboBox(), "", 12, 158, 316, 28);
            country.DropDownStyle = ComboBoxStyle.DropDownList; country.Items.AddRange(Names); country.SelectedIndex = 0;
            toggle = MakeButton("Dodatkowe filtry  ▼", 12, 193, 316, 29, Field);
            toggle.Click += delegate { SetExpanded(!expanded); };
            advanced = new Panel { BackColor = Field };
            advanced.SetBounds(12, 227, 316, 173); Controls.Add(advanced);
            fast = Filter("Szybko i za darmo", 8, 6, 166);
            choice = Filter("Choice", 179, 6, 127);
            free = Filter("Darmowa dostawa", 8, 33, 166);
            discount = Filter("Zniżka", 179, 33, 127);
            superprice = Filter("Supercena", 8, 60, 166);
            elite = Filter("Elite -5%", 179, 60, 127);
            rating4 = Filter("★★★★ i więcej", 8, 87, 300);
            Label sortLabel = new Label { Text = "Sortowanie", ForeColor = ForeColor };
            sortLabel.SetBounds(8, 114, 110, 22); advanced.Controls.Add(sortLabel); captions[sortLabel] = sortLabel.Text;
            sort = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            sort.Items.AddRange(new[] { "Najlepsze dopasowanie", "Cena rosnąco", "Cena malejąco", "Liczba zamówień" });
            sort.SelectedIndex = 0; sort.SetBounds(8, 137, 192, 28); advanced.Controls.Add(sort);
            Button reset = resetButton = new Button { Text = "Resetuj", FlatStyle = FlatStyle.Flat, ForeColor = ForeColor, BackColor = Dark };
            reset.SetBounds(208, 137, 100, 28); advanced.Controls.Add(reset); captions[reset] = reset.Text;
            reset.Click += delegate { fast.Checked = choice.Checked = free.Checked = discount.Checked = superprice.Checked = elite.Checked = rating4.Checked = false; sort.SelectedIndex = 0; country.SelectedIndex = 0; };
            search = MakeButton("Szukaj na AliExpress", 12, 230, 316, 36, Orange);
            search.Click += delegate { Search(); }; AcceptButton = search;
            actions = new[] { MakeButton("★ Zapisz", 12, 274, 100, 32, Field), MakeButton("Ulubione", 120, 274, 100, 32, Field), MakeButton("Historia", 228, 274, 100, 32, Field) };
            actions[0].Click += delegate { SaveFavorite(); };
            actions[1].Click += delegate { ShowSaved(true); };
            actions[2].Click += delegate { ShowSaved(false); };
            note = Put(new Label(), "Niezależna aplikacja. AliExpress może\n pominąć filtry. Sprawdź ofertę.".Replace("\n ", "\n"), 12, 314, 316, 43);
            note.ForeColor = Color.Silver;
            captions[note] = note.Text;
            foreach (CheckBox c in new[] { fast, choice, free, discount, superprice, elite, rating4 }) c.CheckedChanged += delegate { UpdateFilterCount(); };
            sort.SelectedIndexChanged += delegate { UpdateFilterCount(); };
            smartToggle.Click += delegate { SetSmartExpanded(!smartExpanded); };
            smartEnabled.CheckedChanged += delegate { UpdateSmart(); };
            kind.SelectedIndexChanged += delegate { UpdateSmart(); };
            requirements.TextChanged += delegate { UpdateSmart(); };
            query.TextChanged += delegate { UpdateSmart(); };
            ApplyLanguage(language);
            ApplyTheme(currentTheme);
            SetSmartExpanded(false);
            FormClosing += delegate { if (storageReadable) { data.settings = ReadFilters(); data.language = language; SaveData(); } };
            Shown += delegate { SetExpanded(expanded);
                LoadData(); ApplyLanguage(UiLanguage.Resolve(data.language, CultureInfo.CurrentUICulture.TwoLetterISOLanguageName)); ApplyTheme(data.theme); if (data.settings != null) { ApplyFilters(data.settings); SetExpanded(CountFilters(data.settings) > 0); } query.Focus();
            };
        }
        CheckBox Filter(string title, int x, int y, int width) {
            var c = new CheckBox { Text = title, ForeColor = ForeColor };
            c.SetBounds(x, y, width, 25); advanced.Controls.Add(c); captions[c] = title; return c;
        }
        // Używamy aktualnych wymiarów kontrolek, także po skalowaniu DPI.
        string T(string key) { return UiLanguage.Translate(key, language); }
        // Zmieniamy wyłącznie etykiety, zachowując indeksy odpowiadające stabilnym kodom.
        void TranslateItems(ComboBox combo, string[] keys) {
            int index = Math.Max(0, combo.SelectedIndex);
            combo.BeginUpdate();
            try {
                combo.Items.Clear();
                combo.Items.AddRange(keys.Select(k => T(k)).ToArray());
                combo.SelectedIndex = index;
            } finally { combo.EndUpdate(); }
        }
        internal void ApplyLanguage(string value) {
            applyingLanguage = true;
            SuspendLayout();
            try {
                language = value;
                themeButton.AccessibleName = T("Ustawienia");
                foreach (var pair in captions) pair.Key.Text = T(pair.Value);
                TranslateItems(country, Names);
                TranslateItems(kind, SmartSearch.Names);
                TranslateItems(sort, new[] { "Najlepsze dopasowanie", "Cena rosnąco", "Cena malejąco", "Liczba zamówień" });
            } finally { applyingLanguage = false; ResumeLayout(); }
            UpdateSmart();
            UpdateFilterCount();
        }
        // Kolory nie wpływają na filtry, URL ani zawartość zapisanych wyszukiwań.
        internal void ApplyTheme(ThemeSettings value) {
            currentTheme = Themes.Normalize(value);
            PaintTree(this);
            if(IsHandleCreated && !SystemInformation.HighContrast) {
                try {
                    Color h=Themes.RGB(currentTheme.header), ink=Themes.Ink(h,null);
                    int bg=ColorTranslator.ToWin32(h), fg=ColorTranslator.ToWin32(ink);
                    DwmSetWindowAttribute(Handle,35,ref bg,4);
                    DwmSetWindowAttribute(Handle,36,ref fg,4);
                } catch(Exception) { }
            }
        }
        void PaintTree(Control root) {
            Color bg=Themes.RGB(currentTheme.background), panel=Themes.RGB(currentTheme.panel);
            bool classic=currentTheme.id=="classic";
            if(SystemInformation.HighContrast) { // Respektuj systemowy tryb wysokiego kontrastu.
                root.BackColor=SystemColors.Window; root.ForeColor=SystemColors.WindowText;
            } else {
                Color surface=bg;
                if(root==headerTitle) surface=Themes.RGB(currentTheme.header);
                else if(root==headerLogo) surface=classic?ColorTranslator.FromHtml("#124B68"):Themes.RGB(currentTheme.header);
                else if(root==search) surface=Themes.RGB(currentTheme.action);
                else if(root==resetButton || root==requirements || root==preview) surface=bg;
                else if(root is Panel || root is TextBox || root is ComboBox || root is ListBox || root is Button || root.Parent is Panel) surface=panel;
                root.BackColor=surface;
                root.ForeColor=classic?(root==note?Color.Silver:Color.WhiteSmoke):Themes.Ink(surface,currentTheme.text);
                if(classic && (root==headerTitle || root==headerLogo)) root.ForeColor=Color.White;
                if(classic && root is ComboBox) { root.BackColor=SystemColors.Window; root.ForeColor=SystemColors.WindowText; }
            }
            if(root is Button) ((Button)root).UseVisualStyleBackColor=false;
            foreach(Control child in root.Controls) PaintTree(child);
        }
        internal string CurrentLanguage { get { return language; } }
        // Język i motyw zatwierdzamy razem; anulowanie nie zmienia zapisanych ustawień.
        internal bool CommitSettings(string selectedLanguage, ThemeSettings selectedTheme) {
            var oldTheme=data.theme; var oldLanguage=data.language; var oldSettings=data.settings;
            data.theme=Themes.Normalize(selectedTheme); data.language=UiLanguage.Resolve(selectedLanguage,language); data.settings=ReadFilters();
            if(!SaveData()) { data.theme=oldTheme; data.language=oldLanguage; data.settings=oldSettings; return false; }
            ApplyLanguage(data.language); ApplyTheme(data.theme); return true;
        }
        void ShowSettings() {
            ThemeSettings original=Themes.Normalize(currentTheme);
            ThemeSettings draft=Themes.Normalize(currentTheme);
            using(Form dlg=new Form()) {
                dlg.Text=T("Ustawienia"); dlg.Font=Font; dlg.AutoScaleDimensions=new SizeF(96,96); dlg.AutoScaleMode=AutoScaleMode.Dpi;
                dlg.ClientSize=new Size(340,414); dlg.StartPosition=FormStartPosition.CenterParent;
                dlg.FormBorderStyle=FormBorderStyle.FixedDialog; dlg.MaximizeBox=false; dlg.MinimizeBox=false; dlg.TopMost=TopMost;
                var languageLabel=new Label { Text=T("Język aplikacji / Language") }; languageLabel.SetBounds(12,12,316,22); dlg.Controls.Add(languageLabel);
                var languagePicker=new ComboBox { DropDownStyle=ComboBoxStyle.DropDownList };
                languagePicker.SetBounds(12,36,316,28); languagePicker.Items.AddRange(new[] { "PL – Polski", "EN – English" }); languagePicker.SelectedIndex=language=="pl"?0:1; dlg.Controls.Add(languagePicker);
                var themeLabel=new Label { Text=T("Motyw kolorystyczny") }; themeLabel.SetBounds(12,72,316,22); dlg.Controls.Add(themeLabel);
                var picker=new ComboBox { DropDownStyle=ComboBoxStyle.DropDownList };
                picker.SetBounds(12,96,316,28); picker.Items.AddRange(Themes.Names.Select(x=>T(x)).ToArray()); dlg.Controls.Add(picker);
                var swatches=new Button[5];
                string[] labels={"Nagłówek","Tło","Panele i pola","Przycisk wyszukiwania","Kolor tekstu"};
                var auto=new CheckBox { Text=T("Automatyczny kontrast") };
                auto.SetBounds(12,307,316,24); dlg.Controls.Add(auto);
                bool updating=false;
                Action refresh=delegate {
                    updating=true;
                    try {
                        ApplyTheme(draft); PaintTree(dlg);
                        picker.SelectedIndex=Array.IndexOf(Themes.Ids,draft.id);
                        string[] colors={draft.header,draft.background,draft.panel,draft.action,draft.text??Themes.Hex(Themes.Ink(Themes.RGB(draft.background),null))};
                        for(int i=0;i<5;i++) { swatches[i].BackColor=Themes.RGB(colors[i]); swatches[i].ForeColor=Themes.Ink(swatches[i].BackColor,null); swatches[i].Text=colors[i]; }
                        auto.Checked=draft.text==null; swatches[4].Enabled=!auto.Checked;
                    } finally { updating=false; }
                };
                for(int i=0;i<5;i++) {
                    int slot=i;
                    var label=new Label { Text=T(labels[i]) }; label.SetBounds(12,134+i*34,195,26); dlg.Controls.Add(label);
                    var btn=new Button { FlatStyle=FlatStyle.Flat }; btn.SetBounds(213,132+i*34,115,29); dlg.Controls.Add(btn); swatches[i]=btn;
                    btn.Click+=delegate {
                        using(var color=new ColorDialog { FullOpen=true, AnyColor=true, Color=btn.BackColor }) {
                            if(color.ShowDialog(dlg)!=DialogResult.OK) return;
                            string hex=Themes.Hex(color.Color); draft.id="custom";
                            switch(slot) { case 0:draft.header=hex;break; case 1:draft.background=hex;break; case 2:draft.panel=hex;break; case 3:draft.action=hex;break; case 4:draft.text=hex;break; }
                            refresh();
                        }
                    };
                }
                picker.SelectedIndexChanged+=delegate {
                    if(updating || picker.SelectedIndex<0) return;
                    string id=Themes.Ids[picker.SelectedIndex];
                    if(id=="custom") draft.id="custom"; else draft=Themes.Preset(id);
                    refresh();
                };
                auto.CheckedChanged+=delegate { if(updating)return; draft.id="custom"; draft.text=auto.Checked?null:Themes.Hex(Themes.Ink(Themes.RGB(draft.background),null)); refresh(); };
                var info=new Label { Text=T("Kolor tekstu jest korygowany, gdy kontrast jest zbyt niski.") }; info.SetBounds(12,334,316,42); dlg.Controls.Add(info);
                var restore=new Button { Text=T("Przywróć Classic"), FlatStyle=FlatStyle.Flat }; restore.SetBounds(12,376,132,30); dlg.Controls.Add(restore);
                restore.Click+=delegate { draft=Themes.Preset("classic"); refresh(); };
                var apply=new Button { Text=T("Zastosuj"), DialogResult=DialogResult.OK, FlatStyle=FlatStyle.Flat }; apply.SetBounds(150,376,86,30); dlg.Controls.Add(apply);
                var cancel=new Button { Text=T("Anuluj"), DialogResult=DialogResult.Cancel, FlatStyle=FlatStyle.Flat }; cancel.SetBounds(242,376,86,30); dlg.Controls.Add(cancel);
                dlg.AcceptButton=apply; dlg.CancelButton=cancel;
                refresh();
                try {
                    if(dlg.ShowDialog(this)==DialogResult.OK) {
                        if(!CommitSettings(languagePicker.SelectedIndex==0?"pl":"en",draft)) ApplyTheme(original);
                    } else ApplyTheme(original);
                } catch { ApplyTheme(original); throw; }
            }
        }
        void UpdateSmart() {
            if (applyingLanguage) return;
            kind.Enabled = requirements.Enabled = smartEnabled.Checked;
            preview.Text = SmartSearch.Build(new SearchEntry { term = query.Text.Trim(), smart = smartEnabled.Checked, kind = SmartSearch.Kinds[Math.Max(0, kind.SelectedIndex)], requirements = requirements.Text });
            smartToggle.Text = "Smart Search" + (smartEnabled.Checked ? " (ON)" : "") + (smartExpanded ? "  ▲" : "  ▼");
        }
        internal void SetSmartExpanded(bool value) {
            smartExpanded = value;
            smartPanel.Visible = value;
            UpdateSmart();
            SetExpanded(expanded);
        }
        internal void SetExpanded(bool value) {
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
            return new[] { e.fast, e.choice, e.free, e.discount, e.superprice, e.elite, e.rating4, SearchUrl.NormalizeSort(e.sort).Length != 0 }.Count(x => x);
        }
        void UpdateFilterCount() {
            if (applyingLanguage) return;
            int count = CountFilters(ReadFilters());
            toggle.Text = T("Dodatkowe filtry") + (count > 0 ? " (" + count + ")" : "") + (expanded ? "  ▲" : "  ▼");
        }
        // Bez zapisywania wpisanego tekstu, dopóki użytkownik nie wyszuka lub nie zapisze.
        internal SearchEntry ReadFilters() {
            return new SearchEntry { code = Codes[Math.Max(0, country.SelectedIndex)], fast = fast.Checked, choice = choice.Checked, free = free.Checked, discount = discount.Checked, superprice = superprice.Checked, elite = elite.Checked, rating4 = rating4.Checked, sort = SearchUrl.Sorts[Math.Max(0, sort.SelectedIndex)], smart = smartEnabled.Checked, kind = SmartSearch.Kinds[Math.Max(0, kind.SelectedIndex)], requirements = requirements.Text };
        }
        internal void ApplyFilters(SearchEntry e) {
            int index = Array.IndexOf(Codes, e.code);
            country.SelectedIndex = index < 0 ? 0 : index;
            fast.Checked = e.fast; choice.Checked = e.choice; free.Checked = e.free; discount.Checked = e.discount; superprice.Checked = e.superprice; elite.Checked = e.elite; rating4.Checked = e.rating4;
            sort.SelectedIndex = Array.IndexOf(SearchUrl.Sorts, SearchUrl.NormalizeSort(e.sort));
            kind.SelectedIndex = Array.IndexOf(SmartSearch.Kinds, SmartSearch.NormalizeKind(e.kind));
            requirements.Text = e.requirements ?? "";
            smartEnabled.Checked = e.smart;
            SetSmartExpanded(e.smart);
            UpdateFilterCount();
        }
        T Put<T>(T c, string text, int x, int y, int w, int h) where T : Control {
            c.Text = text; c.SetBounds(x,y,w,h); Controls.Add(c);
            if ((c is Label || c is Button || c is CheckBox) && text.Length > 0) captions[c] = text;
            return c;
        }
        Button MakeButton(string text, int x, int y, int w, int h, Color background) {
            Button b = Put(new Button(), text,x,y,w,h); b.FlatStyle = FlatStyle.Flat; b.BackColor = background; b.ForeColor = Color.WhiteSmoke; return b;
        }
        void Error(string message) { if (!testMode) MessageBox.Show(this, message, "amlet3D", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        static List<SearchEntry> Clean(List<SearchEntry> items) {
            return (items ?? new List<SearchEntry>()).Where(e => e != null && !String.IsNullOrWhiteSpace(e.term) && Codes.Contains(e.code)).ToList();
        }
        internal void LoadData() {
            try {
                // File.Exists ukrywa błędy dostępu. Odczyt rozróżnia brak pliku od awarii.
                data = json.Deserialize<SearchData>(File.ReadAllText(file, Encoding.UTF8));
                if (data == null) throw new InvalidDataException(T("Pusty plik danych."));
                data.history = Clean(data.history).Take(50).ToList(); data.favorites = Clean(data.favorites);
            } catch (FileNotFoundException) { return; }
            catch (DirectoryNotFoundException) { return; }
            catch (Exception ex) {
                // Nie nadpisuj uszkodzonego lub niedostępnego pliku.
                data = new SearchData(); storageReadable = false;
                Error(T("Nie można odczytać danych. Zapis wyłączony do następnego uruchomienia.\n") + ex.Message);
            }
        }
        internal bool SaveData() {
            if (!storageReadable) { Error(T("Zapis wyłączony: nie udało się odczytać poprzednich danych.")); return false; }
            string tmp = Path.Combine(Path.GetDirectoryName(file), "searches." + Guid.NewGuid().ToString("N") + ".tmp");
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(tmp, json.Serialize(data), new UTF8Encoding(true));
                // Atomowa zamiana, z zachowaniem kopii poprzedniego pliku.
                if (File.Exists(file)) File.Replace(tmp, file, file + ".bak"); else File.Move(tmp, file);
                return true;
            } catch (Exception ex) { Error(T("Błąd zapisu: ") + ex.Message); return false; }
            finally { try { if (File.Exists(tmp)) File.Delete(tmp); } catch (Exception) { } }
        }
        SearchEntry Current() {
            string term = query.Text.Trim();
            if (term.Length == 0 || country.SelectedIndex < 0) { query.Focus(); return null; }
            var entry = ReadFilters(); entry.term = term; return entry;
        }
        internal static bool Same(SearchEntry a, SearchEntry b) { return String.Equals(a.term,b.term,StringComparison.OrdinalIgnoreCase) && a.code == b.code && a.fast == b.fast && a.choice == b.choice && a.free == b.free && a.discount == b.discount && a.superprice == b.superprice && a.elite == b.elite && a.rating4 == b.rating4 && SearchUrl.NormalizeSort(a.sort) == SearchUrl.NormalizeSort(b.sort) && a.smart == b.smart && (!a.smart || (SmartSearch.NormalizeKind(a.kind) == SmartSearch.NormalizeKind(b.kind) && String.Equals(SmartSearch.Normalize(a.requirements), SmartSearch.Normalize(b.requirements), StringComparison.OrdinalIgnoreCase))); }
        internal static List<SearchEntry> Prepend(List<SearchEntry> items, SearchEntry entry, int limit) {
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
                dlg.Text = favorite ? T("Ulubione wyszukiwania") : T("Historia wyszukiwania");
                dlg.Font = Font; dlg.AutoScaleDimensions = new SizeF(96,96); dlg.AutoScaleMode = AutoScaleMode.Dpi;
                dlg.ClientSize = new Size(340,280); dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog; dlg.MaximizeBox = false; dlg.MinimizeBox = false;
                dlg.BackColor = Dark; dlg.ForeColor = ForeColor; dlg.TopMost = TopMost;
                ListBox list = new ListBox { BackColor = Field, ForeColor = ForeColor };
                list.SetBounds(10,10,320,215); dlg.Controls.Add(list);
                foreach (var e in items) {
                    var tags = new List<string>();
                    if (e.fast) tags.Add(T("Szybko")); if (e.choice) tags.Add(T("Choice")); if (e.free) tags.Add(T("Dostawa")); if (e.discount) tags.Add(T("Zniżka")); if (e.superprice) tags.Add(T("Supercena")); if (e.elite) tags.Add(T("Elite -5%")); if (e.rating4) tags.Add(T("★★★★ i więcej"));
                    string order = SearchUrl.NormalizeSort(e.sort);
                    if (order.Length > 0) tags.Add(order == "price_asc" ? T("Cena ↑") : order == "price_desc" ? T("Cena ↓") : T("Zamówienia"));
                    list.Items.Add("[" + (e.code.Length == 0 ? "ALL" : e.code) + "] " + SmartSearch.Build(e) + (tags.Count == 0 ? "" : " | " + String.Join(", ", tags)));
                }
                list.HorizontalScrollbar = true;
                Button load = DialogButton(dlg,T("Wczytaj"),10,DialogResult.OK);
                Button del = DialogButton(dlg,T("Usuń wpis"),120,DialogResult.Abort);
                Button cancel = DialogButton(dlg,T("Zamknij"),230,DialogResult.Cancel);
                dlg.AcceptButton = load; dlg.CancelButton = cancel;
                load.Enabled = del.Enabled = list.Items.Count > 0;
                if (list.Items.Count > 0) list.SelectedIndex = 0;
                PaintTree(dlg);
                DialogResult result = dlg.ShowDialog(this); int idx = list.SelectedIndex;
                if (idx < 0 || idx >= items.Count) return;
                SearchEntry selected = items[idx];
                if (result == DialogResult.OK) { query.Text = selected.term; ApplyFilters(selected); SetExpanded(CountFilters(selected) > 0); query.Focus(); }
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
