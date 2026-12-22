# Vorschau 0.3.0

Aktuelle Abnahme siehe INSTALLATION.md. Die folgenden älteren Tests dokumentieren auch frühere Bedienwege.

# Vorschau 0.2.0

- Aus einer Mission regulär beenden. Im Taskmanager unter Details prüfen, ob die angezeigte PID von yager_sse.exe verschwindet. Bei einem Hänger mit geschlossenem Fenster den Launcher offen lassen. Nach rund 60 Sekunden muss nur diese PID verschwinden. Danach erneut starten.
- Minimieren und Alt-Tab für mehr als eine Minute testen. Das Spiel muss weiterlaufen. Einen Menüwechsel und die Rückkehr aus einer Mission prüfen. Beim Schließen des Launchers während des Spiels die Rückfrage mit Nein beantworten und die weitere Überwachung prüfen.

- Mit bisherigen Einstellungen starten. Die FPS-Anzeige ist zunächst aus. Ohne bestätigtes DXVK bleibt der Schalter gesperrt.
- Mit DXVK die Anzeige einschalten, abbrechen und kontrollieren. Danach übernehmen, speichern und Launcher neu öffnen. Mit und ohne FPS-Limit starten. Im Menü und in der Mission auf sichtbare FPS und freie Sicht auf die Instrumente achten. Nach dem Ausschalten und Neustart darf kein Zähler bleiben.
- Die 2K-Testkopie nach HUD.md mit der Originaldarstellung vergleichen. Auch mit FPS-Zähler prüfen.

# Version 0.1.3 · Abnahme unter Windows 11

- In beiden Ansichten auf ein lesbares Logo über dem Flugzeugmotiv achten. Unter Grafikeinstellungen Schatten und FPS-Limit ändern, mit Esc verwerfen und erneut öffnen. Danach übernehmen, speichern und nach einem Neustart kontrollieren. Ohne geprüftes DXVK müssen die vier DXVK-Optionen gesperrt bleiben.
- Ein Profil mit früher deaktivierter XP-Option laden. Die Checkbox muss fehlen. Profil, FPS-Limit und Texturfilter müssen erhalten bleiben. Beim Spielstart mit und ohne Vulkan muss der Spielprozess "__COMPAT_LAYER=WINXPSP3" erhalten.
- In einem neuen Ordner **Vulkan einrichten** testen. Quellprofil und Spielstände vorab sichern. Ein bereits existierendes Ziel muss abgewiesen werden. Beim nächsten Start müssen der neue Ordner und das ausgewählte Profil erhalten bleiben.
- Im neuen Ordner nach dem Start den Zeitstempel von yager_sse_d3d9.log prüfen. Auf DXVK 3.2.1, die verwendete GPU, die effektive Konfiguration und die tatsächliche Puffergröße achten. Das Menü kann auf 800 × 600 wechseln. In der Mission sollte die eingestellte Auflösung zurückkehren.
- Erst Standard, dann 8× Anisotropie testen. Bei gleicher Kameraposition auf Boden, Wasser und HUD achten. Negative Mip-LOD-Werte können Schärfe und Flimmern verstärken. Clamp und negativer Bias sind Alternativen. Sample Shading setzt aktives MSAA voraus und kann Leistung kosten.
- Keine automatische FSR-Skalierung. FSR benötigt zusätzliche Bildverarbeitung. Der bisherige Vollbildpfad wechselt beim Menü die Auflösung. Eine Skalierung des gesamten Bildes würde auch das HUD verändern. Native Ausgabe bleibt die Referenz.

## Archivierter Vergleich über den Teststarter

Die folgenden Schritte sind nur für den separaten Originalvergleich aus dem Repository erforderlich. Der neue Launcher benötigt den Teststarter nicht.

## Windows 11 · Grafikvergleich

[Fehlerbericht #2](https://github.com/Max69-01/Yager-Reforged/issues/2) · **Experiment**. DXVK unterstützt Windows [nicht offiziell](https://github.com/doitsujin/dxvk/wiki/Windows). Ein installierter Vulkan-Loader garantiert keine Treiberkompatibilität.

## Einmalige Vorbereitung für die getestete MagiPacks-Ordnerstruktur

1. Spiel beenden. Lokale Installation mit yager_sse.exe, config.ysc, Data, Movies und Music bereithalten. Rund 12 GB frei lassen.
2. [DXVK 3.2.1](https://github.com/doitsujin/dxvk/releases/tag/v3.2.1) als dxvk-3.2.1.tar.gz in Downloads speichern. Das Skript prüft den SHA-256-Wert vor dem Entpacken.
3. Im Projektordner in PowerShell ` .\Prepare.ps1 ` ausführen. Für abweichende Pfade die Parameter -Game und -Archive nutzen. Die Vorbereitung erzeugt zwei lokale Testkopien unter `%USERPROFILE%\AppData\Local\Temp\Yager-Reforged-321`. Bei eigenem -Root den Zielpfad auch im Starter anpassen.
4. Yager-Test.cmd per Doppelklick öffnen. Bei bereits vorbereiteten Kopien genügt dieser Schritt.

## Ablauf

| Taste | Test | Beobachtung |
| --- | --- | --- |
| 1 | Original, 32 Bit | Ruckeln wie beim Direktstart? |
| 2 | DXVK, 32 Bit, D3D8 und D3D9 | Sind GPU, FPS und Bildzeitdiagramm sichtbar? |
| 3 | DXVK mit angefordertem 60-FPS-Limit | Nur bei hohen FPS testen. Greift das Limit und wird das Spiel ruhiger? |

Der Starter fordert für alle Varianten XP SP3 pro Prozess an und startet ohne DxWnd. Keine Grafikoptionen zwischen den Läufen ändern. Nach jedem Test das Spiel schließen. Eine fehlende Anzeige allein beweist keinen Fehler. Im Vulkan-Ordner die neuesten .log-Dateien auf DXVK-Version, gewähltes Gerät und Fehler prüfen.

Jeweils 30 Sekunden Hauptmenü und denselben 60-Sekunden-Abschnitt einer Mission zweimal beobachten. Den ersten Durchlauf getrennt angeben, da Shader-Kompilierung das Ergebnis beeinflussen kann. Bei 60 FPS entspricht ein Bild etwa 16,7 ms. Auffällige Spitzen, ungleichmäßiges Spieltempo, Ton- und Eingabeprobleme in #2 melden. Für vergleichbare Messwerte beider Pfade ist eine separate Framezeitaufzeichnung vorgesehen.

## Rückkehr zum Original

Die bisherige Installation wie gewohnt starten. Die Testkopien können weiterhin dieselben Registry-Einstellungen und Spielstände verwenden. Keine wichtigen Spielstände überschreiben. Vor dem Entfernen der Testordner neue Spielstände und benötigte Logs sichern. Keine Spieldaten ins Repository hochladen.
