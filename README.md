# Yager Reforged

**Windows 11 · 20.12.2026** — Yager v5.24 läuft auf dem getesteten Rechner mit DXVK 3.2.1 über Vulkan flüssig. Bei 2560 × 1440 (16:9) bestätigt der Spieler ein unverzerrtes Cockpit und stimmige Größenverhältnisse.

[Startbericht #1](https://github.com/Max69-01/Yager-Reforged/issues/1) · [Vulkan #2](https://github.com/Max69-01/Yager-Reforged/issues/2) · [Breitbild #3](https://github.com/Max69-01/Yager-Reforged/issues/3) · [Testanleitung](TEST.md) · [Projektprotokoll](PROTOKOLL.md)

## Launcher für Windows 11 x64

[Downloads](https://github.com/Max69-01/Yager-Reforged/releases/latest) · [Änderungen](CHANGELOG.md) · [Build und Releases](RELEASING.md)

**Ab 0.1.1** installiert das Setup standardmäßig nach C:\Program Files\Yager Reforged. Der Launcher fordert Administratorrechte an. Das Spiel und seine lokalen Bibliotheken übernehmen diese Rechte beim Start. Deshalb den angezeigten Pfad und die Herkunft der Dateien vor dem Bestätigen prüfen. Die Benutzerinstallation 0.1.0 hat einen separaten Deinstallationspfad.

Für die getestete Vulkan-Konfiguration muss der ausgewählte Spielordner beide x32-DLLs von DXVK 3.2.1 enthalten. Die alte Einstellung kann noch auf die Originalinstallation zeigen. Beim ersten Wechsel den vorgeschlagenen Vulkan-Ordner und Profil 101 prüfen und speichern. Der Hashvergleich gilt für die getestete Version. Andere Wrapper werden nicht automatisch als DXVK bestätigt.

Der Launcher benötigt eine eigene Installation. Wähle einen vertrauenswürdigen, beschreibbaren Spielordner mit yager_sse.exe und config.ysc. Der Launcher startet immer die EXE aus diesem Ordner. Ein ausgewähltes Profil bestimmt, welche Konfiguration zusätzlich zur globalen Datei geändert wird. Im Spiel dasselbe Profil wählen. Ohne Profil gilt nur die globale Datei.

Auflösung, VSync, Schatten und Detailtexturen werden in den YSC-Dateien gespeichert. Zum Wiederherstellen bei beendetem Spiel die passende .bak-Kopie zurückkopieren. Die XP-Option fordert den Modus beim Start an. Bereits in Windows gesetzte Kompatibilitätseinstellungen bleiben bestehen. Die Begrenzung der Bildrate wird nur für die geprüfte DXVK-Version gesetzt. Lokale d3d8.dll und d3d9.dll allein belegen keine funktionierende Vulkan-Ausgabe.

Für die getestete Vulkan-Kopie siehe [Vorbereitung](TEST.md). Die Kopie liegt im temporären Ordner und kann von Windows bereinigt werden. Spielstände separat sichern. Der Launcher installiert keine Spiele, Treiber oder Bibliotheken.

## Getestete Einstellungen

Im [Teststarter](Yager-Test.cmd) Option 2 wählen. Getestet mit Intel Iris Xe, XP-SP3-Kompatibilität und Profil 101. Nach dem Anlegen des Profils das Spiel schließen und im Projektordner in PowerShell `.\Set-Resolution.ps1` ausführen. Das [Skript](Set-Resolution.ps1) sichert beide Konfigurationen und setzt die Vulkan-Kopie auf 2560 × 1440. Danach erneut Option 2 wählen.

Die Kameraeinstellungen bleiben unverändert. Ob die 16:9-Ansicht exakt die Bildhöhe von 4:3 beibehält und nur seitlich mehr zeigt, ist noch nicht durch einen direkten Bildvergleich belegt.

## Ziel

Flüssiges Spielen unter Windows 11 und Linux, gemeinsames LAN-Spiel auf beiden Plattformen und Erweiterungen durch eigene Inhalte. Zuerst untersuchen wir die vorhandene PC-Version. Im Repository liegen nur eigene Werkzeuge und Dokumentation. Jeder Test setzt eine lokale Spielinstallation voraus.

## Roadmap

| Etappe | Umsetzung | Woran wir Erfolg erkennen |
| --- | --- | --- |
| 1 · Windows 11 | Direct3D 8 mit DXVK/Vulkan vergleichen und Ruckler messen | Wiederholbarer Missionsstart, gleichmäßige Bildzeiten und korrekte Spielgeschwindigkeit |
| 2 · Engine | CPU- und GPU-Zeiten trennen, teure Aufgaben identifizieren, unabhängige Arbeit parallelisieren | Weniger lange Einzelbilder bei unverändertem Spielverhalten |
| 3 · Grafik | Auflösung, Seitenverhältnis und HUD prüfen, anschließend FSR evaluieren | Scharfes HUD und messbarer Gewinn bei GPU-Limit |
| 4 · Linux | Gleiche Szene unter Wine oder Proton mit Vulkan testen | Bild, Ton, Eingabe, Speichern und Laden funktionieren |
| 5 · LAN | Bestehendes Netzwerkspiel zwischen Windows und Linux testen, Host wechseln | Beide Systeme können beitreten und eine Runde ohne Synchronisationsfehler abschließen |
| 6 · Erweiterungen | Schnittstellen für Spielregeln und eigene Inhalte untersuchen | Ein neuer Modus und ein eigenes Inhaltspaket lassen sich installieren und wieder entfernen |

DXVK übersetzt Grafikaufrufe. Es liefert keinen Zugriff auf die interne Spiellogik. Hier liegt kein Engine-Quellcode vor. Vor Änderungen an der Simulation, zeitlichem Upscaling oder neuen Spielmodi müssen wir die verfügbaren Schnittstellen klären. Neue Funktionen werden erst nach Tests als unterstützt geführt.

