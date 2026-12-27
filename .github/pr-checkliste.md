# Selbstprüfung vor dem Pull Request

Vor dem Öffnen eines PRs den eigenen Diff (`git diff origin/main...HEAD`) mit dieser Liste durchgehen
und Funde sofort beheben. Die Punkte stammen aus Befunden, die in Vibe-Reviews immer wieder vorkamen.

1. **Akzeptanzkriterien:** Jedes Kriterium des Issues ist umgesetzt oder steht im PR als offen, mit Grund.
2. **Parallele Aktionen in der App:** Was passiert bei Doppelklick, schnellem Listenwechsel oder wenn ein älterer
   Ladevorgang nach einem neueren endet? Nach jedem `await` prüfen, ob Auswahl und Liste noch dieselben sind.
3. **Parallele Zugriffe auf dem Server:** Wird erst geprüft und dann geschrieben, müssen Sperre, Transaktion oder
   Constraint beides zusammenhalten. Sperren überall in derselben Reihenfolge nehmen.
4. **Fehlerpfade:** Schlägt Speichern, Laden oder Netz fehl, zeigt die Oberfläche den echten Stand und eine Meldung.
   Kein `_ = ...Async()` und kein `async void` ohne Fehlerbehandlung. Teilschritte hinterlassen keine halben Daten.
5. **Eingaben von außen:** `null`, leere und fehlende Werte, `Guid.Empty`, Grenzwerte und unbekannte Felder
   ergeben 400 oder eine Ablehnung, nie 500 und nie stilles Verwerfen.
6. **Gleiche Regel an allen Wegen:** REST, Sync und App behandeln dasselbe Feld gleich. Fremde IDs werden überall geprüft.
7. **Datenbank:** Keine Abfrage in einer Schleife und keine ganze Tabelle laden, wenn ein Filter reicht.
8. **Tests:** Neue Logik hat Tests, auch für Fehlerpfade und für Punkt 2 und 3, wo es sich zuverlässig prüfen lässt.
9. **Doku und Verträge:** Kommentare, OpenAPI, `docs/` und Aufzählungen von Fehlergründen passen zum Code.
10. **Umfang:** Nichts im Diff, was nicht zum Issue gehört. Wird der PR deutlich größer als 1.000 neue Zeilen und
    lässt sich sinnvoll teilen, steht im PR ein Vorschlag, wie ähnliche Stories kleiner werden.
