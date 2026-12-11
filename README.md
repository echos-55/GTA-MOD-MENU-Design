<div align="center">

# ECHOS

**Ein dunkles Glas-Violett-Menü als eigenständige Windows-App.**

Eine aufgeräumte Oberfläche im Stil eines Story-Modus-Trainers –
als Design-Demo und Menü-Vorlage, ohne jede Verbindung zu einem Spiel.

</div>

---

> [!IMPORTANT]
> **ECHOS ist ausschließlich eine Benutzeroberfläche.**
> Die App verbindet sich mit keinem Spiel, klinkt sich in keinen Prozess ein und
> verändert nichts außerhalb ihres eigenen Fensters. Alle Schalter, Regler und
> Buttons wirken nur innerhalb der App (Anzeige, Status, Protokoll). Es ist kein
> Cheat und greift auf nichts außerhalb der eigenen Dateien zu.

---

## Screenshots

| Zielen | Spieler | Fahrzeuge |
|:--:|:--:|:--:|
| ![Zielen](screenshots/01-app-zielen.png) | ![Spieler](screenshots/02-spieler.png) | ![Fahrzeuge](screenshots/03-fahrzeuge-spawner.png) |
| **Welt** | **Waffen** | **Einstellungen** |
| ![Welt](screenshots/04-welt.png) | ![Waffen](screenshots/05-waffen.png) | ![Einstellungen](screenshots/06-einstellungen.png) |

---

## Funktionen

- **Sechs Bereiche:** Zielen, Spieler, Fahrzeuge, Welt, Waffen und Einstellungen
- **Live-Status-Panel:** Gesundheit, Rüstung, Uhr, Wetter, aktive Optionen und ein Sitzungs-Protokoll
- **Such- und Auswahllisten** für Fahrzeuge, Waffen und Spielmodelle
- **Frei belegbare Tasten** für einzelne Funktionen
- **Konfigurationen:** lokal speichern, laden, als Datei exportieren/importieren und per Code teilen
- **Anpassbar:** Akzentfarbe, Glas-Deckkraft, Umfang (Basis/Voll), Status-Panel ein-/ausblenden
- **Robuste Oberfläche:** geprüfte Ein- und Ausgaben, dunkle Titelleiste, Einzelinstanz, gemerkte Fenstergröße

Einstellungen werden lokal unter `%LOCALAPPDATA%\ECHOS` gespeichert.

---

## Schnellstart

**Ohne Installation** – nur die Oberfläche im Browser ansehen:

```
ui\echos-menu.html   (per Doppelklick öffnen)
```

**Als Windows-App** – siehe [Selbst bauen](#selbst-bauen) oder lade eine fertige
`ECHOS.exe` aus den [Releases](../../releases).

---

## Selbst bauen

Voraussetzung: [**.NET 8 SDK**](https://dotnet.microsoft.com/download)

```powershell
cd desktop
dotnet publish EchosHud.csproj -c Release -o dist
```

Ergebnis: eine einzelne, eigenständige `dist\ECHOS.exe` (win-x64), die .NET bereits
mitbringt. Zur Anzeige nutzt sie die Microsoft Edge **WebView2 Runtime**, die unter
Windows 11 vorinstalliert ist.

---

## Projektstruktur

```
echos-menu-app/
├─ ui/
│  └─ echos-menu.html      # Die komplette Oberfläche (HTML/CSS/JS, eine Datei)
├─ desktop/
│  ├─ EchosHud.csproj      # Build-Projekt (.NET 8, WinForms + WebView2)
│  ├─ Program.cs           # Einstieg, Einzelinstanz
│  ├─ MainForm.cs          # Hostfenster, lädt die Oberfläche
│  └─ app.ico              # App-Symbol
├─ screenshots/            # Bildschirmfotos
├─ README.md
└─ LICENSE
```

---

## Technik

| Schicht | Umsetzung |
|---------|-----------|
| Oberfläche | Reines HTML / CSS / JavaScript, keine Frameworks, keine Netzwerkzugriffe |
| App | C# / .NET 8, WinForms als schlankes Fenster |
| Anzeige | WebView2, lädt ausschließlich die eingebettete Oberfläche; Navigation nach außen gesperrt |

---

## Lizenz

Veröffentlicht unter der [MIT-Lizenz](LICENSE).
