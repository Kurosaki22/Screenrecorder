# GUI-Overhaul: Leiste in Mittelgrau

Referenz: `docs/mockups/graphit.html` (Variante `p-grau`).

## Ziel
Simpel, nicht langweilig, nicht voll, alle Funktionen im Hauptfenster direkt sichtbar. Alle Fenster im selben Stil.

Nicht-Ziele: neue Funktionen, neue Abhängigkeiten, Änderungen an Aufnahme/Encoding.

## Ansätze
| Ansatz | Abwägung |
|---|---|
| Karte/Kapsel (Entwürfe 1, 3, 4) | Eigener Look, aber hochkant bzw. Funktionen versteckt |
| Panel am Aufnahmerahmen (2) | Größter Umbau, kein Hauptfenster |
| **Leiste als Hauptfenster (5), gewählt** | Look von 2, normales Fenster, kleiner Umbau |

## Entscheidungen
**Hauptfenster** (ca. 750 px): Bereich ▾, Ton, Mikro, Pegel ▾, Video ▾ │ Bild, Pause, Öffnen, Einstellungen │ Aufnehmen.
- ▾ = öffnet Untermenü.
- Ton/Mikro: Klick = an/aus, synchron mit den Häkchen im Mixer; während der Aufnahme gesperrt (Quellen stehen beim Start fest, wie die Häkchen heute).
- Pegel öffnet den vorhandenen Mixer (ersetzt Knopf „Ton“). „Codecs“ heißt „Video“.
- Während der Aufnahme: Aufnehmen → Stopp; Bereich, Video, Einstellungen grau (wie heute). Pause grau, wenn nicht aufgenommen wird.
- Unten Infozeile: Status (bereit / REC Zeit · MB), Bereich, fps · Encoder.

**Farben dunkel** (`Themes/Dark.xaml`):
| Rolle | Wert |
|---|---|
| Fenster | `#3A3A3E` |
| Fläche | `#48484D` |
| Infozeile | `#313135` |
| Linie | `#24FFFFFF` |
| Text / gedämpft | `#FFFFFF` / `#C6C6CC` |
| Aufnahme | `#C93C42` |
| Aktiv | Fläche + 3 px weißer Strich unten |

**Mixer, Menüs, Einstellungen:** Inhalt unverändert, neue Farben.
Haken, Regler, Radioknöpfe: neutral (hellgrau bzw. im hellen Schema dunkel) statt Windows-Akzentfarbe. Menüs in Fensterfarbe. Farbknopf (Klickfarbe): neutral mit Farbpunkt.
**Pause:** Hellgrau `#E4E4E8` statt Orange (Mini-Leiste, Statuszeile; im hellen Schema Dunkelgrau). Der Aufnahmerahmen auf dem Desktop bleibt bei Pause orange, weil Hellgrau auf weißen Fenstern kaum sichtbar wäre. Gelb bleibt nur im Pegel des Mixers (Warnbereich).
**Mini-Leiste** (Variante „Marke“, ca. 270 × 46 px, immer dunkel, Mittelgrau):
- Links Feld „REC“ (rot) bzw. Pause-Zeichen (hellgrau), Mitte Zeit `hh:mm:ss` über Dateigröße, rechts Pause/Weiter und Stopp als Block.
- „Warte auf Bild“ (Fensteraufnahme ohne erstes Bild) ersetzt Zeit und Größe; Leiste wird dafür breiter.

## Meine Festlegungen (bitte prüfen)
1. Helles Schema: heutige Farben aus `Light.xaml`, neues Layout.
2. Hotkeys F3/F4/F8 stehen im Tooltip statt unter dem Knopf; F2 bleibt sichtbar.
3. Titelleiste bleibt die von Windows; Farbe wird auf die Fensterfarbe gesetzt (DWM), kein eigener Fensterrahmen.
4. Rote Schrift auf Grau: `#FF8A8D` (Lesbarkeit).

## Dem Umsetzer überlassen
Abstände, Radien, Verläufe/Schatten nah am Mockup.

## Prüfung
`dotnet build`, `dotnet test --filter "Category!=Integration"`, `tools/shoot.ps1` für Screenshots (hell/dunkel, DE/EN, bereit/Aufnahme).
