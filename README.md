# ADR Gefahrgutpunkte-Rechner

Eine C#/.NET-10-Anwendung zur Berechnung von Gefahrgutpunkten nach **ADR 1.1.3.6**.

Die Anwendung ermöglicht die Suche nach Gefahrgütern anhand von **UN-Nummer** oder **Bezeichnung**, die Zusammenstellung einer Ladung aus mehreren Gefahrgütern und die automatische Berechnung der jeweiligen Gefahrgutpunkte.

Die Gefahrgut-Stammdaten werden aus den Daten der **Bundesanstalt für Materialforschung und -prüfung (BAM)** übernommen und lokal in einer **SQLite-Datenbank** gespeichert.

Der Datenzugriff erfolgt über **Entity Framework Core**.

---

## Projektziel

Ziel des Projekts ist eine übersichtliche Anwendung zur Unterstützung bei der Berechnung der sogenannten **1000-Punkte-Regel** nach ADR 1.1.3.6.

Der Benutzer soll:

* Gefahrgüter nach UN-Nummer suchen können
* Gefahrgüter nach ihrer Bezeichnung suchen können
* mehrere Gefahrgüter zu einer Ladung hinzufügen können
* Anzahl der Verpackungen erfassen können
* Menge je Verpackung erfassen können
* die berechnete Gesamtmenge sehen
* die Gefahrgutpunkte jeder einzelnen Position sehen
* die Punktesumme je Beförderungskategorie sehen
* die Gesamtpunktzahl der Ladung sehen

---

## Technologie-Stack

* **C#**
* **.NET 10**
* **Entity Framework Core**
* **SQLite**
* BAM Gefahrgutdaten
* Git / GitHub

Geplante EF-Core-Pakete:

```text
Microsoft.EntityFrameworkCore
Microsoft.EntityFrameworkCore.Sqlite
Microsoft.EntityFrameworkCore.Design
```

---

## Grundlegender Programmablauf

```text
Anwendung starten
       │
       ▼
SQLite-Datenbank laden
       │
       ▼
Gefahrgut suchen
       │
       ├── UN-Nummer
       │
       └── Bezeichnung
       │
       ▼
Gefahrgut auswählen
       │
       ▼
Verpackungsdaten eingeben
       │
       ├── Anzahl Verpackungen
       └── Menge je Verpackung
       │
       ▼
Gesamtmenge berechnen
       │
       ▼
Gefahrgutpunkte berechnen
       │
       ▼
Position zur Ladung hinzufügen
       │
       ▼
Weitere Gefahrgüter hinzufügen
       │
       ▼
Gesamtbewertung der Ladung
```

---

# Funktionen

## Gefahrgutsuche

Die Gefahrgut-Stammdaten befinden sich lokal in SQLite.

Der Benutzer kann die Daten auf zwei Arten durchsuchen.

### Suche nach UN-Nummer

Beispiele:

```text
1230
```

oder:

```text
UN 1230
```

Die Anwendung normalisiert die Eingabe und sucht nach der entsprechenden UN-Nummer.

### Suche nach Bezeichnung

Beispiele:

```text
Methanol
Propan
Aceton
```

Auch Teilbegriffe sollen unterstützt werden.

Eine Suche nach:

```text
propan
```

kann somit mehrere passende Gefahrgüter liefern.

---

# BAM-Gefahrgutdaten

Als Stammdatenquelle dient die Gefahrgutdatenbank der:

**Bundesanstalt für Materialforschung und -prüfung (BAM)**

Die BAM stellt ADR-Gefahrgutdaten unter anderem als CSV- und Excel-Datensätze zur Verfügung.

Für diese Anwendung sollen nur die Informationen übernommen werden, die für Suche, Darstellung und Berechnung benötigt werden.

Voraussichtlich relevante Daten:

| Feld               | Bedeutung                       |
| ------------------ | ------------------------------- |
| UNNumber           | UN-Nummer                       |
| Name               | offizielle Gefahrgutbezeichnung |
| Class              | Gefahrgutklasse                 |
| ClassificationCode | Klassifizierungscode            |
| PackingGroup       | Verpackungsgruppe               |
| TransportCategory  | Beförderungskategorie           |
| AdrLimit           | Mengengrenze nach ADR 1.1.3.6   |
| CalculationFactor  | Faktor für die Punkteberechnung |
| QuantityType       | Art der maßgeblichen Menge      |
| QuantityUnit       | kg oder Liter                   |
| AdrVersion         | zugrunde liegende ADR-Version   |

---

# Datenbank

Die Gefahrgutdaten werden in einer lokalen SQLite-Datenbank gespeichert.

```text
Data/
└── adr.db
```

Der Zugriff erfolgt vollständig über **Entity Framework Core**.

Die Anwendung soll die ursprünglichen BAM-Dateien deshalb nicht bei jedem Programmstart erneut verarbeiten müssen.

---

## Entity Framework Core

Eine zentrale Klasse übernimmt den Datenbankzugriff:

```text
AdrDbContext
```

Der `DbContext` verwaltet unter anderem folgende Entitäten:

```text
DangerousGood
Cargo
CargoItem
```

Ein mögliches Grundmodell:

```text
AdrDbContext
│
├── DangerousGoods
├── Cargos
└── CargoItems
```

---

# Datenmodell

## DangerousGood

Repräsentiert einen Gefahrgutdatensatz aus den BAM-Daten.

Mögliche Eigenschaften:

```csharp
public class DangerousGood
{
    public int Id { get; set; }

    public string UNNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;

    public string? Class { get; set; }
    public string? ClassificationCode { get; set; }
    public string? PackingGroup { get; set; }

    public int? TransportCategory { get; set; }

    public decimal? AdrLimit { get; set; }
    public decimal? CalculationFactor { get; set; }

    public string? QuantityType { get; set; }
    public string? QuantityUnit { get; set; }

    public string AdrVersion { get; set; } = string.Empty;
}
```

---

## Cargo

Repräsentiert eine zusammengestellte Ladung.

```csharp
public class Cargo
{
    public int Id { get; set; }

    public DateTime CreatedAt { get; set; }

    public ICollection<CargoItem> Items { get; set; }
        = new List<CargoItem>();
}
```

---

## CargoItem

Eine einzelne Position innerhalb einer Ladung.

```csharp
public class CargoItem
{
    public int Id { get; set; }

    public int CargoId { get; set; }
    public Cargo Cargo { get; set; } = null!;

    public int DangerousGoodId { get; set; }
    public DangerousGood DangerousGood { get; set; } = null!;

    public int PackageCount { get; set; }

    public decimal QuantityPerPackage { get; set; }

    public decimal TotalQuantity { get; set; }

    public decimal Points { get; set; }
}
```

---

# Mengenberechnung

Der Benutzer gibt ein:

```text
Anzahl Verpackungen
×
Menge je Verpackung
```

Beispiel:

```text
Anzahl Verpackungen:    5
Menge je Verpackung:   20 kg
```

Die Anwendung berechnet:

```text
5 × 20 kg = 100 kg
```

Diese Gesamtmenge bildet anschließend die Grundlage für die ADR-Punkteberechnung.

---

## Mengeneinheiten

Die für ADR 1.1.3.6 maßgebliche Menge hängt vom jeweiligen Gefahrgut ab.

Deshalb sollte die Anwendung die Einheit nicht beliebig vom Benutzer auswählen lassen.

Je nach Gefahrgut kann beispielsweise maßgeblich sein:

| Gefahrgutart          | relevante Menge             |
| --------------------- | --------------------------- |
| feste Stoffe          | Nettomasse in kg            |
| flüssige Stoffe       | Liter                       |
| verflüssigte Gase     | Nettomasse in kg            |
| verdichtete Gase      | Wasserfassungsraum in Liter |
| bestimmte Gegenstände | Bruttomasse in kg           |

Die erforderliche Mengeneinheit soll deshalb möglichst aus den Stammdaten abgeleitet und in der Benutzeroberfläche vorgegeben werden.

---

# Gefahrgutpunkte

Eine Ladungsposition kann beispielsweise folgendermaßen aussehen:

```text
UN-Nummer:             UN 1230
Bezeichnung:           METHANOL
Beförderungskategorie: 2

Anzahl Verpackungen:   4
Menge je Verpackung:   25 L

Gesamtmenge:           100 L
Faktor:                3

Gefahrgutpunkte:       300
```

Berechnung:

```text
100 × 3 = 300 Punkte
```

---

# Beförderungskategorien

Für ADR 1.1.3.6 werden unterschiedliche Beförderungskategorien berücksichtigt.

Typische Faktoren:

|     Beförderungskategorie |     Faktor |
| ------------------------: | ---------: |
|                         0 | Sonderfall |
|                         1 |         50 |
| 1 – bestimmte Gefahrgüter |         20 |
|                         2 |          3 |
|                         3 |          1 |
|                         4 |          0 |

Der Faktor sollte nicht ausschließlich aus der Kategorie berechnet werden.

Insbesondere innerhalb der Beförderungskategorie 1 existieren unterschiedliche Regelungen.

Der für ein Gefahrgut anzuwendende Wert sollte deshalb bereits eindeutig aus den ADR-/BAM-Stammdaten hervorgehen.

---

# Mehrere Gefahrgüter

Zu einer Ladung können mehrere Positionen hinzugefügt werden.

Beispiel:

| UN      | Gefahrgut   | Kategorie |  Menge | Faktor | Punkte |
| ------- | ----------- | --------: | -----: | -----: | -----: |
| UN 1230 | Methanol    |         2 |  100 L |      3 |    300 |
| UN xxxx | Gefahrgut B |         3 | 250 kg |      1 |    250 |
| UN xxxx | Gefahrgut C |         1 |   5 kg |     50 |    250 |

---

## Zusammenfassung

Die Anwendung fasst die Punkte zusätzlich nach Beförderungskategorien zusammen.

```text
Kategorie 1:    250 Punkte
Kategorie 2:    300 Punkte
Kategorie 3:    250 Punkte
--------------------------
Gesamt:         800 Punkte
```

---

# Geplante Benutzeroberfläche

Eine mögliche Darstellung:

```text
┌──────────────────────────────────────────────────────────────┐
│ Gefahrgut suchen                                             │
│                                                              │
│ UN / Bezeichnung: [ Methanol                     ] [Suchen]   │
└──────────────────────────────────────────────────────────────┘

┌──────────────────────────────────────────────────────────────┐
│ Ausgewähltes Gefahrgut                                       │
│                                                              │
│ UN 1230 - METHANOL                                           │
│ Klasse: 3                                                    │
│ Beförderungskategorie: 2                                     │
│                                                              │
│ Anzahl Verpackungen: [ 4  ]                                  │
│ Menge je Verpackung: [ 25 ] L                                │
│                                                              │
│                             [Zur Ladung hinzufügen]           │
└──────────────────────────────────────────────────────────────┘
```

Ladungsübersicht:

```text
┌─────────┬──────────────┬─────┬────────┬────────┬───────────┐
│ UN      │ Gefahrgut    │ Kat │ Menge  │ Faktor │ Punkte    │
├─────────┼──────────────┼─────┼────────┼────────┼───────────┤
│ UN 1230 │ Methanol     │  2  │ 100 L  │   3    │       300 │
│ UN .... │ Gefahrgut B  │  3  │ 400 kg │   1    │       400 │
└─────────┴──────────────┴─────┴────────┴────────┴───────────┘

Kategorie 1:      0 Punkte
Kategorie 2:    300 Punkte
Kategorie 3:    400 Punkte

Gesamt:         700 Punkte
```

---

# Geplante Architektur

Eine mögliche Projektstruktur:

```text
AdrCalculator/
│
├── Data/
│   ├── AdrDbContext.cs
│   ├── Configurations/
│   └── Migrations/
│
├── Models/
│   ├── DangerousGood.cs
│   ├── Cargo.cs
│   └── CargoItem.cs
│
├── Services/
│   ├── DangerousGoodsService.cs
│   └── AdrCalculationService.cs
│
├── Import/
│   └── BamDataImporter.cs
│
├── DataFiles/
│   └── adr.db
│
└── Program.cs
```

---

# Verantwortlichkeiten

## AdrDbContext

Verantwortlich für:

* SQLite-Verbindung
* EF-Core-Konfiguration
* Tabellen
* Beziehungen
* Indizes
* Migrationen

---

## DangerousGoodsService

Verantwortlich für:

* Suche nach UN-Nummer
* Suche nach Bezeichnung
* Abruf einzelner Gefahrgutdatensätze

Beispiel:

```csharp
Task<DangerousGood?> FindByUNNumberAsync(string unNumber);

Task<List<DangerousGood>> SearchByNameAsync(string searchTerm);
```

---

## AdrCalculationService

Verantwortlich für die Berechnungslogik.

Beispielsweise:

```csharp
decimal CalculateTotalQuantity(
    int packageCount,
    decimal quantityPerPackage);

decimal CalculatePoints(
    decimal quantity,
    decimal factor);
```

Zusätzlich:

```text
Punkte je Beförderungskategorie
Gesamtpunktzahl
```

Die Berechnungslogik bleibt damit von EF Core und der Benutzeroberfläche unabhängig.

---

# BAM-Datenimport

Das Hauptfenster zeigt die aktive ADR-Ausgabe und die Zahl der Datensätze an. Der Tooltip enthält den Importzeitpunkt in UTC und die lokal berechnete SHA-256-Prüfsumme der Tabelle.

## Aktualisierung über die BAM

1. **BAM-Updates prüfen** lädt das [ADR-Archiv im UN-Nummern-System](https://tes.bam.de/fileadmin/TES/DE/Downloads/dgg-daten-adr-un.zip) über HTTPS. Es werden keine Suchbegriffe oder Ladungsdaten übertragen.
2. Die Anwendung liest die tabulatorgetrennte Tabelle direkt aus dem ZIP und vergleicht ADR-Jahr und SHA-256 der CSV mit dem installierten Stand. Eine neue ZIP-Verpackung allein löst kein Update aus. Die Prüfsumme dient dem lokalen Vergleich. Auf der [Downloadseite der BAM](https://tes.bam.de/datenbank-gefahrgut/produkte/gefahrgutdatenservice) war am 15.12.2026 keine separate kryptografische Prüfsumme angegeben.
3. Ein geänderter Stand kann bei leerer Ladung nach Bestätigung übernommen werden. Eine künftige ADR-Ausgabe wird bis zum 1. Januar ihres Ausgabejahres nur angezeigt. Danach erneut prüfen. Die BAM nennt für [Version 16.0](https://tes.bam.de/datenbank-gefahrgut/aktuelles) den 01.01.2027.
4. Die Anwendung prüft unter anderem Spalten, UN-Nummern, laufende Nummern und die Plausibilität des Umfangs. Sie speichert Stammdaten und Importinformationen in einer SQLite-Transaktion. Nach erfolgreicher Übernahme die Suche erneut starten. Für Positionen ohne Multiplikator bleibt die Berechnung gesperrt.

## Start ohne Internet

Beim Start prüft die Anwendung nur das lokale Verzeichnis `DataImport`. Sie berücksichtigt die jüngste bereits anwendbare Datei im Format `ADRJJ_csv.txt`, etwa `ADR25_csv.txt`. Bei der ersten Migration ohne Importinformationen wird der Bestand aus der mitgelieferten Tabelle neu aufgebaut. Geänderte Dateien oder eine abweichende Datensatzanzahl lösen einen erneuten Import aus. Eine ältere oder gleichjährige mitgelieferte Ausgabe überschreibt kein installiertes Online-Update.

---

# Datenbankindizes

Für die Suche sind insbesondere Indizes auf folgenden Spalten sinnvoll:

```text
UNNumber
Name
```

Die UN-Nummer sollte aufgrund der häufigen Suche entsprechend indiziert werden.

Bei steigenden Anforderungen an die Namenssuche kann später zusätzlich SQLite **FTS5** geprüft werden.

Für den zunächst relativ kleinen ADR-Datensatz ist eine normale indexgestützte Suche ausreichend.

---

# Datenvalidierung

Vor einer Berechnung müssen Benutzereingaben validiert werden.

Unter anderem:

* Gefahrgut muss ausgewählt sein
* Anzahl Verpackungen muss größer als 0 sein
* Menge je Verpackung muss größer als 0 sein
* nur gültige numerische Eingaben
* gültige Mengeneinheit
* gültiger Berechnungsfaktor
* gültige ADR-Stammdaten

Fehlerhafte oder unvollständige Daten dürfen nicht in die Berechnung übernommen werden.

---

# Sonderfälle

Eine produktive Implementierung muss insbesondere ADR-Sonderfälle berücksichtigen.

Dazu gehören unter anderem:

* Beförderungskategorie 0
* Beförderungskategorie 4
* Faktor 20 innerhalb der Kategorie 1
* unterschiedliche Definitionen der relevanten Menge
* Gegenstände
* Gase
* ungereinigte leere Verpackungen
* Stoffe mit besonderen Beförderungsbedingungen
* Freistellungen außerhalb von ADR 1.1.3.6

Diese Fälle müssen vor einer produktiven Nutzung fachlich geprüft werden.

---

# Entwicklungsphasen

## Phase 1 – Datenmodell

* BAM-Daten analysieren
* benötigte Felder bestimmen
* EF-Core-Entitäten erstellen
* `AdrDbContext` erstellen
* SQLite-Schema festlegen
* Indizes definieren

## Phase 2 – BAM-Import

* CSV-/Excel-Struktur analysieren
* Importer implementieren
* Daten normalisieren
* Daten validieren
* BAM-Daten in SQLite importieren

## Phase 3 – Gefahrgutsuche

* Suche nach UN-Nummer
* Suche nach Gefahrgutbezeichnung
* Suchergebnisse anzeigen
* Gefahrgut auswählen

## Phase 4 – Berechnungslogik

* Verpackungsanzahl erfassen
* Menge je Verpackung erfassen
* Gesamtmenge berechnen
* Faktor anwenden
* Gefahrgutpunkte berechnen

## Phase 5 – Ladungsverwaltung

* Gefahrgut hinzufügen
* Gefahrgut entfernen
* Position bearbeiten
* mehrere Gefahrgüter verwalten
* Punkte je Kategorie summieren
* Gesamtpunktzahl berechnen

## Phase 6 – Benutzeroberfläche

* Suchmaske
* Ergebnisliste
* Mengeneingabe
* Ladungsübersicht
* Kategorienübersicht
* Gesamtpunktzahl

## Phase 7 – Tests

Unter Windows mit dem .NET-10-SDK lässt sich die komplette Testsuite direkt nach dem Klonen aus dem Stammverzeichnis starten.

```powershell
dotnet test GefahrgutRechnerApp/GefahrgutRechnerApp.slnx
```

Der Integrationstest verwendet die versionierte Datei [ADR25_csv.txt](GefahrgutRechnerApp/GefahrgutRechner/DataImport/ADR25_csv.txt). Beim Build kopiert das Anwendungsprojekt die Tabelle über die Projektreferenz in das Verzeichnis `DataImport` der Testausgabe. Die Update-Tests erzeugen die benötigten ZIP-Archive im Arbeitsspeicher. Ein manueller BAM-Download oder ein lokaler Ordner `Tests/TestData` ist dafür nicht erforderlich.

---

# Geplante Weiterentwicklungen

Mögliche spätere Funktionen:

* Speichern und Laden von Ladungen
* Export als PDF
* Druckansicht
* CSV-Export
* ADR-Versionen verwalten
* automatisches Update der BAM-Stammdaten
* erweiterte Volltextsuche
* Favoriten
* Verlauf häufig verwendeter Gefahrgüter
* Kennzeichnung einer Überschreitung der 1000-Punkte-Grenze
* detaillierte ADR-Hinweise

---

# Projektstatus

> **Frühe Entwicklungsphase**

Aktuell befinden sich Datenmodell, Datenimport und Berechnungslogik in der Planungsphase.

Die fachliche ADR-Logik wird vor der Implementierung anhand der zugrunde liegenden ADR- und BAM-Daten geprüft.

---

# Datenquelle

Quelle: Bundesanstalt für Materialforschung und -prüfung (BAM) – Datenbank GEFAHRGUT - URL: [tes.bam.de/datenbank-gefahrgut](https://tes.bam.de/datenbank-gefahrgut)

[ADR-Datensatz im UN-Nummern-System](https://tes.bam.de/fileadmin/TES/DE/Downloads/dgg-daten-adr-un.zip) unter der [Datenlizenz Deutschland – Namensnennung – Version 2.0](https://www.govdata.de/dl-de/by-2-0). Für die Anwendung wird eine Auswahl der Spalten aufbereitet und in SQLite gespeichert. Es gelten die [Nutzungshinweise der BAM](https://tes.bam.de/datenbank-gefahrgut/rechtliche-hinweise).

---

# Haftungsausschluss

Diese Software befindet sich in Entwicklung und ist zunächst als Lern- und Unterstützungsanwendung vorgesehen.

Die Berechnung der Gefahrgutpunkte ersetzt keine fachkundige Prüfung der jeweils geltenden Vorschriften des ADR.

Eine Punktzahl von höchstens 1000 bedeutet insbesondere nicht automatisch, dass sämtliche Anforderungen des ADR entfallen.

Vor einem produktiven Einsatz müssen:

* Berechnungslogik
* Gefahrgut-Stammdaten
* Sonderregelungen
* verwendete ADR-Version

fachlich geprüft und validiert werden.

---

## Lizenz

Die Lizenzierung des Quellcodes wird vor der ersten öffentlichen Veröffentlichung festgelegt.

Für die eingebundenen BAM-Daten gelten zusätzlich die jeweiligen Nutzungsbedingungen und Quellenangaben der BAM.

