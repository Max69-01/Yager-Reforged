# Yager Reforged

**Windows 11 · 20.12.2026** — Yager v5.24 läuft auf dem getesteten Rechner mit DXVK 3.2.1 über Vulkan flüssig. Bei 2560 × 1440 (16:9) bestätigt der Spieler ein unverzerrtes Cockpit und stimmige Größenverhältnisse.

[Startbericht #1](https://github.com/Max69-01/Yager-Reforged/issues/1) · [Vulkan #2](https://github.com/Max69-01/Yager-Reforged/issues/2) · [Breitbild #3](https://github.com/Max69-01/Yager-Reforged/issues/3) · [Testanleitung](TEST.md) · [Projektprotokoll](PROTOKOLL.md)

## Launcher für Windows 11 x64

[Downloads](https://github.com/Max69-01/Yager-Reforged/releases/latest) · [Änderungen](CHANGELOG.md) · [Build und Releases](RELEASING.md)

**Ab 0.1.1** installiert das Setup standardmäßig nach C:\Program Files\Yager Reforged. Der Launcher fordert Administratorrechte an. Das Spiel und seine lokalen Bibliotheken übernehmen diese Rechte beim Start. Deshalb den angezeigten Pfad und die Herkunft der Dateien vor dem Bestätigen prüfen. Die Benutzerinstallation 0.1.0 hat einen separaten Deinstallationspfad.

## Vorschau auf 0.3.0

[Spielinstallation und Wiederherstellung](INSTALLATION.md) erklärt das neue Einrichtungswerkzeug. Lichtprofil, 2K-HUD und Vulkan werden im gewählten Spielordner eingerichtet. Der Launcher übernimmt den erweiterten Start. Die Lichtwirkung ist noch im Spiel zu prüfen.

### Spiel beenden

Den Launcher während des Spiels geöffnet lassen. Nach dem ersten erkannten Spielfenster prüft er jede Sekunde, ob der von ihm gestartete Prozess noch läuft. Wenn 60 Sekunden lang kein sichtbares oder minimiertes Fenster dieser Instanz mehr vorhanden ist, beendet er den Prozess zwangsweise. Ein zurückkehrendes Fenster setzt die Frist zurück. Beim normalen Beenden wartet der Launcher auf das Prozessende und ermöglicht dann einen Neustart.

Bei einem ungewöhnlich langen fensterlosen Lade- oder Speichervorgang kann dabei ungespeicherter Fortschritt verloren gehen. Wer den Launcher nach Rückfrage schließt, beendet damit die Überwachung. Bereits vor dem Start verwaiste oder separat gestartete Prozesse bleiben unberührt.

### Grafik

Unter **Grafikeinstellungen** die Option **FPS im Spiel anzeigen** aktivieren, übernehmen und speichern. Die Anzeige ist standardmäßig aus und erfordert geprüftes DXVK 3.2.1. Der Launcher setzt beim nächsten Spielstart nur für den Spielprozess DXVK_HUD auf fps oder 0. Die Anzeige ist unabhängig vom FPS-Limit und funktioniert auch ohne die optionale [2K-HUD-Anpassung](HUD.md).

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

