# Releases

Der Ablauf orientiert sich an [Open Work Work](https://github.com/saschb2b/open-work-work/tree/dev/.github/workflows). Hier ist main der Integrationsbranch. Das erste Ziel ist Windows x64.

1. Branch release/X.Y.Z anlegen. VERSION, AssemblyVersion in Launcher.cs, version in launcher.manifest, Standardwert in build.ps1 und den obersten Abschnitt in CHANGELOG.md gemeinsam aktualisieren.
2. Lokal unter Windows im Projektverzeichnis .\build.ps1 ausführen. Für -Package zusätzlich Inno Setup 6 installieren und in einem sauberen Arbeitsverzeichnis bauen. Der Build überschreibt kein vorhandenes dist-Verzeichnis.
3. Pull Request nach main öffnen. Workflow-Lint, Dokumentationsprüfung, PowerShell-Parser, Compiler mit Warnungen als Fehler, Konfigurationstests, GUI-Initialisierung und Paketprüfung müssen erfolgreich sein. Der Status release-ready fasst das Ergebnis zusammen. Diese Pipeline kontrolliert die Veröffentlichung. Branchschutz ist eine eigenständige Repository-Einstellung.
4. Bei grünem Status mergen. Release validiert Branch und Version, ruft CI erneut auf und lädt exakt deren Windows-Paket herunter. Nur der letzte Job darf nach Prüfung der SHA-256-Werte Tag und GitHub-Release veröffentlichen. Ausschließlich die vier Dateien aus dist werden veröffentlicht.
5. GitHub-Release und Downloads prüfen. Alternativ löst ein vX.Y.Z-Tag auf einem Commit aus main den Ablauf aus. Manueller Start auf main prüft standardmäßig nur, mit publish wird veröffentlicht. Bestehende Releases werden nicht überschrieben. Bei einer Korrektur eine neue Version verwenden.

Das Manifest ist für externe Werkzeuge gedacht. Der Launcher lädt keine Updates automatisch. Keine Spieldaten, lokalen Profile oder Fremdbibliotheken einchecken.
