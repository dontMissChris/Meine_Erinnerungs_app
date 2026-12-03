# Erinnerungs-App ⏰

Eine WPF-Desktop-Anwendung für Termin-Verwaltung mit Live-Countdown und visuellen Alarmen.

![Screenshot der App](screenshot.png)

## Features

- 📅 Termine mit Datum und Uhrzeit (sekundengenau) anlegen, Uhrzeit per Plus/Minus-Knöpfen oder Texteingabe, Knopf "Heute" für das heutige Datum
- ⏳ Live-Countdown bis zum Termin
- 🎨 Farbwechsel basierend auf verbleibender Zeit (Türkis → Gelb unter 5 Minuten → Orange unter 1 Minute → Pink-Rot bei Ablauf)
- 🔔 Popup-Alarm bei Ablauf, dazu eine 5-Minuten-Vorwarnung
- 📊 Fortschrittsbalken für jeden Termin
- ✅ Abgelaufene Termine per Klick bestätigen, per Doppelklick bearbeiten
- 🗑️ Löschen mit kurzer Ausblend-Animation
- 🔀 Automatische Sortierung: abgelaufene unbestätigte zuerst, dann kommende, dann erledigte
- 💾 Automatisches Speichern und Laden der Termine (JSON)
- ➡️ "Zum Termin"-Knopf im Popup holt das Hauptfenster nach vorne und markiert den Termin

## Technologien

- **C#** / .NET Framework 4.8
- **WPF** (Windows Presentation Foundation)
- **XAML** für UI-Design
- **DispatcherTimer** für Live-Updates
- **Data Binding** mit `INotifyPropertyChanged`
- **Newtonsoft.Json** zum Speichern der Termine

## Bedienung

1. Beschreibung eingeben, Datum wählen (oder "Heute"), Uhrzeit einstellen
2. "TERMIN HINZUFUEGEN" klicken
3. Abgelaufenen Termin einmal anklicken, um ihn zu bestätigen
4. Doppelklick auf einen Termin lädt ihn zum Bearbeiten ins Formular
5. Termin auswählen und "LOESCHEN" klicken, um ihn zu entfernen

## Änderungen der letzten Aktualisierung

### Fehlerbehebungen

- Klick (bestätigen) und Doppelklick (bearbeiten) sind direkt am Listeneintrag angeschlossen und funktionieren zuverlässig
- Die 5-Minuten-Warnung wird bei jeder Restzeit unter 5 Minuten ausgelöst, auch bei kurzem Vorlauf
- Die ausgewählte Zeile in der Liste ist sichtbar markiert
- Der Alarm wird beim Auslösen sofort gespeichert, damit er nach einem Absturz nicht erneut kommt
- Die App startet auch, wenn die JSON-Datei nicht existiert oder beschädigt ist
- Bearbeitung trotz implementierter Logik zuvor nicht möglich, jetzt wird die Liste korrekt aktualisiert
- Termin Animation war zu schnell, jetzt ist sie sichtbar und sanft
- Die App startet auch, wenn die JSON-Datei nicht existiert oder beschädigt ist
- - Datumsfeld bleibt hell (weiße Fläche, schwarze Schrift), damit das Datum gut lesbar ist

### Dezentere Animationen

- Entfernt: Text-Pulsieren, Skalieren der Einträge, Glühen, Farbwechsel und Rutschen des Popups, Verschieben beim Hover
- Neu: kurzes Ausblenden beim Löschen, kurzes Einblenden des Popups, sanftes "Atmen" (Deckkraft) bei dringenden Terminen
- Hover, Auswahl und Hervorhebung nutzen ein helles Overlay ohne Animation

### Code

- `Datum` und `Uhrzeit` werden aus `Zeitpunkt` berechnet statt doppelt gespeichert
- Farben sind einmalig angelegte, eingefrorene Pinsel statt jede Sekunde neu erzeugter Objekte
- Eigenschaften melden Änderungen nur bei echtem Unterschied
- Vereinfachter, kommentierter Code
- Speicherort: `%AppData%\Meine_Erinnerungs_app\termine.json`; eine alte `termine.json` neben der EXE wird beim ersten Start übernommen

### Neue Farbgebung

- Eine Akzentfarbe (Türkis `#64D2B4`) statt vieler Farbtöne
- Zeitfelder und Heute-Button im einheitlichen dunklen Grau
- Warmfarben (Gelb, Orange, Pink-Rot) nur noch für den Terminstatus