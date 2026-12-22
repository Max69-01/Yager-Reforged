# Spielinstallation · Vorschau 0.3.0

## Einrichten

1. Spiel und Launcher schließen. Eigene Spielstände unabhängig sichern. Nur einen vertrauenswürdigen lokalen Spielordner verwenden. Die Werkzeuge und das gestartete Spiel laufen mit erhöhten Rechten.
2. Am Ende des interaktiven Setups **Spielordner wählen und Spieldateien einrichten** öffnen. Später geht das über **Yager Reforged - Spielinstallation** im Startmenü oder über **Yager-Maintenance.exe** im ZIP. Stille Installationen ändern keine Spieldateien.
3. Den Ordner mit yager_sse.exe wählen. Wer bereits das 2K-HUD getestet hat, kann den geprüften 2K-Ordner weiterverwenden. Der vorgewählte Pfad stammt aus den Launcher-Einstellungen. Bitte vor der Bestätigung kontrollieren.
4. Bei Bedarf separat **Vulkan einrichten** wählen. Das Werkzeug prüft DXVK 3.2.1, verwendet das lokale Archiv in Downloads oder lädt es von GitHub. Fremde DLLs werden nicht überschrieben.
5. Lichtprofil und bei Bedarf **2K-HUD ergänzen** auswählen. **Anwenden** bestätigen. Das Werkzeug ersetzt die ausgewählten Missionsdaten direkt im Spielordner. Der Launcher muss beim nächsten Start denselben Ordner verwenden. Er verwaltet Profile, Auflösung, Grafikoptionen, Spielstart und Prozessende.

## Sicherung und Wiederherstellung

Die Vorschau akzeptiert die geprüfte Ausgabe 5.24 mit 22 bekannten Missionsarchiven und die geprüfte 2K-Variante. Für jedes Archiv enthält Profiles.txt vier SHA-256-Werte in der Reihenfolge Original, HUD, Licht, Licht mit HUD. Abweichende Versionen oder Mods werden abgewiesen. Es werden keine Spielarchive verteilt.

Reforged-Backup im Spielordner enthält vor dem ersten Austausch gesicherte Missionen. Den Ordner aufbewahren. Bis zu 4 GB Platz für Sicherung und Arbeitsdateien einplanen. Einstellungen und Spielstände bleiben im selben Ordner. Jedes Profil wird vom gesicherten Zustand aus berechnet. Ein bereits vor der Installation vorhandenes 2K-HUD bleibt Teil dieses Zustands.

Das Werkzeug bereitet zuerst alle Änderungen vor und prüft die Zielwerte. Es ersetzt Dateien einzeln und versucht bei Fehlern, abgeschlossene Schritte zurückzunehmen. Nach Stromausfall oder Prozessabbruch vor dem nächsten Spielstart die Einrichtung erneut öffnen und **Missionen wiederherstellen** wählen. Bei unbekannten Prüfsummen keine Sicherung entfernen. Die Operation ist nicht über alle 22 Dateien hinweg atomar.

Vor dem Deinstallieren bei Bedarf **Missionen wiederherstellen** ausführen. Die Deinstallation des Launchers lässt die Spielinstallation, DXVK und Sicherungen bestehen. Die Wiederherstellung betrifft ausschließlich Missionen.

## Lichtprofil und Grenzen

Erste Testwerte für 22 Einzelspielermissionen

- 366 Punktlichtdefinitionen in eingebetteten YSC-Skripten erhalten rund 15 % mehr Reichweite. Relative Größen und Dämpfungsformeln bleiben erhalten. Die Zahl bezeichnet Definitionen, keine gleichzeitig aktiven Lichtquellen.
- Die diffuse Sonnenfarbe steigt pro Kanal um 4 % bis höchstens 1,0. Die Richtung bleibt erhalten.
- Der globale Umgebungswert des Renderers steigt pro Farbkanal um 5 % mit Rundung. Das separate Gelände-Ambient, Nebel, Kamera und Sichtfeld bleiben unverändert.

Das Profil verändert die vorhandenen Lichtparameter. Es berechnet keine Lichtreflexionen zwischen Oberflächen. Dynamische Schatten, indirektes Licht, Menü, Mehrspieler und Showrooms sind nicht Bestandteil dieses Versuchs. Die ausführbare Spieldatei bleibt unverändert.

## Abnahme vor einer Veröffentlichung

- [ ] Eine helle und eine dunkle Mission bei identischer Kamera und denselben Grafikeinstellungen mit und ohne Profil vergleichen. Schattenzeichnung, Himmel, Wasser und Cockpit auf Überstrahlung prüfen.
- [ ] Raketen, Feuer, Explosionen und aufnehmbare Gegenstände in Bewegung testen. Auf sichtbare Reichweitengrenzen und Flackern achten.
- [ ] Framezeiten nach Issue #12 erfassen und mit dem Ausgangszustand vergleichen.
- [ ] Interaktives Setup, Installation im bereits getesteten 2K-Ordner und Rückkehr zum gesicherten Stand prüfen.
- [ ] Danach für indirektes Licht untersuchen, ob der Grafikpfad Tiefenwerte, Oberflächenorientierung und ein Bild vor dem HUD bereitstellt. Erst nach einem Vergleich in derselben Szene über einen Renderer-Prototyp entscheiden.
