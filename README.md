# Starkins Launcher

[Starkins Launcher 2.1.0 für Windows x64 herunterladen](https://raw.githubusercontent.com/Lechon88/Starkins-Launcher/main/packages/2.1.0/Starkins_Launcher_v2.1.0.exe) · [Dirt Town](https://github.com/Lechon88/Starkins-DirtTown-Launcher) · [Statistik](https://starkins-dirttown-stats.lechon88.chatgpt.site)

Der Launcher verwaltet Projekte in einem gemeinsamen Fenster. Beim ersten Start einen Anzeigenamen wählen und **Dirt Town** direkt im Dashboard öffnen. Unter **Projekte** lässt sich das aktive Projekt wechseln. Im Dashboard kannst du auch [Starkins Discord](https://discord.gg/tTJYVGn5n3) öffnen oder den Einladungslink kopieren. Das Modul lädt einmalig rund 7,7 MB. Über **Alle Projekte** geht es zurück. Bereits geladene Module stehen auch offline zur Verfügung.

Windows 10 oder 11, x64, .NET Framework 4.8. Die EXE ist nicht digital signiert. Bei einem bekannten Launcher-Update muss dieses zuerst installiert werden.

## Umstieg von 1.x

Im alten Launcher **Updates prüfen** und das Launcher-Update starten. Die vorhandene Verknüpfung funktioniert weiter. Der alte Installationspfad bleibt aus Kompatibilitätsgründen erhalten. Das Profil wird einmalig übernommen. Die Mod-Dateien bleiben unverändert.

## Freiwillige Statistik

Der Anzeigename bleibt lokal. Bei Teilnahme überträgt der Launcher eine zufällige Installationskennung über HTTPS an die Statistikseite. Dort werden der Hash der Kennung und der letzte Meldezeitpunkt gespeichert. Öffentlich sichtbar ist die Gesamtzahl der teilnehmenden Installationen der letzten 30 Tage. Nach dem Ausschalten werden keine weiteren Meldungen gesendet. Einträge, die älter als 30 Tage sind, werden bei der nächsten Meldung entfernt.

## Entwicklung

- Hier liegen die Startseite, das Profil und der Launcher-Updater. Mit PowerShell im Projektordner `./build.ps1` ausführen. Für den Integrationstest `./build.ps1 -TestModule C:\Pfad\Starkins_DirtTown_v1.0.0.exe` verwenden. Der Test öffnet das echte Modul und prüft die Navigation.
- `projects.json` ist die öffentliche Projektliste. `embedded.json` liefert die Ausgangsversion. Der Launcher nutzt die höchste gültige Revision. Für Änderungen an der Liste die Revision erhöhen.
- Neue Projekte analog zu Dirt Town mit einer eindeutigen ID, einem öffentlichen Repository unter Lechon88/Starkins-… und einer geprüften Startversion eintragen. Das Projekt veröffentlicht seine eigene `project.json` mit version, asset.file, asset.bytes, asset.sha256 und asset.url. Die Datei liegt unter `packages/<Version>/<Dateiname>.exe` im jeweiligen Repository. Die Windows-Dateiversion muss zur veröffentlichten Version passen. Ausschließlich eigene vertrauenswürdige Projekte eintragen.
- `winforms-v1` lädt ein .NET Framework-Modul mit öffentlicher statischer Methode `StarkinsProject.Entry.Create()`, die ein Windows-Forms-Formular zurückgibt. Mit `Close()` geht es zurück. `app` startet eine eigenständige portable Windows-EXE. Ohne eigenes eingebettetes Bild erscheint das Starkins-Logo.
- Für ein neues Launcher-Release die Versionsangaben und den Build anpassen, die EXE unter `packages/<Version>/` ablegen und in `projects.json` den Launcher-Eintrag samt SHA-256 und Dateigröße aktualisieren. Die Revision erhöhen. Der Katalog für Dirt Town bleibt davon unabhängig.
