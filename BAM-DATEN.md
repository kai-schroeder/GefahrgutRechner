# Herkunft und Lizenz der Gefahrgutdaten

Quelle: Bundesanstalt für Materialforschung und -prüfung (BAM) – Datenbank GEFAHRGUT - URL: [tes.bam.de/datenbank-gefahrgut](https://tes.bam.de/datenbank-gefahrgut)

Die mitgelieferte Tabelle `DataImport/ADR25_csv.txt` und die über **BAM-Updates prüfen** bezogenen Tabellen stammen aus dem [ADR-Datensatz im UN-Nummern-System (ZIP)](https://tes.bam.de/fileadmin/TES/DE/Downloads/dgg-daten-adr-un.zip) des [Gefahrgutdatenservice der BAM](https://tes.bam.de/datenbank-gefahrgut/produkte/gefahrgutdatenservice).

Für diese Daten gelten die [Datenlizenz Deutschland – Namensnennung – Version 2.0](https://www.govdata.de/dl-de/by-2-0) und die [Nutzungshinweise der BAM](https://tes.bam.de/datenbank-gefahrgut/rechtliche-hinweise). Die MIT-Lizenz der Anwendung erstreckt sich nicht auf die BAM-Daten.

## Bearbeitung durch den Gefahrgutrechner

Die Anwendung übernimmt eine Auswahl der Spalten, bereinigt Leerzeichen, wandelt Zahlenfelder um und speichert die aufbereiteten Daten in SQLite. Sie ergänzt die ADR-Ausgabe aus dem Dateinamen und berechnet aus den eingegebenen Mengen und den hinterlegten Faktoren die angezeigten Punkte.
