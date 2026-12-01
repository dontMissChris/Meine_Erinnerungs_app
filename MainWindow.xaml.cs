using System;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.IO;
using Newtonsoft.Json;

namespace Meine_Erinnerungs_app
{
    public partial class MainWindow : Window
    {
        public static MainWindow Current { get; private set; }

        private int stunden = 0;
        private int minuten = 0;
        private int sekunden = 0;
        private DispatcherTimer zeitgeber;
        private HashSet<Termin> blinkendeTermine = new HashSet<Termin>();

        private Termin terminInBearbeitung = null;

        // NEU: robuste Doppelklick-Erkennung ohne Timer-Falle
        private DateTime letzterKlickZeitpunkt = DateTime.MinValue;
        private Termin letzterKlickTermin = null;
        private const int DoppelklickSchwelleMs = 400;

        private readonly string speicherPfad = System.IO.Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "termine.json");

        public ObservableCollection<Termin> Termine { get; set; }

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

        private void TermineSpeichern()
        {
            try
            {
                var json = JsonConvert.SerializeObject(Termine, Formatting.Indented);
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
                if (!File.Exists(speicherPfad))
                    return;

                var json = File.ReadAllText(speicherPfad);
                var geladeneTermine = JsonConvert.DeserializeObject<List<Termin>>(json);

                if (geladeneTermine == null)
                    return;

                foreach (var termin in geladeneTermine)
                {
                    termin.Background = new SolidColorBrush(Color.FromArgb(200, 40, 40, 40));
                    termin.BorderBrush = new SolidColorBrush(Color.FromArgb(180, 120, 120, 120));
                    termin.ProgressBarColor = new SolidColorBrush(Colors.LimeGreen);
                    Termine.Add(termin);
                }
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

        private void StundenHoch_Klick(object sender, RoutedEventArgs e)
        {
            stunden = (stunden + 1) % 24;
            AnzeigeAktualisieren();
        }

        private void StundenRunter_Klick(object sender, RoutedEventArgs e)
        {
            stunden = (stunden - 1 + 24) % 24;
            AnzeigeAktualisieren();
        }

        private void MinutenHoch_Klick(object sender, RoutedEventArgs e)
        {
            minuten = (minuten + 1) % 60;
            AnzeigeAktualisieren();
        }

        private void MinutenRunter_Klick(object sender, RoutedEventArgs e)
        {
            minuten = (minuten - 1 + 60) % 60;
            AnzeigeAktualisieren();
        }

        private void SekundenHoch_Klick(object sender, RoutedEventArgs e)
        {
            sekunden = (sekunden + 1) % 60;
            AnzeigeAktualisieren();
        }

        private void SekundenRunter_Klick(object sender, RoutedEventArgs e)
        {
            sekunden = (sekunden - 1 + 60) % 60;
            AnzeigeAktualisieren();
        }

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

        private void HinzufuegenKnopf_Klick(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(GrundTextBox.Text) || !DatumTextBox.SelectedDate.HasValue)
            {
                MessageBox.Show("Bitte Beschreibung und Datum eingeben!");
                return;
            }

            if (int.TryParse(StundenTextBox.Text, out int std) && std >= 0 && std < 24)
                stunden = std;
            if (int.TryParse(MinutenTextBox.Text, out int min) && min >= 0 && min < 60)
                minuten = min;
            if (int.TryParse(SekundenTextBox.Text, out int sek) && sek >= 0 && sek < 60)
                sekunden = sek;

            DateTime zeitpunkt = DatumTextBox.SelectedDate.Value.Date.Add(new TimeSpan(stunden, minuten, sekunden));

            if (zeitpunkt < DateTime.Now.AddMinutes(-1))
            {
                MessageBox.Show($"Die Zeit liegt in der Vergangenheit!\nEingegebene Zeit: {zeitpunkt}\nAktuelle Zeit: {DateTime.Now}");
                return;
            }

            TimeSpan differenz = zeitpunkt - DateTime.Now;

            if (terminInBearbeitung != null)
            {
                terminInBearbeitung.Grund = GrundTextBox.Text.Trim();
                terminInBearbeitung.Datum = DatumTextBox.SelectedDate.Value.ToShortDateString();
                terminInBearbeitung.Uhrzeit = $"{stunden:D2}:{minuten:D2}:{sekunden:D2}";
                terminInBearbeitung.Zeitpunkt = zeitpunkt;
                terminInBearbeitung.CreatedAt = DateTime.Now;
                terminInBearbeitung.AlarmTriggered = false;
                terminInBearbeitung.FiveMinutesWarning = false;
                terminInBearbeitung.IstBestaetigt = false;

                BearbeitungBeenden();
                TermineSpeichern();
                TerminePruefen();
            }
            else
            {
                Brush hintergrund = new SolidColorBrush(Color.FromArgb(200, 40, 40, 40));
                Brush rand;

                if (differenz <= TimeSpan.FromMinutes(1))
                    rand = new SolidColorBrush(Color.FromArgb(255, 255, 0, 0));
                else if (differenz <= TimeSpan.FromMinutes(2))
                    rand = new SolidColorBrush(Color.FromArgb(255, 255, 80, 0));
                else if (differenz <= TimeSpan.FromMinutes(3))
                    rand = new SolidColorBrush(Color.FromArgb(255, 255, 150, 0));
                else if (differenz <= TimeSpan.FromMinutes(5))
                    rand = new SolidColorBrush(Color.FromArgb(255, 255, 200, 0));
                else
                    rand = new SolidColorBrush(Color.FromArgb(180, 120, 120, 120));

                var termin = new Termin
                {
                    Grund = GrundTextBox.Text.Trim(),
                    Datum = DatumTextBox.SelectedDate.Value.ToShortDateString(),
                    Uhrzeit = $"{stunden:D2}:{minuten:D2}:{sekunden:D2}",
                    Zeitpunkt = zeitpunkt,
                    CreatedAt = DateTime.Now,
                    Background = hintergrund,
                    BorderBrush = rand,
                    ProgressBarColor = new SolidColorBrush(Colors.LimeGreen),
                    ItemScale = 1.0
                };

                Termine.Add(termin);
                TermineSpeichern();
                TerminePruefen();
            }

            GrundTextBox.Text = "";
            DatumTextBox.SelectedDate = null;
            stunden = 0;
            minuten = 0;
            sekunden = 0;
            AnzeigeAktualisieren();
        }

        // NEU: Robuste Klick-Erkennung direkt am Border (MouseLeftButtonDown statt Up),
        // vergleicht Zeitstempel selbst statt sich auf e.ClickCount/EventSetter zu verlassen.
        private void TerminEintrag_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (!(sender is FrameworkElement element) || !(element.DataContext is Termin termin))
                return;
            if (e.ChangedButton != System.Windows.Input.MouseButton.Left)
                return;

            DateTime jetzt = DateTime.Now;
            bool istDoppelklick =
                termin == letzterKlickTermin &&
                (jetzt - letzterKlickZeitpunkt).TotalMilliseconds <= DoppelklickSchwelleMs;

            if (istDoppelklick)
            {
                letzterKlickTermin = null;
                letzterKlickZeitpunkt = DateTime.MinValue;

                TerminZumBearbeitenLaden(termin);
                e.Handled = true;
                return;
            }

            letzterKlickTermin = termin;
            letzterKlickZeitpunkt = jetzt;

            // Bestätigen erfolgt sofort bei Einzelklick. Da der Doppelklick durch den Zeitstempel-
            // Vergleich separat erkannt wird, gibt es hier keine Verzögerung und keinen Konflikt.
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
            if (DateTime.TryParse(termin.Datum, out DateTime datum))
                DatumTextBox.SelectedDate = datum;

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

        private void LoeschenKnopf_Klick(object sender, RoutedEventArgs e)
        {
            if (ErgebnisListBox.SelectedItem is Termin ausgewaehlt)
            {
                if (ausgewaehlt == terminInBearbeitung)
                    BearbeitungBeenden();

                var listenEintrag = ErgebnisListBox.ItemContainerGenerator.ContainerFromItem(ausgewaehlt) as ListBoxItem;
                if (listenEintrag != null)
                {
                    var animationsAblauf = new Storyboard();

                    var ausblenden = new DoubleAnimation
                    {
                        From = 1.0,
                        To = 0.0,
                        Duration = TimeSpan.FromSeconds(0.8),
                        EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
                    };
                    Storyboard.SetTarget(ausblenden, listenEintrag);
                    Storyboard.SetTargetProperty(ausblenden, new PropertyPath("Opacity"));

                    var skalierungX = new DoubleAnimation
                    {
                        From = 1.0,
                        To = 0.5,
                        Duration = TimeSpan.FromSeconds(0.8),
                        EasingFunction = new ExponentialEase { EasingMode = EasingMode.EaseIn, Exponent = 3 }
                    };
                    var skalierungY = new DoubleAnimation
                    {
                        From = 1.0,
                        To = 0.5,
                        Duration = TimeSpan.FromSeconds(0.8),
                        EasingFunction = new ExponentialEase { EasingMode = EasingMode.EaseIn, Exponent = 3 }
                    };

                    var transformGruppe = new TransformGroup();
                    var skalierung = new ScaleTransform(1, 1, 0.5, 0.5);
                    transformGruppe.Children.Add(skalierung);
                    listenEintrag.RenderTransform = transformGruppe;
                    listenEintrag.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);

                    Storyboard.SetTarget(skalierungX, skalierung);
                    Storyboard.SetTargetProperty(skalierungX, new PropertyPath("ScaleX"));
                    Storyboard.SetTarget(skalierungY, skalierung);
                    Storyboard.SetTargetProperty(skalierungY, new PropertyPath("ScaleY"));

                    animationsAblauf.Children.Add(ausblenden);
                    animationsAblauf.Children.Add(skalierungX);
                    animationsAblauf.Children.Add(skalierungY);

                    animationsAblauf.Completed += (s, args) =>
                    {
                        Termine.Remove(ausgewaehlt);
                        TermineSpeichern();
                    };

                    animationsAblauf.Begin();
                }
                else
                {
                    Termine.Remove(ausgewaehlt);
                    TermineSpeichern();
                }
            }
        }

        private void ErgebnisListe_AuswahlGeaendert(object sender, SelectionChangedEventArgs e)
        {
            DeleteButton.IsEnabled = ErgebnisListBox.SelectedItem != null;
        }

        private void ZeitgeberStarten()
        {
            zeitgeber = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            zeitgeber.Tick += (s, e) => TerminePruefen();
            zeitgeber.Start();
        }

        public void ZuTerminSpringen(Termin termin)
        {
            try
            {
                if (WindowState == WindowState.Minimized)
                    WindowState = WindowState.Normal;

                Show();
                Activate();
                Topmost = true;
                Topmost = false;
                Focus();

                if (termin != null && Termine.Contains(termin))
                {
                    ErgebnisListBox.SelectedItem = termin;
                    ErgebnisListBox.ScrollIntoView(termin);

                    termin.IsHighlightFlash = true;
                    var flashTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
                    flashTimer.Tick += (s, e) =>
                    {
                        termin.IsHighlightFlash = false;
                        flashTimer.Stop();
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
            foreach (var termin in Termine)
            {
                TimeSpan differenz = termin.Zeitpunkt - DateTime.Now;
                TimeSpan gesamtZeit = termin.Zeitpunkt - termin.CreatedAt;

                if (gesamtZeit.TotalSeconds > 0)
                {
                    double vergangen = (DateTime.Now - termin.CreatedAt).TotalSeconds;
                    double fortschritt = (vergangen / gesamtZeit.TotalSeconds) * 100;
                    termin.ProgressValue = Math.Min(100, Math.Max(0, fortschritt));
                }
                else
                {
                    termin.ProgressValue = 100;
                }

                if (differenz.TotalSeconds > 0)
                {
                    if (differenz.TotalDays >= 1)
                        termin.CountdownText = $"In {(int)differenz.TotalDays} Tag(en) {differenz.Hours}h {differenz.Minutes}m";
                    else if (differenz.TotalHours >= 1)
                        termin.CountdownText = $"In {differenz.Hours}h {differenz.Minutes}m {differenz.Seconds}s";
                    else if (differenz.TotalMinutes >= 1)
                        termin.CountdownText = $"In {differenz.Minutes}m {differenz.Seconds}s";
                    else
                        termin.CountdownText = $"In {differenz.Seconds}s - GLEICH!";
                }
                else
                {
                    termin.CountdownText = termin.IstBestaetigt ? "Erledigt" : "ABGELAUFEN - NICHT BESTAETIGT!";
                }

                if (differenz <= TimeSpan.Zero)
                {
                    if (!termin.AlarmTriggered)
                    {
                        termin.AlarmTriggered = true;

                        Dispatcher.BeginInvoke(new Action(() =>
                        {
                            try
                            {
                                var toast = new ToastNotificationWindow(
                                    $"{termin.Grund}\n\n{termin.Datum} um {termin.Uhrzeit}",
                                    isPersistent: true,
                                    termin: termin);
                                toast.Show();
                            }
                            catch (Exception ex)
                            {
                                System.Diagnostics.Debug.WriteLine($"Toast-Anzeige-Fehler: {ex.Message}");
                            }
                        }), DispatcherPriority.Background);
                    }

                    if (!termin.IstBestaetigt)
                    {
                        termin.Background = new SolidColorBrush(Color.FromArgb(230, 120, 15, 45));
                        termin.BorderBrush = new SolidColorBrush(Color.FromArgb(255, 255, 64, 129));
                        termin.ProgressBarColor = new SolidColorBrush(Color.FromArgb(255, 255, 64, 129));
                        termin.ShouldBlink = true;
                        termin.ShouldPulseText = true;
                        termin.ItemScale = 1.4;
                    }
                    else
                    {
                        termin.Background = new SolidColorBrush(Color.FromArgb(140, 55, 61, 76));
                        termin.BorderBrush = new SolidColorBrush(Color.FromArgb(180, 90, 98, 117));
                        termin.ProgressBarColor = new SolidColorBrush(Color.FromArgb(255, 120, 128, 145));
                        termin.ShouldBlink = false;
                        termin.ShouldPulseText = false;
                        termin.ItemScale = 0.75;
                    }
                }
                else if (differenz <= TimeSpan.FromMinutes(1))
                {
                    termin.Background = new SolidColorBrush(Color.FromArgb(220, 60, 30, 80));
                    termin.BorderBrush = new SolidColorBrush(Color.FromArgb(255, 236, 64, 122));
                    termin.ProgressBarColor = new SolidColorBrush(Color.FromArgb(255, 236, 64, 122));
                    termin.ShouldBlink = true;
                    termin.ShouldPulseText = true;
                    termin.ItemScale = 1.9;
                }
                else if (differenz <= TimeSpan.FromMinutes(2))
                {
                    termin.Background = new SolidColorBrush(Color.FromArgb(220, 60, 35, 70));
                    termin.BorderBrush = new SolidColorBrush(Color.FromArgb(255, 255, 112, 67));
                    termin.ProgressBarColor = new SolidColorBrush(Color.FromArgb(255, 255, 112, 67));
                    termin.ShouldBlink = true;
                    termin.ShouldPulseText = true;
                    termin.ItemScale = 1.7;
                }
                else if (differenz <= TimeSpan.FromMinutes(3))
                {
                    termin.Background = new SolidColorBrush(Color.FromArgb(220, 55, 45, 65));
                    termin.BorderBrush = new SolidColorBrush(Color.FromArgb(255, 255, 179, 0));
                    termin.ProgressBarColor = new SolidColorBrush(Color.FromArgb(255, 255, 179, 0));
                    termin.ShouldBlink = true;
                    termin.ShouldPulseText = true;
                    termin.ItemScale = 1.5;
                }
                else if (differenz <= TimeSpan.FromMinutes(5))
                {
                    termin.Background = new SolidColorBrush(Color.FromArgb(220, 45, 50, 60));
                    termin.BorderBrush = new SolidColorBrush(Color.FromArgb(255, 255, 213, 79));
                    termin.ProgressBarColor = new SolidColorBrush(Color.FromArgb(255, 255, 213, 79));
                    termin.ShouldBlink = true;
                    termin.ShouldPulseText = true;
                    termin.ItemScale = 1.25;

                    if (!termin.FiveMinutesWarning && differenz.TotalMinutes <= 5)
                    {
                        try
                        {
                            Dispatcher.Invoke(() =>
                            {
                                var toast = new ToastNotificationWindow(
                                    $"5 MINUTEN!\n\n{termin.Grund}\n\nUm {termin.Uhrzeit}",
                                    isPersistent: false,
                                    termin: termin);
                                toast.Show();
                            });
                            termin.FiveMinutesWarning = true;
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"Toast-Anzeige-Fehler: {ex.Message}");
                            termin.FiveMinutesWarning = true;
                        }
                    }
                }
                else
                {
                    termin.Background = new SolidColorBrush(Color.FromArgb(210, 38, 43, 58));
                    termin.BorderBrush = new SolidColorBrush(Color.FromArgb(200, 100, 210, 180));
                    termin.ProgressBarColor = new SolidColorBrush(Color.FromArgb(255, 100, 210, 180));
                    termin.ShouldBlink = false;
                    termin.ShouldPulseText = false;
                    termin.ItemScale = 1.0;
                }
            }

            var sortierteTermine = Termine
                .OrderBy(t => (t.Zeitpunkt <= DateTime.Now && !t.IstBestaetigt) ? 0 : (t.Zeitpunkt > DateTime.Now ? 1 : 2))
                .ThenBy(t => t.Zeitpunkt)
                .ToList();

            for (int i = 0; i < sortierteTermine.Count; i++)
            {
                int aktuellIndex = Termine.IndexOf(sortierteTermine[i]);
                if (aktuellIndex != i)
                {
                    Termine.Move(aktuellIndex, i);
                }
            }
        }

        private void TerminEintrag_MouseUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            // Ich will eine Aktion beim Loslassen der Maustaste, aber nur, wenn es kein Doppelklick war.
            if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
            {
                // Wenn es ein Doppelklick war, wird die Aktion hier nicht ausgeführt.
                if (terminInBearbeitung != null && terminInBearbeitung == letzterKlickTermin)
                {
                    // Doppelklick wurde bereits behandelt, also nichts tun.
                    return;
                }
                // Einzelklick-Aktion hier ausführen, falls benötigt.
            }
        }
    }
}