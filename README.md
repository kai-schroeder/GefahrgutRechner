# Gefahrgutrechner

[![Gefahrgutrechner für Windows x64 herunterladen (ZIP)](docs/images/download-windows.svg)](https://github.com/kai-schroeder/GefahrgutRechner/releases/download/v1.0.0-beta.1/GefahrgutRechner-win-x64.zip)

[Beta v1.0.0-beta.1 und Versionshinweise](https://github.com/kai-schroeder/GefahrgutRechner/releases/tag/v1.0.0-beta.1) · [SHA-256-Prüfsumme](https://github.com/kai-schroeder/GefahrgutRechner/releases/download/v1.0.0-beta.1/GefahrgutRechner-win-x64.zip.sha256) · [Alle Versionen](https://github.com/kai-schroeder/GefahrgutRechner/releases)

Der Gefahrgutrechner ist eine Windows-Anwendung zur Berechnung von Gefahrgutpunkten nach ADR 1.1.3.6. Du suchst Gefahrgüter nach UN-Nummer oder Bezeichnung, stellst eine Ladung zusammen und siehst die Punkte je Position, je Beförderungskategorie und für die gesamte Ladung. Die mitgelieferten BAM-Daten ermöglichen den ersten Start und die Berechnung ohne Internetverbindung.

![Hauptfenster des Gefahrgutrechners mit den Suchergebnissen für UN 1202 und einer Ladung aus Aceton und Dieselkraftstoff mit insgesamt 460 Punkten](docs/images/gefahrgutrechner.png)

> [!IMPORTANT]
> Die Anwendung ist eine Rechenhilfe in Entwicklung. Prüfe vor dem Einsatz die Stoffvariante, die maßgebliche Einheit, den Datenstand und die geltenden ADR-Vorschriften. Die Punktzahl allein bestätigt keine Freistellung. Der kopierte Text ersetzt kein vollständiges Beförderungspapier.

## Erste Schritte

- **Mit Programmpaket** benötigst du Windows und die [.NET Desktop Runtime 10](https://dotnet.microsoft.com/de-de/download/dotnet/10.0). Entpacke das gesamte Paket in einen beschreibbaren Ordner und starte `GefahrgutRechner.exe`. Der Unterordner `DataImport` muss neben der EXE bleiben.
- **Mit Quellcode** folgst du der [Anleitung zum Bauen und Starten](#aus-dem-quellcode-starten).

## Ladung zusammenstellen

1. Suche nach einer UN-Nummer (`1202` oder `UN 1202`) oder nach einem Teil der Bezeichnung (`Aceton`). Starte die Suche mit **Enter** oder **Suchen**.
2. Wähle die passende Zeile. Vergleiche bei mehreren Treffern die laufende Nummer, die Spezifikation, den Klassifizierungscode und die Verpackungsgruppe.
3. Gib die Anzahl der Verpackungen und die Menge **je Verpackung** ein. Bestätige mit **Enter** oder **Zur Ladung hinzufügen**.
4. Zum Ändern wählst du unten die Ladungsposition aus, passt die Werte an und bestätigst mit **Enter** oder **Position bearbeiten**. Mit **Markierte Position entfernen** löschst du die Auswahl aus der Ladung.
5. Mit **Text kopieren** übernimmst du die UN-Zeilen und die Gesamtsumme in die Zwischenablage. Die Anwendung meldet, ob das Kopieren gelungen ist.

Jedes Eingabefeld erlaubt bis zu zehn Zeichen. Verwende für Mengen ein Dezimalkomma, etwa `12,5`, und keine Tausendertrennzeichen. Bei der Namenssuche kann die Großschreibung von Umlauten einen Unterschied machen. Versuche bei fehlenden Treffern etwa `GASÖL` oder die UN-Nummer.

## Beispiel aus dem Screenshot

Der Rechner multipliziert die Anzahl der Verpackungen mit der Menge je Verpackung und dem Faktor aus dem ausgewählten BAM-Datensatz.

| UN-Nummer und Bezeichnung | Kategorie | Verpackungen | Menge je Verpackung | Faktor | Punkte |
| --- | ---: | ---: | ---: | ---: | ---: |
| 1090 · Aceton | 2 | 4 | 25 l | 3 | 300 |
| 1202 · Dieselkraftstoff | 3 | 8 | 20 l | 1 | 160 |
| **Gesamtsumme** | | | | | **460** |

Bei mehr als 1.000 Punkten zeigt das Fenster eine rote Warnung und deaktiviert **Text kopieren**. Sobald die Ladung wieder höchstens 1.000 Punkte hat und mindestens eine Position enthält, kannst du den Text erneut kopieren. Einträge der Beförderungskategorie 0 und Datensätze ohne Multiplikator lassen sich nicht zur Ladung hinzufügen.

**Hinweise zum Ladungstext**

Die Ausgabe fasst Positionen mit gleicher UN-Nummer, Bezeichnung und Beförderungskategorie zusammen. Dabei können verschiedene Varianten in einer Zeile erscheinen. Die Einheit wird pauschal als `kg/l` ausgegeben. Prüfe den Text vor der Weiterverwendung.

Die veröffentlichte Beta `v1.0.0-beta.1` enthält die Kopiersperre noch nicht. In dieser Version bleibt der einleitende Satz zur Beförderung nach ADR 1.1.3.6 auch bei überschrittener Punktegrenze erhalten.

## Datenstand und Aktualisierung

Die mitgelieferte [ADR-Tabelle 2025](GefahrgutRechnerApp/GefahrgutRechner/DataImport/ADR25_csv.txt) enthält **3.374 Datensätze**. Beim ersten Start legt die Anwendung die SQLite-Datei `gefahrgut.db` im aktuellen Arbeitsverzeichnis an. Sie speichert dort die Stammdaten und die Importinformationen. Die zusammengestellte Ladung geht beim Schließen verloren.

- **Datenstand prüfen.** Oben rechts stehen ADR-Ausgabe und Datensatzanzahl. Wenn du den Mauszeiger darüber hältst, siehst du Importzeit und lokal berechneten SHA-256-Wert der CSV-Datei.
- **Update abrufen.** Mit **BAM-Updates prüfen** lädst du das ADR-Archiv direkt von der BAM. Dabei werden keine Suchbegriffe oder Ladungsdaten gesendet. Die Anwendung vergleicht Ausgabe und CSV-Prüfsumme mit dem lokalen Bestand.
- **Update übernehmen.** Bei leerer Ladung kannst du einen geänderten Datenstand nach Bestätigung installieren. Ausgaben für zukünftige Jahre lassen sich erst ab dem 1. Januar des Ausgabejahres übernehmen. Starte die Suche nach dem Import erneut.

## Aus dem Quellcode starten

Du benötigst Windows, das [.NET 10 SDK](https://dotnet.microsoft.com/de-de/download/dotnet/10.0) und für den folgenden Klonbefehl Git. Führe die Befehle in PowerShell aus.

```powershell
git clone https://github.com/kai-schroeder/GefahrgutRechner.git
Set-Location GefahrgutRechner
dotnet restore GefahrgutRechnerApp/GefahrgutRechnerApp.slnx
dotnet run --project GefahrgutRechnerApp/GefahrgutRechner/GefahrgutRechner.csproj
```

Die [Solution](GefahrgutRechnerApp/GefahrgutRechnerApp.slnx) enthält die WPF-Anwendung und die [xUnit-Tests](GefahrgutRechnerApp/Tests). Die Anwendung nutzt Entity Framework Core mit SQLite für die lokale Datenbank und CsvHelper für den BAM-Import. Der erste Start führt die Datenbankmigrationen automatisch aus.

### Tests und Release-Build

Führe nach dem Wiederherstellen der Pakete im Stammverzeichnis des Repositorys diese Befehle aus.

```powershell
dotnet test GefahrgutRechnerApp/GefahrgutRechnerApp.slnx -c Release --no-restore
dotnet publish GefahrgutRechnerApp/GefahrgutRechner/GefahrgutRechner.csproj -c Release --self-contained false --no-restore -o artifacts/GefahrgutRechner
```

Die Tests prüfen unter anderem Berechnung, Eingabevalidierung, Fensterlayout, Ladungstext und Datenimport. Sie verwenden die mitgelieferte Tabelle und lokal erzeugte Testarchive. Ein Zugriff auf den BAM-Server ist dafür nicht erforderlich.

Der Ordner `artifacts/GefahrgutRechner` enthält die Anwendung einschließlich der Daten und Lizenzhinweise. Gib den vollständigen Ordner weiter. Die .NET Desktop Runtime ist separat zu installieren.

## Lizenz und Datenquelle

Der Quellcode steht unter der [MIT-Lizenz](LICENSE). © 2026 Kai Schroeder. Die Lizenzhinweise der mitgelieferten Bibliotheken stehen in [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).

Quelle: Bundesanstalt für Materialforschung und -prüfung (BAM) – Datenbank GEFAHRGUT - URL: [tes.bam.de/datenbank-gefahrgut](https://tes.bam.de/datenbank-gefahrgut)

Für den [ADR-Datensatz im UN-Nummern-System](https://tes.bam.de/fileadmin/TES/DE/Downloads/dgg-daten-adr-un.zip) gilt die [Datenlizenz Deutschland – Namensnennung – Version 2.0](https://www.govdata.de/dl-de/by-2-0). Die Anwendung übernimmt ausgewählte Spalten und bereitet sie für SQLite auf. Weitere Angaben zur Bearbeitung und zu den Nutzungsbedingungen stehen in [BAM-DATEN.md](BAM-DATEN.md).
