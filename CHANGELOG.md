# Änderungen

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
