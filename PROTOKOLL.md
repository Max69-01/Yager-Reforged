# Projektprotokoll

## 20.12.2026 · Projektstart

Wir nennen das Projekt Yager Reforged. Als Vorbild für die Aufgabenverwaltung dient die [Issue-Liste von Open Work Work](https://github.com/saschb2b/open-work-work/issues).

Wir halten besprochene Ansätze, Entscheidungen mit Begründung und Testergebnisse im Repository fest. Vermutungen bleiben als solche gekennzeichnet.

### Erster geplanter Versuch

Welche Ausgabe liegt vor und wie weit kommt sie ohne Änderungen? Nach dem Start die letzte sichtbare Bildschirmansicht und gegebenenfalls den Wortlaut der Fehlermeldung festhalten. Erscheint das Hauptmenü, folgt der Missionsstart. Andernfalls bekommt der erste reproduzierbare Fehler ein eigenes Issue.

## 20.12.2026 · Vom Startfehler zum Grafiktest

- Der Dialog „This Game needs DirectX 9.0 or higher installed !“ erschien trotz vorhandener Direct3D-Dateien. Die erste Prüfung fand einen DirectPlay-Platzhalter. Nach dem Wechsel zum DirectPlay NAT Helper meldete der Nutzer einen erfolgreichen Start.
- Der direkte Start von yager_sse.exe unter XP-SP3-Kompatibilität ruckelt überall. DxWnd wurde dabei nicht verwendet. Unsere bisherigen Starts aus der eingeschränkten Testumgebung scheiterten bereits beim Windows-Lader.
- Die SSE-Datei enthält Direct3DCreate8. Deshalb vergleichen wir den Originalpfad mit DXVK in getrennten Testordnern. Die Installation bleibt unangetastet. 800 × 600, 32 Bit, VSync aus, Intel Iris Xe, Treiber 32.0.101.7085.
- Langfristige Ziele sind Windows 11, Linux, Multithreading, Vulkan, FSR, plattformübergreifendes LAN, neue Modi und eigene Inhalte. Priorität hat die gleichmäßige Bildausgabe unter Windows. Ein Engine-Umbau hängt vom verfügbaren Quellcode oder geeigneten Schnittstellen ab.

## 20.12.2026 · Vulkan und Breitbild im Spiel bestätigt

Mit DXVK 3.2.1 (32 Bit) meldet der Spieler flüssige Wiedergabe. Die FPS-Anzeige blieb unsichtbar. DXVK protokolliert eine Bildausgabe von 2560 × 1440. Für die Vulkan-Kopie wurden ausschließlich die Auflösungswerte in config.ysc und savegames/101/101.ysc angepasst und beide Dateien zuvor gesichert.

Der Spieler bestätigt im Cockpit korrekte Proportionen ohne erkennbare Verzerrung. Daher behalten wir die Einstellungen ohne zusätzlichen FOV-Patch bei. Ein Vergleich derselben Szene in 4:3 und 16:9 bleibt für den exakten Hor+-Nachweis offen. Die Originalinstallation blieb unverändert.

## 20.12.2026 · Launcher 0.1.0

Die erste Veröffentlichung umfasst den Windows-Launcher als portables Archiv und Benutzerinstallation mit Prüfsummen und Update-Metadaten. Die CI prüft die Programme mit Testdaten. Die Veröffentlichungsregeln und Unterschiede zum Vorbild stehen in [RELEASING.md](RELEASING.md). Die Vorbereitung von DXVK bleibt separat, damit der Launcher keine fremden Bibliotheken in eine vorhandene Installation schreibt.

## 20.12.2026 · Korrekturen für 0.1.1

Der Launcher speicherte den Originalordner ohne lokale DXVK-Bibliotheken. Die flüssige Testkopie hat dieselbe Spiel-EXE und zwei zusätzliche Grafikbibliotheken. Der Start über die Originalinstallation erklärt das erneute Ruckeln plausibel. Das Ergebnis des erneuten Spieltests bleibt offen.

Das Setup soll standardmäßig im 64-Bit-Programmordner installieren. Der Launcher fordert über sein Manifest Administratorrechte an. Der CI-Test prüft den tatsächlichen Standardpfad und das eingebettete Manifest. Eine alte Ordnerauswahl wird bei passender Testkopie korrigiert, bevor der Nutzer sie speichert.
## 21.12.2026 · Version 0.1.2

Die persistente Vulkan-Kopie (#6) und die experimentellen Grafikoptionen (#7) sind im Launcher umgesetzt. Testdaten decken beschädigte Archive, belegte Zielordner, Prüfsummen, Profilübernahme und kombinierte DXVK-Einstellungen ab. Die Prüfung mit dem offiziellen Archiv verwendet künstliche Spieldaten.

FSR 1.0 (#8) bleibt ein eigener Entwicklungsgegenstand. DXVK 3.2.1 bietet dafür im geprüften Pfad keine fertige Option. Für EASU und RCAS benötigen wir einen separaten Skalierer oder eine Einbindung in die Bildausgabe. Erst nach Tests von Vollbildwechseln, HUD, Schärfe und Bildzeiten wird eine Option angeboten. Die gemeldeten 2×/4×/8×-Samplezahlen der GPU reichen nicht aus, um die AA-Stufen des Spiels sicher zuzuordnen.
## 22.12.2026 · Lichtprofil und Spielinstallation

Der Spieler hat das 2K-HUD aus 0.2.0 erfolgreich getestet. Die Anzeigen wirken deutlich weniger kantig. Die zusätzliche Schärfe fiel geringer aus als gewünscht. Der Schwerpunkt wechselt zu vorhandenen Lichtquellen und anschließend zur Untersuchung indirekter Beleuchtung.

Für 0.3.0 übernimmt das Setup die Einrichtung der Spieldateien. In einer temporären Installation wurden 22 Missionsarchive geprüft. Ein erzwungener Fehler vor der dritten Ersetzung stellte die ersten beiden Archive wieder her. Licht und HUD kombiniert, erneutes Anwenden, Licht allein und Wiederherstellung bestanden die SHA-256-Prüfung aller Missionen. Die reale Spielinstallation wurde nicht umgeschrieben. Die visuelle Bewertung steht aus. Details in INSTALLATION.md.