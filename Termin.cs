using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using Newtonsoft.Json;

namespace Meine_Erinnerungs_app
{
    // Ein einzelner Termin. INotifyPropertyChanged sorgt dafür, dass die
    // Oberfläche (XAML-Bindings) sich automatisch aktualisiert, wenn sich ein Wert ändert.
    public class Termin : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        // Hilfsmethode für alle Properties: Setzt den Wert nur, wenn er sich wirklich
        // geändert hat, und meldet die Änderung. Gibt true zurück, wenn etwas geändert wurde.
        private bool Setze<T>(ref T feld, T wert, [CallerMemberName] string name = null)
        {
            if (Equals(feld, wert))
                return false;

            feld = wert;
            OnPropertyChanged(name);
            return true;
        }

        // ---------- Werte, die gespeichert werden ----------

        private string grund = "";
        public string Grund
        {
            get { return grund; }
            set { Setze(ref grund, value); }
        }

        private DateTime zeitpunkt;
        public DateTime Zeitpunkt
        {
            get { return zeitpunkt; }
            set
            {
                if (Setze(ref zeitpunkt, value))
                {
                    // Datum und Uhrzeit hängen vom Zeitpunkt ab -> Anzeige mit aktualisieren
                    OnPropertyChanged(nameof(Datum));
                    OnPropertyChanged(nameof(Uhrzeit));
                }
            }
        }

        public DateTime CreatedAt { get; set; }        // Wann wurde der Termin angelegt? (für den Fortschrittsbalken)
        public bool AlarmTriggered { get; set; }       // Alarm bei Ablauf wurde schon gezeigt
        public bool FiveMinutesWarning { get; set; }   // 5-Minuten-Warnung wurde schon gezeigt

        private bool istBestaetigt;
        public bool IstBestaetigt
        {
            get { return istBestaetigt; }
            set { Setze(ref istBestaetigt, value); }
        }

        // ---------- Nur für die Anzeige (werden nicht gespeichert) ----------

        // Werden aus Zeitpunkt berechnet, daher nicht in der JSON-Datei.
        [JsonIgnore]
        public string Datum { get { return Zeitpunkt.ToString("dd.MM.yyyy"); } }

        [JsonIgnore]
        public string Uhrzeit { get { return Zeitpunkt.ToString("HH:mm:ss"); } }

        private Brush background = Brushes.Transparent;
        [JsonIgnore]
        public Brush Background
        {
            get { return background; }
            set { Setze(ref background, value); }
        }

        private Brush borderBrush = Brushes.Transparent;
        [JsonIgnore]
        public Brush BorderBrush
        {
            get { return borderBrush; }
            set { Setze(ref borderBrush, value); }
        }

        private Brush progressBarColor = Brushes.LimeGreen;
        [JsonIgnore]
        public Brush ProgressBarColor
        {
            get { return progressBarColor; }
            set { Setze(ref progressBarColor, value); }
        }

        private double progressValue;
        [JsonIgnore]
        public double ProgressValue
        {
            get { return progressValue; }
            set { Setze(ref progressValue, value); }
        }

        private string countdownText = "";
        [JsonIgnore]
        public string CountdownText
        {
            get { return countdownText; }
            set { Setze(ref countdownText, value); }
        }

        private bool shouldBlink;   // true = Eintrag "atmet" leicht (dringend)
        [JsonIgnore]
        public bool ShouldBlink
        {
            get { return shouldBlink; }
            set { Setze(ref shouldBlink, value); }
        }

        private bool isHighlightFlash;   // true = Eintrag kurz hervorgehoben (nach "Zum Termin")
        [JsonIgnore]
        public bool IsHighlightFlash
        {
            get { return isHighlightFlash; }
            set { Setze(ref isHighlightFlash, value); }
        }
    }
}