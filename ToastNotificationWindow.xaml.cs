using System;
using System.Media;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Meine_Erinnerungs_app
{
    // Benachrichtigungsfenster am oberen Bildschirmrand
    public partial class ToastNotificationWindow : Window
    {
        private DispatcherTimer autoCloseTimer;
        private bool isClosing = false;
        private readonly bool isPersistent;   // true = bleibt, bis der Nutzer es schließt
        private readonly Termin termin;

        public ToastNotificationWindow(string message, bool isPersistent = false, Termin termin = null)
        {
            InitializeComponent();
            MessageText.Text = message;
            this.isPersistent = isPersistent;
            this.termin = termin;

            // Fenster über die ganze Breite des Arbeitsbereichs, ganz oben
            var workingArea = SystemParameters.WorkArea;
            Width = workingArea.Width;
            Left = workingArea.Left;
            Top = workingArea.Top;

            Loaded += ToastNotificationWindow_Loaded;
        }

        private void ToastNotificationWindow_Loaded(object sender, RoutedEventArgs e)
        {
            // Kurzes Einblenden, kein Rutschen, Leuchten oder Farbwechsel mehr
            BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.2)));

            // Nicht-dauerhafte Toasts schließen sich nach 10 Sekunden selbst
            if (!isPersistent)
            {
                autoCloseTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
                autoCloseTimer.Tick += (s, args) => CloseWithAnimation();
                autoCloseTimer.Start();
            }

            PlayAlarmSound();
        }

        private void PlayAlarmSound()
        {
            try
            {
                SystemSounds.Exclamation.Play();
            }
            catch
            {
                // Kein Sound ist kein Grund für einen Absturz
            }
        }

        // "Zum Termin": Hauptfenster nach vorne holen und Termin markieren
        private void GoToButton_Click(object sender, RoutedEventArgs e)
        {
            if (MainWindow.Current != null)
                MainWindow.Current.ZuTerminSpringen(termin);

            CloseWithAnimation();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            CloseWithAnimation();
        }

        // ---------- Hover-Farben der Buttons ----------
        private void GoToButton_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
        {
            GoToButton.Background = new SolidColorBrush(Color.FromRgb(100, 181, 246));
        }

        private void GoToButton_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
        {
            GoToButton.Background = new SolidColorBrush(Color.FromRgb(66, 165, 245));
        }

        private void CloseButton_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
        {
            CloseButton.Background = new SolidColorBrush(Color.FromRgb(255, 241, 118));
        }

        private void CloseButton_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
        {
            CloseButton.Background = new SolidColorBrush(Color.FromRgb(255, 235, 59));
        }

        // Beim Schließen den Timer stoppen
        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (autoCloseTimer != null)
            {
                autoCloseTimer.Stop();
                autoCloseTimer = null;
            }
        }

        // Ausblenden und danach schließen. isClosing verhindert doppeltes Schließen.
        private void CloseWithAnimation()
        {
            if (isClosing)
                return;
            isClosing = true;

            if (autoCloseTimer != null)
            {
                autoCloseTimer.Stop();
                autoCloseTimer = null;
            }

            var fadeOut = new DoubleAnimation(0, TimeSpan.FromSeconds(0.2));
            fadeOut.Completed += (s, args) => Close();
            BeginAnimation(OpacityProperty, fadeOut);
        }
    }
}