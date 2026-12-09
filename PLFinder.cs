using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Reflection;

[assembly: AssemblyTitle("AliExpress PL Finder")]
[assembly: AssemblyCompany("amlet3D")]
[assembly: AssemblyProduct("AliExpress PL Finder")]
[assembly: AssemblyVersion("1.4.0.0")]
[assembly: AssemblyFileVersion("1.4.0.0")]

namespace Amlet3D {
    // Zachowanie nazw pól zapewnia zgodność z JSON z wersji PowerShell.
    public sealed class SearchEntry {
        public string term { get; set; }
        public string code { get; set; }
    }
    public sealed class SearchData {
        public List<SearchEntry> history { get; set; }
        public List<SearchEntry> favorites { get; set; }
        public SearchData() { history = new List<SearchEntry>(); favorites = new List<SearchEntry>(); }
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
        static readonly string[] Names = { "Polska", "Czechy", "Niemcy", "Słowacja", "Hiszpania", "Francja", "Włochy", "Wszystkie" };
        static readonly string[] Codes = { "PL", "CZ", "DE", "SK", "ES", "FR", "IT", "" };
        static readonly Color Orange = ColorTranslator.FromHtml("#FF4713"), Dark = ColorTranslator.FromHtml("#201817"), Field = ColorTranslator.FromHtml("#342522");
        readonly TextBox query;
        readonly ComboBox country;
        readonly string file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "amlet3D", "PLFinder", "searches.json");
        readonly JavaScriptSerializer json = new JavaScriptSerializer();
        SearchData data = new SearchData();
        bool storageReadable = true;
        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        public Finder() {
            Text = "AliExpress PL Finder 1.4";
            Font = new Font("Segoe UI", 10);
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(340, 330);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            BackColor = Dark; ForeColor = Color.WhiteSmoke; TopMost = true;
            Label title = Put(new Label(), "AliExpress PL Finder", 0, 0, 242, 38);
            title.Font = new Font("Segoe UI", 14, FontStyle.Bold); title.BackColor = Orange;
            title.ForeColor = Color.White; title.TextAlign = ContentAlignment.MiddleCenter;
            Label logo = Put(new Label(), "amlet3D", 242, 0, 98, 38);
            logo.Font = new Font("Segoe UI", 11, FontStyle.Bold); logo.BackColor = ColorTranslator.FromHtml("#B92C12");
            logo.ForeColor = Color.White; logo.TextAlign = ContentAlignment.MiddleCenter;
            CheckBox pin = Put(new CheckBox(), "Na wierzchu", 12, 43, 200, 24);
            pin.Checked = true; pin.CheckedChanged += delegate { TopMost = pin.Checked; };
            Put(new Label(), "Szukany produkt", 12, 75, 310, 20);
            query = Put(new TextBox(), "", 12, 98, 316, 28); query.BackColor = Field; query.ForeColor = ForeColor;
            Put(new Label(), "Magazyn wysyłkowy", 12, 135, 310, 20);
            country = Put(new ComboBox(), "", 12, 158, 316, 28);
            country.DropDownStyle = ComboBoxStyle.DropDownList; country.Items.AddRange(Names); country.SelectedIndex = 0;
            Button search = MakeButton("Szukaj na AliExpress", 12, 199, 316, 36, Orange);
            search.Click += delegate { Search(); }; AcceptButton = search;
            MakeButton("★ Zapisz", 12, 243, 100, 32, Field).Click += delegate { SaveFavorite(); };
            MakeButton("Ulubione", 120, 243, 100, 32, Field).Click += delegate { ShowSaved(true); };
            MakeButton("Historia", 228, 243, 100, 32, Field).Click += delegate { ShowSaved(false); };
            Label note = Put(new Label(), "Sprawdź kraj wysyłki w ofercie. AliExpress\nmoże pominąć filtr magazynu.", 12, 283, 316, 43);
            note.ForeColor = Color.Silver;
            Shown += delegate { int orange = 0x001347FF, white = 0x00FFFFFF;
                try { DwmSetWindowAttribute(Handle, 35, ref orange, 4); DwmSetWindowAttribute(Handle, 36, ref white, 4); } catch (Exception) { }
                LoadData(); query.Focus();
            };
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
            return new SearchEntry { term = term, code = Codes[country.SelectedIndex] };
        }
        static bool Same(SearchEntry a, SearchEntry b) { return String.Equals(a.term,b.term,StringComparison.OrdinalIgnoreCase) && a.code == b.code; }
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
                string url = "https://www.aliexpress.com/wholesale?SearchText=" + Uri.EscapeDataString(entry.term);
                if (entry.code.Length != 0) url += "&shipFromCountry=" + entry.code;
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
                foreach (var e in items) list.Items.Add("[" + (e.code.Length == 0 ? "ALL" : e.code) + "] " + e.term);
                Button load = DialogButton(dlg,"Wczytaj",10,DialogResult.OK);
                Button del = DialogButton(dlg,"Usuń wpis",120,DialogResult.Abort);
                Button cancel = DialogButton(dlg,"Zamknij",230,DialogResult.Cancel);
                dlg.AcceptButton = load; dlg.CancelButton = cancel;
                load.Enabled = del.Enabled = list.Items.Count > 0;
                if (list.Items.Count > 0) list.SelectedIndex = 0;
                DialogResult result = dlg.ShowDialog(this); int idx = list.SelectedIndex;
                if (idx < 0 || idx >= items.Count) return;
                SearchEntry selected = items[idx];
                if (result == DialogResult.OK) { query.Text = selected.term; country.SelectedIndex = Array.IndexOf(Codes, selected.code); query.Focus(); }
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
