using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Newtonsoft.Json;

namespace Meine_Erinnerungs_app
{
    public partial class MainWindow : Window
    {
        // Damit das Toast-Fenster das Hauptfenster erreichen kann
        public static MainWindow Current { get; private set; }

        // Aktuell eingestellte Uhrzeit im Formular
        private int stunden = 0;
        private int minuten = 0;
        private int sekunden = 0;

        private DispatcherTimer zeitgeber;
        private Termin terminInBearbeitung = null;   // null = es wird gerade ein NEUER Termin angelegt

        // Speicherort: im AppData-Ordner des Benutzers (dort darf die App immer schreiben)
        private static readonly string speicherOrdner = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Meine_Erinnerungs_app");
        private static readonly string speicherPfad = Path.Combine(speicherOrdner, "termine.json");
        private static readonly string altPfad = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "termine.json");

        public ObservableCollection<Termin> Termine { get; set; }

        // ---------- Farben (einmal angelegt und eingefroren = schnell) ----------
        private static SolidColorBrush Pinsel(byte a, byte r, byte g, byte b)
        {
            var pinsel = new SolidColorBrush(Color.FromArgb(a, r, g, b));
            pinsel.Freeze();
            return pinsel;
        }

        // Normaler Termin: neutrales Grau + türkise Akzentfarbe
        private static readonly Brush NormalHintergrund = Pinsel(210, 37, 37, 37);
        private static readonly Brush NormalRand = Pinsel(200, 100, 210, 180);

        private static readonly Brush BaldHintergrund = Pinsel(220, 45, 50, 60);       // unter 5 Minuten
        private static readonly Brush BaldRand = Pinsel(255, 255, 213, 79);

        private static readonly Brush GleichHintergrund = Pinsel(220, 60, 35, 70);     // unter 1 Minute
        private static readonly Brush GleichRand = Pinsel(255, 255, 112, 67);

        private static readonly Brush AbgelaufenHintergrund = Pinsel(230, 120, 15, 45); // abgelaufen, nicht bestätigt
        private static readonly Brush AbgelaufenRand = Pinsel(255, 255, 64, 129);

        private static readonly Brush ErledigtHintergrund = Pinsel(140, 55, 61, 76);   // bestätigt
        private static readonly Brush ErledigtRand = Pinsel(180, 90, 98, 117);
        private static readonly Brush ErledigtBalken = Pinsel(255, 120, 128, 145);

        public MainWindow()
        {
            InitializeComponent();
            Current = this;

            Termine = new ObservableCollection<Termin>();
            ErgebnisListBox.ItemsSource = Termine;

            TermineLaden();
            ZeitgeberStarten();
            AnzeigeAktualisieren();
            TerminePruefen();
        }

        // =====================================================================
        //  Speichern und Laden
        // =====================================================================

        private void TermineSpeichern()
        {
            try
            {
                Directory.CreateDirectory(speicherOrdner);
                string json = JsonConvert.SerializeObject(Termine, Formatting.Indented);
                File.WriteAllText(speicherPfad, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Speichern-Fehler: {ex.Message}");
            }
        }

        private void TermineLaden()
        {
            try
            {
                // Einmalig: alte Datei neben der EXE übernehmen
                string quelle = speicherPfad;
                if (!File.Exists(quelle) && File.Exists(altPfad))
                    quelle = altPfad;

                if (!File.Exists(quelle))
                    return;

                string json = File.ReadAllText(quelle);
                var geladene = JsonConvert.DeserializeObject<List<Termin>>(json);
                if (geladene == null)
                    return;

                // Die Farben setzt gleich TerminePruefen(), hier ist nichts nötig.
                foreach (var termin in geladene)
                    Termine.Add(termin);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Laden-Fehler: {ex.Message}");
                MessageBox.Show($"Die gespeicherten Termine konnten nicht geladen werden:\n{ex.Message}",
                    "Ladefehler", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            TermineSpeichern();
            base.OnClosing(e);
        }

        // =====================================================================
        //  Uhrzeit-Eingabe (Plus/Minus-Knöpfe)
        // =====================================================================

        private void StundenHoch_Klick(object sender, RoutedEventArgs e) { stunden = (stunden + 1) % 24; AnzeigeAktualisieren(); }
        private void StundenRunter_Klick(object sender, RoutedEventArgs e) { stunden = (stunden + 23) % 24; AnzeigeAktualisieren(); }
        private void MinutenHoch_Klick(object sender, RoutedEventArgs e) { minuten = (minuten + 1) % 60; AnzeigeAktualisieren(); }
        private void MinutenRunter_Klick(object sender, RoutedEventArgs e) { minuten = (minuten + 59) % 60; AnzeigeAktualisieren(); }
        private void SekundenHoch_Klick(object sender, RoutedEventArgs e) { sekunden = (sekunden + 1) % 60; AnzeigeAktualisieren(); }
        private void SekundenRunter_Klick(object sender, RoutedEventArgs e) { sekunden = (sekunden + 59) % 60; AnzeigeAktualisieren(); }

        private void AnzeigeAktualisieren()
        {
            StundenTextBox.Text = stunden.ToString("D2");
            MinutenTextBox.Text = minuten.ToString("D2");
            SekundenTextBox.Text = sekunden.ToString("D2");
        }

        private void HeuteKnopf_Klick(object sender, RoutedEventArgs e)
        {
            DatumTextBox.SelectedDate = DateTime.Today;
        }

        // Liest die Textfelder aus. Ungültige Eingaben werden ignoriert (alter Wert bleibt).
        private void ZeitAusFeldernLesen()
        {
            if (int.TryParse(StundenTextBox.Text, out int std) && std >= 0 && std < 24) stunden = std;
            if (int.TryParse(MinutenTextBox.Text, out int min) && min >= 0 && min < 60) minuten = min;
            if (int.TryParse(SekundenTextBox.Text, out int sek) && sek >= 0 && sek < 60) sekunden = sek;
        }

        // =====================================================================
        //  Termin hinzufügen / aktualisieren / bearbeiten
        // =====================================================================

        private void HinzufuegenKnopf_Klick(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(GrundTextBox.Text) || !DatumTextBox.SelectedDate.HasValue)
            {
                MessageBox.Show("Bitte Beschreibung und Datum eingeben!");
                return;
            }

            ZeitAusFeldernLesen();

            DateTime zeitpunkt = DatumTextBox.SelectedDate.Value.Date.Add(new TimeSpan(stunden, minuten, sekunden));

            if (zeitpunkt < DateTime.Now.AddMinutes(-1))
            {
                MessageBox.Show($"Die Zeit liegt in der Vergangenheit!\nEingegebene Zeit: {zeitpunkt}\nAktuelle Zeit: {DateTime.Now}");
                return;
            }

            // Beim Bearbeiten nehmen wir den bestehenden Termin, sonst legen wir einen neuen an.
            Termin termin = terminInBearbeitung ?? new Termin();

            termin.Grund = GrundTextBox.Text.Trim();
            termin.Zeitpunkt = zeitpunkt;
            termin.CreatedAt = DateTime.Now;
            termin.AlarmTriggered = false;
            termin.FiveMinutesWarning = false;
            termin.IstBestaetigt = false;

            if (terminInBearbeitung == null)
                Termine.Add(termin);

            BearbeitungBeenden();   // setzt auch das Formular zurück
            TermineSpeichern();
            TerminePruefen();
        }

        // Wird vom Border im XAML bei jedem Linksklick aufgerufen.
        private void TerminEintrag_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ChangedButton != System.Windows.Input.MouseButton.Left)
                return;
            if (!(sender is FrameworkElement element) || !(element.DataContext is Termin termin))
                return;

            // Doppelklick = bearbeiten
            if (e.ClickCount == 2)
            {
                TerminZumBearbeitenLaden(termin);
                e.Handled = true;
                return;
            }

            // Einzelklick = abgelaufenen Termin bestätigen
            if (termin.AlarmTriggered && !termin.IstBestaetigt)
            {
                termin.IstBestaetigt = true;
                TermineSpeichern();
                TerminePruefen();
            }
        }

        private void TerminZumBearbeitenLaden(Termin termin)
        {
            terminInBearbeitung = termin;

            GrundTextBox.Text = termin.Grund;
            DatumTextBox.SelectedDate = termin.Zeitpunkt.Date;

            stunden = termin.Zeitpunkt.Hour;
            minuten = termin.Zeitpunkt.Minute;
            sekunden = termin.Zeitpunkt.Second;
            AnzeigeAktualisieren();

            FormTitelText.Text = "Termin bearbeiten";
            AddButton.Content = "AKTUALISIEREN";
            AbbrechenButton.Visibility = Visibility.Visible;
        }

        private void AbbrechenKnopf_Klick(object sender, RoutedEventArgs e)
        {
            BearbeitungBeenden();
        }

        // Setzt das Formular auf "Neuer Termin" zurück
        private void BearbeitungBeenden()
        {
            terminInBearbeitung = null;
            FormTitelText.Text = "Neuer Termin";
            AddButton.Content = "TERMIN HINZUFUEGEN";
            AbbrechenButton.Visibility = Visibility.Collapsed;
            GrundTextBox.Text = "";
            DatumTextBox.SelectedDate = null;
            stunden = 0;
            minuten = 0;
            sekunden = 0;
            AnzeigeAktualisieren();
        }

        // =====================================================================
        //  Löschen
        // =====================================================================

        private void LoeschenKnopf_Klick(object sender, RoutedEventArgs e)
        {
            if (!(ErgebnisListBox.SelectedItem is Termin ausgewaehlt))
                return;

            if (ausgewaehlt == terminInBearbeitung)
                BearbeitungBeenden();

            var listenEintrag = ErgebnisListBox.ItemContainerGenerator.ContainerFromItem(ausgewaehlt) as ListBoxItem;

            if (listenEintrag == null)
            {
                TerminEntfernen(ausgewaehlt);
                return;
            }

            // Kurzes, dezentes Ausblenden, danach entfernen
            var ausblenden = new DoubleAnimation(1.0, 0.0, TimeSpan.FromSeconds(0.25));
            ausblenden.Completed += (s, args) => TerminEntfernen(ausgewaehlt);
            listenEintrag.BeginAnimation(OpacityProperty, ausblenden);
        }

        private void TerminEntfernen(Termin termin)
        {
            Termine.Remove(termin);
            TermineSpeichern();
        }

        private void ErgebnisListe_AuswahlGeaendert(object sender, SelectionChangedEventArgs e)
        {
            DeleteButton.IsEnabled = ErgebnisListBox.SelectedItem != null;
        }

        // =====================================================================
        //  Timer: läuft jede Sekunde und prüft alle Termine
        // =====================================================================

        private void ZeitgeberStarten()
        {
            zeitgeber = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            zeitgeber.Tick += (s, e) => TerminePruefen();
            zeitgeber.Start();
        }

        // Wird vom Toast-Fenster ("Zum Termin") aufgerufen
        public void ZuTerminSpringen(Termin termin)
        {
            try
            {
                if (WindowState == WindowState.Minimized)
                    WindowState = WindowState.Normal;

                Show();
                Activate();
                Topmost = true;    // kurz nach vorne holen ...
                Topmost = false;   // ... und wieder normal
                Focus();

                if (termin != null && Termine.Contains(termin))
                {
                    ErgebnisListBox.SelectedItem = termin;
                    ErgebnisListBox.ScrollIntoView(termin);

                    // Eintrag 1,5 Sekunden hervorheben
                    termin.IsHighlightFlash = true;
                    var flashTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
                    flashTimer.Tick += (s, e) =>
                    {
                        flashTimer.Stop();
                        termin.IsHighlightFlash = false;
                    };
                    flashTimer.Start();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ZuTerminSpringen-Fehler: {ex.Message}");
            }
        }

        private void TerminePruefen()
        {
            DateTime jetzt = DateTime.Now;
            bool etwasGeaendert = false;   // wenn true, speichern wir am Ende

            foreach (var termin in Termine)
            {
                TimeSpan differenz = termin.Zeitpunkt - jetzt;

                termin.ProgressValue = FortschrittBerechnen(termin, jetzt);
                termin.CountdownText = CountdownTextBauen(termin, differenz);

                // --- 5-Minuten-Warnung: einmalig, sobald weniger als 5 Minuten übrig sind ---
                if (differenz > TimeSpan.Zero && differenz <= TimeSpan.FromMinutes(5) && !termin.FiveMinutesWarning)
                {
                    termin.FiveMinutesWarning = true;
                    etwasGeaendert = true;
                    ToastZeigen($"5 MINUTEN!\n\n{termin.Grund}\n\nUm {termin.Uhrzeit}", false, termin);
                }

                // --- Alarm: einmalig, sobald der Termin erreicht ist ---
                if (differenz <= TimeSpan.Zero && !termin.AlarmTriggered)
                {
                    termin.AlarmTriggered = true;
                    etwasGeaendert = true;
                    ToastZeigen($"{termin.Grund}\n\n{termin.Datum} um {termin.Uhrzeit}", true, termin);
                }

                // --- Aussehen je nach Zustand ---
                if (differenz <= TimeSpan.Zero)
                {
                    if (termin.IstBestaetigt)
                        StilSetzen(termin, ErledigtHintergrund, ErledigtRand, ErledigtBalken, false);
                    else
                        StilSetzen(termin, AbgelaufenHintergrund, AbgelaufenRand, AbgelaufenRand, true);
                }
                else if (differenz <= TimeSpan.FromMinutes(1))
                    StilSetzen(termin, GleichHintergrund, GleichRand, GleichRand, true);
                else if (differenz <= TimeSpan.FromMinutes(5))
                    StilSetzen(termin, BaldHintergrund, BaldRand, BaldRand, false);
                else
                    StilSetzen(termin, NormalHintergrund, NormalRand, NormalRand, false);
            }

            if (etwasGeaendert)
                TermineSpeichern();

            Sortieren(jetzt);
        }

        private static double FortschrittBerechnen(Termin termin, DateTime jetzt)
        {
            double gesamt = (termin.Zeitpunkt - termin.CreatedAt).TotalSeconds;
            if (gesamt <= 0)
                return 100;

            double vergangen = (jetzt - termin.CreatedAt).TotalSeconds;
            return Math.Min(100, Math.Max(0, vergangen / gesamt * 100));
        }

        private static string CountdownTextBauen(Termin termin, TimeSpan differenz)
        {
            if (differenz.TotalSeconds <= 0)
                return termin.IstBestaetigt ? "Erledigt" : "ABGELAUFEN - NICHT BESTAETIGT!";
            if (differenz.TotalDays >= 1)
                return $"In {(int)differenz.TotalDays} Tag(en) {differenz.Hours}h {differenz.Minutes}m";
            if (differenz.TotalHours >= 1)
                return $"In {differenz.Hours}h {differenz.Minutes}m {differenz.Seconds}s";
            if (differenz.TotalMinutes >= 1)
                return $"In {differenz.Minutes}m {differenz.Seconds}s";
            return $"In {differenz.Seconds}s - GLEICH!";
        }

        private static void StilSetzen(Termin termin, Brush hintergrund, Brush rand, Brush balken, bool blinken) // das ist der Konstruktor für die Anzeige, der die Farben setzt.
                                                                                                                 // Die Farben werden nicht gespeichert, sondern nur für die Anzeige verwendet.
        {
            termin.Background = hintergrund;
            termin.BorderBrush = rand;
            termin.ProgressBarColor = balken;
            termin.ShouldBlink = blinken;
        }

        private void ToastZeigen(string text, bool dauerhaft, Termin termin)
        {
            try
            {
                var toast = new ToastNotificationWindow(text, dauerhaft, termin);
                toast.Show();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Toast-Anzeige-Fehler: {ex.Message}");
            }
        }

        // Reihenfolge: 1. abgelaufen und unbestätigt, 2. kommende Termine, 3. erledigte.
        // Innerhalb der Gruppe nach Zeit.
        private void Sortieren(DateTime jetzt)
        {
            var sortiert = Termine
                .OrderBy(t => SortGruppe(t, jetzt))
                .ThenBy(t => t.Zeitpunkt)
                .ToList();

            for (int i = 0; i < sortiert.Count; i++)
            {
                int aktuell = Termine.IndexOf(sortiert[i]);
                if (aktuell != i)
                    Termine.Move(aktuell, i);
            }
        }

        private static int SortGruppe(Termin t, DateTime jetzt)
        {
            if (t.Zeitpunkt <= jetzt && !t.IstBestaetigt) return 0;
            if (t.Zeitpunkt > jetzt) return 1;
            return 2;
        }
    }
}