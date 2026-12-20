# Yager Reforged

**20.12.2026 · Windows 11** — Yager startet direkt über `yager_sse.exe` mit XP SP3. Es ruckelt durchgehend. [Startbericht #1](https://github.com/Max69-01/Yager-Reforged/issues/1) · [Testanleitung](TEST.md) · [Projektprotokoll](PROTOKOLL.md)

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
