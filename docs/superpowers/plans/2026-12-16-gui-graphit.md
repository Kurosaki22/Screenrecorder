# GUI-Overhaul „Mittelgrau“ Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Neues Aussehen für Hauptfenster (Leiste), Mini-Leiste, Mixer, Menüs und Einstellungen.

**Architecture:** Farben über die zwei Paletten `Themes/*.xaml` (inkl. Überschreiben von Fluent-Schlüsseln). Layout nur in XAML plus wenig Code-Behind. Aufnahme/Encoding unverändert.

**Tech Stack:** .NET 10, WPF (Fluent `ThemeMode`), xUnit.

**Spec:** `docs/superpowers/specs/2026-12-16-gui-graphit-design.md`; Optik: `docs/mockups/graphit.html` (`p-grau`).

## Global Constraints

- Keine neuen Funktionen, keine neuen Abhängigkeiten, keine Änderungen an Aufnahme/Encoding.
- Texte immer in `Strings.resx`, `Strings.de.resx` und `Strings.cs`.
- Hell und dunkel müssen beide funktionieren; Sprachen en + de.
- Prüfung je Task: `dotnet build` ohne neue Warnungen; `dotnet test --filter "Category!=Integration"` grün.
- Läuft schon ein `Screenrecorder`-Prozess, nicht beenden, sondern Nutzer fragen.

## Review Focus

1. Fensterbreite darf sich nicht ändern: Aufnehmen/Stopp, Pause/Weiter, de/en, langer Text „Warte auf Bild …“ (Task 3).
2. Theme-Wechsel zur Laufzeit: Akzent, Menüs, Titelleiste folgen ohne Neustart (Task 1).
3. Ton/Mikro in Leiste und Mixer immer gleich, egal wo geklickt (Task 3).
4. Hotkey leer oder von anderem Programm belegt: Tooltip ohne leere Klammern, F2-Zeile leer (Task 3).
5. Fensteraufnahme ohne erstes Bild: Mini-Leiste zeigt Wartetext statt Zeit und bleibt bedienbar (Task 2).

---

### Task 1: Paletten, Fluent-Akzente, Titelleiste, Farbknopf

**Files:**
- Modify: `src/Screenrecorder/Themes/Dark.xaml`, `Themes/Light.xaml`, `App.xaml.cs`, `Native.cs`, `MainWindow.xaml.cs`, `SettingsWindow.xaml(.cs)`, `InputDialog.cs`/`.xaml.cs`
- Test: `tests/Screenrecorder.Tests/UiTests.cs` (neu)

**Interfaces:**
- Produces: `public static void App.PaintCaption(Window window)`; `public static void Native.SetCaptionColors(IntPtr hwnd, System.Windows.Media.Color caption, System.Windows.Media.Color text)`; `UiTests.RepoRoot()`.

- [ ] **Step 1: Branch und Doku committen**

`git switch -c gui-graphit`, dann `git add docs/superpowers docs/mockups/graphit.html && git commit -m "docs: GUI overhaul design and plan"`. `stand-1-und-3.html`, `index.html`, `dist/`, `.serena/` bleiben untracked.

- [ ] **Step 2: Failing test**

`RepoRoot()` läuft von `AppContext.BaseDirectory` aufwärts bis `Screenrecorder.slnx`. Die XAML-Dateien mit `XDocument` lesen.

```csharp
[Fact]
public void Palettes_define_the_same_keys() => Assert.Equal(Keys("Dark"), Keys("Light")); // sortierte x:Key-Liste

[Fact]
public void Dark_palette_is_medium_grey()
{
    Assert.Equal("#3A3A3E", Color("Dark", "GroundBrush"));
    Assert.Equal("#3A3A3E", Color("Dark", "ContextMenuBackground"));
    Assert.Equal("#E4E4E8", Color("Dark", "AccentFillColorDefaultBrush"));
}
```

- [ ] **Step 3: `dotnet test --filter UiTests`** → FAIL (`Dark_palette_is_medium_grey`).

- [ ] **Step 4: Paletten**

| Schlüssel | dunkel | hell |
|---|---|---|
| GroundBrush | `#3A3A3E` | unverändert |
| SurfaceBrush | `#48484D` | unverändert |
| SurfaceRaisedBrush | `#55555B` | unverändert |
| SurfaceLowBrush | `#313135` | unverändert |
| HairlineBrush | `#24FFFFFF` | unverändert |
| InkColor / InkBrush | `#FFFFFF` | unverändert |
| InkMutedBrush | `#C6C6CC` | unverändert |
| OnInkBrush | `#222226` | unverändert |
| RecordBrush / RecordTextBrush | `#C93C42` / `#FF8A8D` | unverändert |
| WarnBrush (Pause) | `#E4E4E8` | `#3F3F46` |

Zusätzlich in **beiden** Dateien Fluent-Schlüssel (in der installierten `PresentationFramework.Fluent` geprüft). `A` = Akzent (dunkel `#E4E4E8`, hell `#222226`), `T` = darauf (dunkel `#222226`, hell `#FFFFFF`):
- `A`: `AccentFillColorDefaultBrush`, `AccentFillColorSecondaryBrush`, `AccentFillColorTertiaryBrush`, `CheckBoxCheckBackgroundFillChecked`, `…CheckedPointerOver`, `…CheckedPressed`, `CheckBoxCheckBackgroundStrokeChecked`, `…CheckedPointerOver`, `…CheckedPressed`, `RadioButtonOuterEllipseCheckedFill`, `RadioButtonOuterEllipseCheckedStroke`, `RadioButtonOuterEllipseCheckedStrokePointerOver`, `SliderThumbBackground`, `SliderThumbBackgroundPointerOver`, `ComboBoxItemPillFillBrush`, `TextControlElevationBorderFocusedBrush`
- `T`: `CheckBoxCheckGlyphForeground`, `CheckBoxCheckGlyphForegroundPressed`, `RadioButtonCheckGlyphFill`, `TextOnAccentFillColorPrimaryBrush`
- `ContextMenuBackground` = GroundBrush-Farbe, `ContextMenuBorderBrush` = HairlineBrush-Farbe

- [ ] **Step 5: `App.ApplyTheme`**

Palette nicht am alten Index ersetzen, sondern entfernen und **ans Ende** der `MergedDictionaries` hängen (nach dem Setzen von `ThemeMode`), damit sie Fluent überschreibt. Danach `PaintCaption` für alle `Current.Windows` mit Titelleiste (`WindowStyle != None`).

- [ ] **Step 6: Titelleiste**

`Native.SetCaptionColors`: `dwmapi.dll DwmSetWindowAttribute`, Attribut 35 (Caption) und 36 (Text), Wert COLORREF `0x00BBGGRR`, Größe 4; HRESULT ignorieren (Windows 10 kennt beides nicht). `PaintCaption` nimmt `GroundBrush`/`InkBrush`. Aufruf in `SourceInitialized` von MainWindow, SettingsWindow, InputDialog.

- [ ] **Step 7: Farbknopf in den Einstellungen**

`SetClickColor` setzt nicht mehr den Hintergrund, sondern `Content` = 14-px-`Ellipse` in der Farbe + `#RRGGBB`. Knopf behält Stil `ActionButton`.

- [ ] **Step 8: Prüfen**

`dotnet test --filter "Category!=Integration"` → PASS. `dotnet run --project src/Screenrecorder`: Einstellungen öffnen, Theme Hell ↔ Dunkel wechseln, Bereich-Menü öffnen. Erwartet: keine Windows-Akzentfarbe an Haken/Regler/Radio, Menü und Titelleiste in Fensterfarbe.

- [ ] **Step 9: Commit** `feat: medium grey palette, neutral accents, caption colour`

---

### Task 2: Mini-Leiste

**Files:**
- Create: `src/Screenrecorder/RecordingText.cs`
- Modify: `src/Screenrecorder/MiniBar.xaml`, `MiniBar.xaml.cs`, `MainWindow.xaml.cs` (`UpdateStatus`)
- Test: `tests/Screenrecorder.Tests/UiTests.cs`

**Interfaces:**
- Produces: `public static class RecordingText { static string Time(TimeSpan t); static string Size(long bytes); }`; `void MiniBar.Update(bool paused, TimeSpan elapsed, long bytes, string? waiting, string pauseTooltip, string stopTooltip)`.

- [ ] **Step 1: Failing test**

```csharp
[Fact]
public void Formats_time_and_size_like_the_bar_shows_them()
{
    Assert.Equal("01:02:03", RecordingText.Time(new TimeSpan(1, 2, 3)));
    CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
    Assert.Equal("0.9 MB", RecordingText.Size(943_718));
}
```

- [ ] **Step 2: Run** → FAIL (Typ fehlt).

- [ ] **Step 3: `RecordingText` anlegen**, in `UpdateStatus` für Zeit und MB verwenden.

- [ ] **Step 4: Mini-Leiste umbauen**

Höhe 46, `CornerRadius` 13, Verlauf `#45454A`→`#333337`, Rand `#2BFFFFFF`, Innenabstand 6, Abstand 14.
- Badge 46×36, Radius 9: Aufnahme `#C93C42`, Text `Strings.Recording` 11 px fett weiß; Pause `#E4E4E8`, Glyph `E769` `#222226`.
- Mitte `MinWidth` 92, zentriert: Zeit 18 px Mono SemiBold weiß, Größe 11 px `#C6C6CC`. `waiting != null` → nur dieser Text (12 px), Zeit/Größe `Collapsed`.
- Rechts Block, Radius 9, je 46×36: Pause (`E769`) bzw. Weiter (`E768`) auf `#1CFFFFFF`, Stopp (`E71A`) auf `#C93C42`. Hover/Pressed wie heute als helle Überlagerung.
- **Heartbeat behalten:** `HeartbeatBrushes` werden zwei Verläufe, die sich nur im unteren Stop um 1 Stufe unterscheiden (`#333337`/`#333338`). Ohne den Wechsel liefert Windows Graphics Capture bei stillem Bildschirm keine Frames. Start-`Background` = erster Eintrag.

- [ ] **Step 5: Aufrufer**

`UpdateStatus` übergibt `waiting` = `Strings.WaitingForWindow` unter derselben Bedingung wie heute, sonst `null`.

- [ ] **Step 6: Prüfen** `dotnet test --filter "Category!=Integration"` → PASS. App starten, aufnehmen: Leiste läuft, Pause zeigt graues Feld, Fensteraufnahme ohne Bewegung zeigt Wartetext. Die Leiste ist von Screenshots ausgeschlossen (`WDA_EXCLUDEFROMCAPTURE`), Optik prüft der Nutzer am Bildschirm.

- [ ] **Step 7: Commit** `feat: redesigned mini bar`

---

### Task 3: Hauptfenster als Leiste

**Files:**
- Modify: `src/Screenrecorder/MainWindow.xaml`, `MainWindow.xaml.cs`, `App.xaml`, `AudioMixer.xaml.cs`, `RecordingText.cs`, `Resources/Strings.cs`, `Strings.resx`, `Strings.de.resx`
- Test: `tests/Screenrecorder.Tests/UiTests.cs`

**Interfaces:**
- Consumes: `RecordingText.Time/Size`, `App.PaintCaption`.
- Produces: `static string RecordingText.Area(AreaMode mode, PixelRect region)`; `void AudioMixer.SetSources(bool system, bool mic)`; `x:Name`s (= UIA AutomationId) `AreaButton, SoundToggle, MicToggle, LevelButton, VideoButton, ScreenshotButton, PauseButton, OpenButton, SettingsButton, RecordButton`.

- [ ] **Step 1: Failing tests**

```csharp
[Fact]
public void Area_label_shows_size_or_mode()
{
    Assert.Equal("1280×720", RecordingText.Area(AreaMode.Region, new PixelRect(0, 0, 1280, 720)));
    Assert.Equal(Strings.AllScreens, RecordingText.Area(AreaMode.AllScreens, default));
    Assert.Equal(Strings.WindowShort, RecordingText.Area(AreaMode.Window, default));
}

[Fact]
public void German_and_English_have_the_same_strings() => Assert.Equal(ResxKeys("Strings.resx"), ResxKeys("Strings.de.resx"));
```

- [ ] **Step 2: Run** → FAIL.

- [ ] **Step 3: Strings**

Neu (en / de): `Mic` Mic/Mikro, `Level` Levels/Pegel, `Video` Video/Video, `WindowShort` Window/Fenster. „Ton“ nutzt vorhandenes `Sound`. Entfernen: `Codecs`, `StatusSystem`, `StatusMic`. `RecordingText.Area` implementieren (`PrimaryScreen`/`SecondaryScreen` → gleichnamige Strings).

- [ ] **Step 4: Stile in `App.xaml`**

`ToggleCell` (`TargetType="ToggleButton"`): wie `Cell`, `Background` transparent; `IsChecked` → Hintergrund `SurfaceBrush` + 3 px Strich unten in `InkBrush`. Die Leisten-Knöpfe nutzen `Cell` mit transparentem Hintergrund.

- [ ] **Step 5: `MainWindow.xaml`**

Eine Zeile: Bereich ▾, Ton, Mikro, Pegel ▾, Video ▾ │ Bild, Pause, Öffnen, Einstellungen │ Aufnehmen. ▾ hinter dem Label. Zellen 66×52 (Einstellungen 86), Glyph 18, Label 11. Glyphen: Bereich `E7A8`, Ton `E767`, Mikro `E720`, Pegel `E9E9`, Video `E714`, Bild `E722`, Pause `E769`, Öffnen `E838`, Einstellungen `E713`. Aufnehmen: `RecordCell`, feste Breite 140, Höhe 52, Glyph und Text nebeneinander, dahinter `RecordHotkey`.
`MixerPopup.PlacementTarget` = `LevelButton`.
Infozeile: `Width` an `ActualWidth` der Knopfzeile gebunden (darf die Fensterbreite nie bestimmen), Texte mit `TextTrimming="CharacterEllipsis"` und vollem Text als Tooltip: `StateValue`, `AreaValue`, `VideoValue`, 11 px, `SurfaceLowBrush`.

- [ ] **Step 6: Code-Behind**

- Hotkeys: `PauseHotkey`, `AreaHotkey`, `ScreenshotHotkey` sind keine TextBlocks mehr, sondern `string`-Felder mit denselben Namen (Area-Menü `InputGestureText` und Mini-Leisten-Tooltips lesen sie). Nach `RegisterHotkeys` Tooltips per `WithHotkey(label, hotkey)` setzen.
- `SoundToggle`/`MicToggle` Click: `settings.SystemAudio`/`Microphone` setzen → `Mixer.SetSources` → `UpdateIdleMeter` + `RefreshReadout`.
- `AudioMixer.SetSources` setzt nur die beiden `IsChecked` (löst kein `Click` aus, also keine Schleife).
- `RefreshReadout`: setzt Toggles, `AreaValue`, `VideoValue` (`fps · encoder`); `SetSource` entfällt. Auch bei `frame.LocationChanged`/`SizeChanged` und in `SetArea` aufrufen.
- `SetRecordingUi`: `AreaButton`, `VideoButton` (bisher `CodecsButton`), `SettingsButton`, `SoundToggle`, `MicToggle` aus während Aufnahme. Toggles aus, weil Quellen beim Start fest sind (wie die Mixer-Häkchen).
- `UpdatePauseUi` wie heute (Glyph/Label), Tooltip mit Hotkey nachziehen.

- [ ] **Step 7: Prüfen** `dotnet test --filter "Category!=Integration"` → PASS. App starten: Punkte 1, 3, 4 aus „Review Focus“ durchgehen.

- [ ] **Step 8: Commit** `feat: bar layout for the main window`

---

### Task 4: Screenshots und README

**Files:**
- Modify: `tools/shoot.ps1`, `docs/screenshots/*`, `README.md` (nur Sätze, die alte Knöpfe nennen: „Codecs“, „Sound“)

**Interfaces:**
- Consumes: AutomationIds aus Task 3.

- [ ] **Step 1: `shoot.ps1`** Knöpfe per `AutomationElement.AutomationIdProperty` (`SettingsButton`, `LevelButton`, `RecordButton`) statt `$btn[n]`. `Get-Process … | Stop-Process` durch Abbruch mit Meldung ersetzen, wenn vor dem Start schon ein Screenrecorder läuft; danach nur `$script:proc` beenden.
- [ ] **Step 2: Aufnahme-Bild** Region 320×240 bei 40,40 (Hauptfenster bleibt frei), `OutputFolder` = temporärer Ordner, `RecordButton` drücken, 3 s, `main-window-recording$suffix.png`, stoppen, Ordner löschen.
- [ ] **Step 3: Run** `dotnet build; ./tools/shoot.ps1` → PNGs neu, Settings unverändert wiederhergestellt. Bilder ansehen: beide Themes, nichts abgeschnitten. Für de einmal mit `Language='de'` in einen Scratch-Ordner (`-Out`).
- [ ] **Step 4: Commit** `docs: new screenshots`
