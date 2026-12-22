# HUD-Texturen für 0.3.0

Ziel sind schärfere Symbole bei gleicher Größe und Position. Die Referenz ist die native Ausgabe mit 2560 × 1440. Kein FSR, keine Änderung von FOV, Auflösung, HUD-Koordinaten oder Spielcode.

## Befund an Yager 5.24

Die lokalen Missionsskripte verweisen per sethudtex auf einen Texturatlas. Die untersuchte Konfiguration enthält keinen bestätigten Schalter für die HUD-Schärfe. In 22 Missionsarchiven liegen 23 passende DDS-Einträge, einschließlich zweier Varianten in Mission 21.

| Atlas | Vorkommen | Format |
| --- | ---: | --- |
| Sagittarius | 20 | 512 × 256, BGRA8 |
| Dachgeschütz | 1 | 512 × 256, BGRA8 |
| Bomber | 2 | 512 × 256, BGRA8 |

Der Radarhintergrund ist separat (128 × 128, DXT5). Schrift, Untertitel, Karte, Radarhintergrund und Menüs werden nicht separat geschärft. Welche Elemente im Spiel aus dem Atlas stammen, muss der Vergleich bestätigen.

## Installation

Die [Spielinstallation](INSTALLATION.md) ergänzt das HUD auf Wunsch direkt im Spielordner. Das frühere Verfahren mit separater Testkopie gehört zu 0.2.0. Der erste Spieltest zeigte weniger kantige Symbole, die Verbesserung der Schärfe fiel subjektiv gering aus.

Die Einrichtung prüft die drei bekannten Texturinhalte per SHA-256. Sie berechnet in temporären Arbeitsdateien 2048 × 1024 Pixel (vierfache Breite und Höhe) mit bikubischer Interpolation und lokal begrenzter Kantenschärfung. Die Originaldaten bleiben im Archiv. Neue Daten stehen vor dem verschobenen ROOT-Verzeichnis. Nur die zugehörigen Verweise und der Verzeichniszeiger werden aktualisiert. Der Code liest die Daten zurück, bevor die Missionen ausgetauscht werden. Es werden keine Spieltexturen mitgeliefert.

Grundlage sind die lokal untersuchten YRF-Einträge und die [Microsoft-Dokumentation zum DDS-Header](https://learn.microsoft.com/en-us/windows/win32/direct3ddds/dds-header). Andere Archivvarianten sind nicht freigegeben.

## Abnahme vor Freigabe

- [ ] Ohne FSR, bei identischen Filterwerten und gleicher Kamera je eine Aufnahme der Referenz und der Testkopie pro Variante erstellen. Möglichst zusätzlich 1920 × 1080 prüfen.
- [ ] In einem 1:1-Ausschnitt feste Symbole und Zielmarken vergleichen. Mittelpunkt und Außenmaße sollen bei gleicher Auflösung höchstens einen Pixel abweichen. Keine verschobenen Bildausschnitte, Farbsäume oder Nachbarsymbole.
- [ ] HUD und Cockpit in Bewegung, beim Waffenwechsel, nach Menüwechsel und Alt-Tab prüfen. Framezeiten wie in Issue #12 erfassen.
- [ ] Abbrechen, falls Archive nicht laden, die Engine feste Pixelkoordinaten nutzt, Kanten flimmern oder der Vergleich keinen Vorteil zeigt. Zum bisherigen Ordner zurückkehren. Erst nach dokumentiertem Sichttest zur Veröffentlichung vorschlagen.

Lokale Strukturtests bestätigen die Datenverarbeitung. Die kombinierte Darstellung mit dem Lichtprofil ist noch zu prüfen. Upscaling kann fehlende Originaldetails nicht rekonstruieren.
