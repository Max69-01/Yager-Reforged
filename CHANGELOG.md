# Änderungen

## 0.3.0

- Vorschau für die geprüfte Ausgabe 5.24. Das Setup bietet die separate Spielinstallation mit Sicherung und Wiederherstellung der Missionen an. Der Launcher verwaltet Start und Einstellungen.
- Das experimentelle Lichtprofil passt direkte Lichtquellen und Umgebungslicht an. Indirekte Beleuchtung ist noch offen.
- Das 2K-HUD lässt sich in den gewählten Ordner integrieren. Siehe INSTALLATION.md.

## 0.2.0

- Der offene Launcher beendet eine selbst gestartete Yager-Instanz, wenn nach dem Schließen des Spielfensters 60 Sekunden lang kein Fenster zurückkehrt. Minimierte und separat gestartete Spiele bleiben erhalten.

- Unter Grafikeinstellungen lässt sich die FPS-Anzeige von DXVK unabhängig vom FPS-Limit ein- und ausschalten.
- Der experimentelle HUD-Test skaliert drei Symboltexturen auf 2048 × 1024 in einer separaten Kopie. Die Anleitung HUD.md liegt beiden Paketen bei.

**Teststand:** Die 2K-Texturen wurden in 22 Missionsarchiven geprüft, die FPS-Konfiguration mit und ohne Limit getestet und das Prozessende mit Testprogrammen simuliert. Die Sichtprüfung und der Test des Spielendes mit Yager stehen noch aus.

**Hinweis zum Spielende:** Den Launcher für die Überwachung geöffnet lassen. Bleibt das Spiel etwa beim Laden oder Speichern nach dem ersten Fenster länger als 60 Sekunden ohne sichtbares oder minimiertes Fenster, kann das erzwungene Ende ungespeicherten Fortschritt kosten.

## 0.1.3

Die kompaktere Hauptansicht zeigt Spielordner, Profil und Auflösung. Die sieben weiteren Grafikoptionen stehen unter **Grafikeinstellungen**. Das neue Yager-Reforged-Logo und das Flugzeugmotiv sind im Launcher eingebettet.

Der Launcher fordert Windows XP SP3 bei jedem Spielstart automatisch an. Die bisherige Checkbox entfällt. Alte Profile und Grafikeinstellungen bleiben erhalten.

## 0.1.2

### Vulkan dauerhaft einrichten

Wähle deine eigene Yager-Installation oder die vorhandene Vulkan-Testkopie. **Vulkan einrichten** übernimmt die benötigten Spieldaten, Konfigurationen und Spielstände in einen neuen Ordner. Wenn die geprüften Grafikbibliotheken fehlen, verwendet der Launcher das lokale Archiv oder lädt DXVK 3.2.1 nach Bestätigung von GitHub. Alle kopierten Dateien werden mit SHA-256 verglichen. Bestehende Zielordner werden abgelehnt.

### Mehr Kontrolle über die Grafik

- Anisotrope Filterung mit 2×, 4×, 8× oder 16× für schräge Texturflächen.
- Mip-LOD für schärfere Texturen oder Clamp gegen Flimmern durch negative LOD-Werte.
- Experimentelles Sample Shading bei bereits aktivem MSAA. Diese Option aktiviert kein MSAA.
- Alle neuen Optionen sind standardmäßig neutral und lassen sich mit dem FPS-Limit kombinieren. Die Kameraeinstellungen bleiben erhalten.

### Installation und Grenzen

Windows 11 x64. Den bisherigen Launcher schließen, Setup.exe ausführen oder die portable ZIP entpacken. Beide Varianten sind unsigniert. Launcher und Spiel laufen mit Administratorrechten. Nur vertrauenswürdige Installationen verwenden. Keine Spieldaten enthalten. Das Setup allein verschiebt keine Spielstände.

Die automatische Übernahme wurde mit Testdaten und dem geprüften DXVK-Archiv getestet. Nicht alle Grafikeinstellungen sind im Spiel erprobt. FSR 1.0, erzwungene MSAA-Stufen und zusätzliche Geometriedetails sind nicht enthalten. Siehe [Testanleitung](https://github.com/Max69-01/Yager-Reforged/blob/v0.1.2/TEST.md).

## 0.1.1

### Installation und Spielstart unter Windows 11

- Setup installiert den Launcher standardmäßig in C:\Program Files\Yager Reforged. Eine alte Benutzerinstallation von 0.1.0 bleibt separat vorhanden. Den alten Launcher bei Bedarf vor der Neuinstallation deinstallieren.
- Setup und Launcher fordern Administratorrechte über Windows an. Auch das direkt gestartete Spiel erbt diese Rechte. Nur vertrauenswürdige Spielordner verwenden. Die Dateien sind nicht signiert.
- Bei einer alten Ordnerwahl ohne die geprüften DXVK-Dateien schlägt der Launcher die vorbereitete Vulkan-Kopie mit Profil 101 vor, wenn beide Spielversionen mit der getesteten EXE übereinstimmen. Vor dem Speichern den Ordner prüfen. Die bisherige Launcher-Einstellung wird gesichert.
- Der Launcher prüft die beiden 32-Bit-Bibliotheken von DXVK 3.2.1 per SHA-256 und weist auf andere oder fehlende Bibliotheken hin. Der alte Grafikpfad kann bereits im Menü stark ruckeln.

### Downloads

Windows x64 als Setup.exe oder portable ZIP. Prüfsummen stehen in SHA256SUMS.txt. Das Spiel und DXVK sind nicht enthalten. Die [Testanleitung](https://github.com/Max69-01/Yager-Reforged/blob/v0.1.1/TEST.md) erklärt die Vorbereitung. Die getestete Vulkan-Kopie läuft über den Teststarter flüssig. Die Wiedergabe über den neuen Launcher ist noch im Spiel zu bestätigen.

## 0.1.0

### Erster Windows-Launcher für Yager

Das Cockpit bleibt in der getesteten Vulkan-Konfiguration bei 2560 × 1440 unverzerrt. Der Launcher bündelt Auflösung, Profil, Schatten, Detailtexturen, VSync und ein optionales DXVK-FPS-Limit. Änderungen an den Konfigurationen werden vor dem Speichern gesichert. Die Kameraeinstellungen bleiben unangetastet.

### Downloads für Windows 11 x64

- **Yager-Reforged-0.1.0-Setup.exe** installiert den Launcher für das aktuelle Benutzerkonto.
- **yager-reforged-0.1.0-windows-x64.zip** entpacken und Yager-Reforged.exe starten.
- **SHA256SUMS.txt** enthält die Prüfsummen. **update.json** beschreibt Version und Downloads für Werkzeuge.

### Erster Start

Eine eigene, vertrauenswürdige Yager-Installation mit yager_sse.exe und config.ysc ist erforderlich. Wähle den Spielordner und das zum Spiel passende Profil. Bei fehlender Konfiguration das Spiel einmal separat starten. Für Vulkan die [Testanleitung](https://github.com/Max69-01/Yager-Reforged/blob/v0.1.0/TEST.md) beachten. DXVK und Spieldaten sind separat erforderlich, wenn du den Vulkan-Pfad nutzen möchtest.

### Grenzen dieser Version

Die Downloads sind nicht digital signiert. Die FPS-Begrenzung erfordert DXVK und wurde nicht messtechnisch bestätigt. Windows 11, Intel Iris Xe und Yager v5.24 wurden mit dem bisherigen Teststarter erprobt. Der neue Launcher wurde mit synthetischen Profilen geprüft. Linux und neue Spielmodi sind noch nicht enthalten.
