# Playlist Manager

A console-based music playlist manager in C# built around a custom **circular doubly linked list**. Songs are loaded from a CSV file and can be played back, shuffled, searched, and managed through an interactive menu.

## Features

- **Playback mode** — simulated real-time playback with a live progress bar, play/pause, skip forward/back, and restart, all rendered in-place in the console without flicker
- **Shuffle** — Fisher-Yates shuffle that rewires the linked list in place
- **Search** — case-insensitive search across title, artist, album, and genre simultaneously
- **Add / delete songs** — add songs locally at runtime (CSV unchanged), delete by index or by title with disambiguation if duplicates exist
- **Reset** — restore the playlist to its original CSV state at any time
- **CSV loading** — loads a song catalog from a CSV file at startup, with parsing logic to handle malformed duration formats

## Data Structure

The playlist is implemented as a **circular doubly linked list** built from scratch, without using any built-in collection types for the list itself. Each `SongNode` holds a reference to both its `Next` and `Prev` nodes, wrapping around at both ends. This makes forward and backward navigation during playback O(1), and allows the playlist to loop continuously without special-casing the end.

Playback state (current node, elapsed time) is tracked directly on the `Playlist` object, keeping the list structure and playback logic cleanly separated.

## Playback Controls

| Key | Action |
|---|---|
| `Space` | Play / Pause |
| `N` or `→` | Next song |
| `P` or `←` | Previous song |
| `R` | Restart current song |
| `Q` or `Esc` | Return to menu |

## CSV Format

Songs are loaded from `songs_dataset.csv` in the same directory as the executable. Expected columns:

```
id,title,artist,album,duration,genre
1,Bohemian Rhapsody,Queen,A Night at the Opera,05:55,Rock
2,Blinding Lights,The Weeknd,After Hours,03:20,Pop
```

Duration should be in `mm:ss` format. The loader handles some malformed formats (e.g. trailing `:00` seconds fields) automatically.

## How to Run

```bash
dotnet run
```

Place `songs_dataset.csv` in the project output directory before running. Songs added at runtime are held in memory only and are not written back to the CSV.
