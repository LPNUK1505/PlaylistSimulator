using System.Runtime.CompilerServices;
using System.Diagnostics;
using System.Threading;
using System.Globalization;

public class Program
{
    public static void Main()
    {
        string csvPath = "songs_dataset.csv";
        var catalog = new SongCatalog(CsvSongLoader.LoadSongs(csvPath));

        var playlist = new Playlist();
        playlist.LoadFromCatalog(catalog);

        while (true)
        {
            Console.Clear();
            Console.WriteLine("=== Music Playlist Manager ===");
            Console.WriteLine($"Songs in playlist: {playlist.Count}");
            Console.WriteLine();
            Console.WriteLine("1) Display playlist");
            Console.WriteLine("2) Playback mode");
            Console.WriteLine("3) Add song");
            Console.WriteLine("4) Delete song (by index)");
            Console.WriteLine("5) Delete song (by title; choose if duplicates)");
            Console.WriteLine("6) Shuffle playlist");
            Console.WriteLine("7) Search playlist");
            Console.WriteLine("8) Reset playlist to CSV base");
            Console.WriteLine("0) Exit");
            Console.WriteLine();

            int choice = ReadInt("Option: ", 0, 8);

            switch (choice)
            {
                case 1:
                    DisplayPlaylist(playlist);
                    break;

                case 2:
                    PlaybackMode.Run(playlist);
                    Console.CursorVisible = true;
                    break;

                case 3:
                    AddSongLocal(playlist, catalog);
                    break;

                case 4:
                    DeleteByIndex(playlist);
                    break;

                case 5:
                    DeleteByTitle(playlist);
                    break;

                case 6:
                    if (playlist.Count <= 1) Pause("Not enough songs to shuffle.");
                    else { playlist.Shuffle(); Pause("Shuffled."); }
                    break;

                case 7:
                    SearchSongs(playlist);
                    break;


                case 8:
                    playlist.LoadFromCatalog(catalog);
                    Pause("Reset to CSV base.");
                    break;

                case 0:
                    Console.CursorVisible = true;
                    return;
            }
        }
    }

    private static void DisplayPlaylist(Playlist playlist)
    {
        Console.Clear();

        if (playlist.Count == 0) { Pause("Playlist is empty."); return; }

        int i = 0;
        foreach (var node in playlist.EnumerateFromHead())
        {
            string mark = (playlist.CurrentNode != null && ReferenceEquals(node, playlist.CurrentNode)) ? " [CURRENT]" : "";
            Console.WriteLine($"[{i}] {node.Data}{mark}");
            i++;
        }

        Pause("Press Enter to return...");
    }

    private static void AddSongLocal(Playlist playlist, SongCatalog catalog)
    {
        Console.Clear();
        Console.WriteLine("=== Add Song (Local Only; CSV unchanged) ===");

        int id = catalog.MaxId + 1;

        string title = ReadNonEmpty("Title: ");
        string artist = ReadNonEmpty("Artist: ");
        string album = ReadNonEmpty("Album: ");
        string genre = ReadNonEmpty("Genre: ");
        TimeSpan duration = ReadDuration("Duration (mm:ss): ");

        playlist.AddLast(new Song(id, title, artist, album, duration, genre));
        Pause("Added.");
    }

    private static void DeleteByIndex(Playlist playlist)
    {
        Console.Clear();
        if (playlist.Count == 0) { Pause("Playlist is empty."); return; }

        int idx = ReadInt($"Index (0..{playlist.Count - 1}): ", 0, playlist.Count - 1);
        playlist.RemoveAt(idx);
        Pause("Deleted.");
    }

    private static void DeleteByTitle(Playlist playlist)
    {
        Console.Clear();
        if (playlist.Count == 0) { Pause("Playlist is empty."); return; }

        string title = ReadNonEmpty("Title to delete: ");
        var matches = playlist.FindTitleWithIndices(title);

        if (matches.Count == 0) { Pause("No matches found."); return; }

        if (matches.Count == 1)
        {
            playlist.RemoveNode(matches[0].Node);
            Pause("Deleted.");
            return;
        }

        Console.WriteLine();
        Console.WriteLine("Duplicates found — choose one:");
        for (int i = 0; i < matches.Count; i++)
            Console.WriteLine($"{i + 1}) [Index {matches[i].Index}] {matches[i].Node.Data}");

        int pick = ReadInt("Pick (1..N): ", 1, matches.Count);
        playlist.RemoveNode(matches[pick - 1].Node);
        Pause("Deleted.");
    }

    private static void SearchSongs(Playlist playlist)
    {
        Console.Clear();
        if (playlist.Count == 0) { Pause("Playlist is empty."); return; }

        string q = ReadNonEmpty("Search query (title/artist/album/genre): ");
        var results = playlist.Search(q);

        Console.WriteLine();
        if (results.Count == 0)
        {
            Pause("No matches found.");
            return;
        }

        Console.WriteLine($"Matches ({results.Count}):");
        for (int i = 0; i < results.Count; i++)
        {
            Console.WriteLine($"{i + 1}) [Index {results[i].Index}] {results[i].Node.Data}");
        }

        Pause("Press Enter to return...");
    }

    //input helpers

    private static void Pause(string msg)
    {
        Console.WriteLine();
        Console.WriteLine(msg);
        Console.ReadLine();
    }

    private static int ReadInt(string prompt, int min, int max)
    {
        while (true)
        {
            Console.Write(prompt);
            if (int.TryParse(Console.ReadLine(), out int v) && v >= min && v <= max) return v;
            Console.WriteLine($"Enter a number between {min} and {max}.");
        }
    }

    private static string ReadNonEmpty(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? s = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(s)) return s.Trim();
            Console.WriteLine("Input cannot be empty.");
        }
    }

    private static TimeSpan ReadDuration(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            var s = (Console.ReadLine() ?? "").Trim();
            var parts = s.Split(':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            if (parts.Length == 2 &&
                int.TryParse(parts[0], out int mm) &&
                int.TryParse(parts[1], out int ss) &&
                ss >= 0 && ss < 60 && mm >= 0)
            {
                return new TimeSpan(0, 0, mm, ss);
            }

            Console.WriteLine("Enter duration as mm:ss (e.g., 03:45).");
        }
    }

}
public sealed class Song
{
    public int Id { get; }
    public string Title { get; }
    public string Artist { get; }
    public string Album { get; }
    public TimeSpan Duration { get; }
    public string Genre { get; }

    public Song(int id, string title, string artist, string album, TimeSpan duration, string genre)
    {
        Id = id;
        Title = title ?? throw new ArgumentNullException(nameof(title));
        Artist = artist ?? throw new ArgumentNullException(nameof(artist));
        Album = album ?? throw new ArgumentNullException(nameof(album));
        Duration = duration;
        Genre = genre ?? throw new ArgumentNullException(nameof(genre));
    }

    public override string ToString()
        => $"{Title} — {Artist} [{Album}] ({Duration:hh\\:mm\\:ss}) {Genre}";
}

public sealed class SongNode
{
    public Song Data { get; }

    public SongNode Prev { get; set; } = null!;
    public SongNode Next { get; set; } = null!;

    public SongNode(Song data)
    {
        Data = data ?? throw new ArgumentNullException(nameof(data));
    }
}

public sealed class SongCatalog
{
    private readonly List<Song> songs;

    public SongCatalog(IEnumerable<Song> songsFromCsv)
    {
        songs = songsFromCsv?.ToList() ?? throw new ArgumentNullException(nameof(songsFromCsv));
    }

    public IReadOnlyList<Song> Songs => songs;
    public int MaxId => songs.Count == 0 ? 0 : songs.Max(s => s.Id);
}

public sealed class Playlist
{
    private SongNode? head;
    private SongNode? current;
    private TimeSpan elapsedInCurrent = TimeSpan.Zero;

    private int count = 0;

    public int Count => count;
    public SongNode? CurrentNode => current;
    public TimeSpan ElapsedInCurrent => elapsedInCurrent;

    //adding nodes
    public void AddLast(Song song)
    {
        if (song is null) throw new ArgumentNullException(nameof(song));

        var newNode = new SongNode(song);

        //if list is emtpy
        if (head is null)
        {
            newNode.Next = newNode;
            newNode.Prev = newNode;

            head = newNode;
            current = newNode;
            elapsedInCurrent = TimeSpan.Zero;

            count = 1;
            return;
        }
        //if list is not empty
        SongNode tail = head.Prev;

        newNode.Prev = tail;
        newNode.Next = head;

        tail.Next = newNode;
        head.Prev = newNode;

        count++;
    }

    public void AddFirst(Song song)
    {
        if (song is null) throw new ArgumentNullException(nameof(song));

        var newNode = new SongNode(song);

        //empty list again
        if (head is null)
        {
            newNode.Next = newNode;
            newNode.Prev = newNode;

            head = newNode;
            current = newNode;
            elapsedInCurrent = TimeSpan.Zero;

            count = 1;
            return;
        }

        //not empty again

        SongNode tail = head.Prev;

        newNode.Prev = tail;
        newNode.Next = head;

        tail.Next = newNode;
        head.Prev = newNode;

        head = newNode;

        count++;

    }

    //deleting nodes
    //helper function to grab node
    private SongNode GetNodeAt(int index)
    {
        SongNode node = head!;
        for (int i = 0; i < index; i++)
            node = node.Next;

        return node;
    }
    
    //helper function to remove node from double link
    private static void Unlink(SongNode node)
    {
        SongNode left = node.Prev;
        SongNode right = node.Next;

        left.Next = right;
        right.Prev = left;
    }

    public void RemoveNode(SongNode node)
    {
        if (node is null) throw new ArgumentNullException(nameof(node));
        if (head is null) throw new InvalidOperationException("Playlist is empty");

        if (count == 1)
        {
            head = null;
            current = null;
            elapsedInCurrent = TimeSpan.Zero;
            count = 0;
            return;
        }

        //use referenceequals here to make clear that objects not values are being checked
        if (ReferenceEquals(node, head))
        {
            head = head.Next;
        }

        if (current is not null && ReferenceEquals(node, current))
        {
            current = node.Next;
            elapsedInCurrent = TimeSpan.Zero;
        }

        Unlink(node);
        count --;
    }

    public void RemoveAt(int index)
    {
        if (head is null) throw new InvalidOperationException("Playlist is empty");
        if (index < 0 || index >= count) throw new ArgumentOutOfRangeException(nameof(index));

        SongNode node = GetNodeAt(index);
        RemoveNode(node);
    }

    //function to find nodes by title and handle duplicate titles, if song is added also called e.g. blinding lights it will return all songs called blinding lights to user
    public List<SongNode> FindNodesByTitle(string title)
    {
        if (title is null) throw new ArgumentNullException(nameof(title));

        var matches = new List<SongNode>();
        if (head is null) return matches;

        SongNode node = head;
        for (int i = 0; i < count; i++)
        {
            if (string.Equals(node.Data.Title, title, StringComparison.OrdinalIgnoreCase))
                matches.Add(node);

            node = node.Next;
        }

        return matches;
    }

    //two functions to loads songs from csv catalog into list. design choice to have this be base and have any changes stored in memory
    public void Clear()
    {
        head = null;
        current = null;
        elapsedInCurrent = TimeSpan.Zero;
        count = 0;
    }

    public void LoadFromCatalog(SongCatalog catalog)
    {
        if (catalog is null) throw new ArgumentNullException(nameof(catalog));

        Clear();
        foreach (var song in catalog.Songs)
        {
            AddLast(song);
        }
    }

    //list traversal functions

    public IEnumerable<SongNode> EnumerateFromHead()
    {
        if (head is null) yield break;

        SongNode node = head;
        for (int i = 0; i < count; i++)
        {
            yield return node;
            node = node.Next;
        }
    }

    public IEnumerable<SongNode> EnumerateFromCurrent()
    {
        if (current is null) yield break;

        SongNode node = current;
        for (int i = 0; i < count; i++)
        {
            yield return node;
            node = node.Next;
        }

    }

    //provides 0 index for list, useful for playlist position without traversing full list. if not in list returns -1
    public int IndexOfNode(SongNode node)
    {
        if (node is null) throw new ArgumentNullException(nameof(node));
        if (head is null) return -1;

        SongNode cur = head;
        for (int i = 0; i < count; i++)
        {
            if (ReferenceEquals(cur, node))
            {
                return i;
            }

            cur = cur.Next;
        }
        return -1;
    }

    public List<(int Index, SongNode Node)> FindTitleWithIndices(string title)
    {
        if (title is null) throw new ArgumentNullException(nameof(title));

        var results = new List<(int, SongNode)>();
        if (head is null) return results;

        SongNode node = head;
        for (int i = 0; i < count; i++)
        {
            if (string.Equals(node.Data.Title, title, StringComparison.OrdinalIgnoreCase))
                results.Add((i, node));

            node = node.Next;
        }

        return results;
    }

    //playback helpers

    public bool IsEmpty => count == 0;
    public Song? CurrentSong => current?.Data;

    public void MoveNext()
    {
        if (current is null) throw new InvalidOperationException("Playlist is empty.");
        current = current.Next;
        elapsedInCurrent = TimeSpan.Zero;
    }

    public void MovePrev()
    {
        if (current is null) throw new InvalidOperationException("Playlist is empty.");
        current = current.Prev;
        elapsedInCurrent = TimeSpan.Zero;
    }

    public void SetElapsed(TimeSpan elapsed)
    {
        if (current is null) throw new InvalidOperationException("Playlist is empty.");

        if (elapsed < TimeSpan.Zero) elapsed = TimeSpan.Zero;
        if (elapsed > current.Data.Duration) elapsed = current.Data.Duration;

        elapsedInCurrent = elapsed;
    }

    public void AddElapsed(TimeSpan delta)
    {
        if (current is null) throw new InvalidOperationException("Playlist is empty.");
        if (delta < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(delta));

        elapsedInCurrent += delta;
        if (elapsedInCurrent > current.Data.Duration)
            elapsedInCurrent = current.Data.Duration;
    }

    public bool IsCurrentFinished()
    {
        if (current is null) throw new InvalidOperationException("Playlist is empty.");
        return elapsedInCurrent >= current.Data.Duration;
    }

    public void Shuffle()
    {
        if (head is null || count <= 1) return;

        var nodes = new List<SongNode>(count);
        foreach (var n in EnumerateFromHead())
            nodes.Add(n);

        var rng = new Random();
        for (int i = nodes.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (nodes[i], nodes[j]) = (nodes[j], nodes[i]);
        }

        for (int i = 0; i < nodes.Count; i++)
        {
            var prev = nodes[(i - 1 + nodes.Count) % nodes.Count];
            var next = nodes[(i + 1) % nodes.Count];
            nodes[i].Prev = prev;
            nodes[i].Next = next;
        }

        head = nodes[0];
    }

    public List<(int Index, SongNode Node)> Search(string query)
    {
        if (query is null) throw new ArgumentNullException(nameof(query));

        query = query.Trim();
        var results = new List<(int, SongNode)>();

        if (query.Length == 0 || head is null) return results;

        SongNode node = head;
        for (int i = 0; i < count; i++)
        {
            if (node.Data.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                node.Data.Artist.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                node.Data.Album.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                node.Data.Genre.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                results.Add((i, node));
            }

            node = node.Next;
        }

        return results;
    }

}

public static class PlaybackMode
{
    private const int LineNowPlaying = 0;
    private const int LineProgress = 1;
    private const int LineStatus = 2;

    //helper functions for drawing playback
    //console.writeline cannot cleanly handle writing on the same line, problem addressed in portfolio
    private static void WriteAt(int line, string text)
    {
        int width = Console.BufferWidth;
        if (text.Length > width - 1) text = text[..(width - 1)];

        Console.SetCursorPosition(0, line);
        Console.Write(text.PadRight(width - 1));
    }

    private static string BuildProgressBar(TimeSpan elapsed, TimeSpan duration, int barWidth)
    {
        if (duration <= TimeSpan.Zero) return "[" + new string('-', barWidth) + "]";

        double ratio = elapsed.TotalSeconds / duration.TotalSeconds;
        if (ratio < 0) ratio = 0;
        if (ratio > 1) ratio = 1;

        int filled = (int)Math.Round(ratio * barWidth);
        if (filled < 0) filled = 0;
        if (filled > barWidth) filled = barWidth;

        return "[" + new string('#', filled) + new string('-', barWidth - filled) + "]";
    }
    
    private static void DrawPlaybackControls()
    {
        Console.SetCursorPosition(0, 4);
        Console.WriteLine("Playback controls:");
        Console.WriteLine(" Space = Play/Pause");
        Console.WriteLine(" N / RightArrow = Next");
        Console.WriteLine(" P / LeftArrow  = Previous");
        Console.WriteLine(" R = Restart song");
        Console.WriteLine(" Q / Esc = Return to menu");

    }

    private static void Render(Playlist playlist, bool isPlaying)
    {
        var song = playlist.CurrentSong!;
        TimeSpan elapsed = playlist.ElapsedInCurrent;
        TimeSpan duration = song.Duration;

        WriteAt(LineNowPlaying, $"Now playing: {song.Title} - {song.Artist} [{song.Album}]");

        string bar = BuildProgressBar(elapsed, duration, barWidth: 40);
        WriteAt(LineProgress, $"{bar} {elapsed:mm\\:ss}/{duration:mm\\:ss}");

        string status = isPlaying ? "Playing" : "Paused";
        WriteAt(LineStatus, $"Status: {status}   (Genre: {song.Genre})");
    }
    public static void Run(Playlist playlist)
    {
        if (playlist is null) throw new ArgumentNullException(nameof(playlist));

        Console.Clear();
        Console.CursorVisible = false;

        if (playlist.IsEmpty)
        {
            WriteAt(LineNowPlaying, "Playlist is empty. Press any key to return.");
            Console.ReadKey(true);
            Console.CursorVisible = true;
            return;
        }

        bool isPlaying = true;

        var stopwatch = Stopwatch.StartNew();
        TimeSpan last = stopwatch.Elapsed;

        DrawPlaybackControls();

        while (true)
        {
            TimeSpan now = stopwatch.Elapsed;
            TimeSpan timeChange = now - last;
            last = now;

            if (isPlaying)
            {
                playlist.AddElapsed(timeChange);

                if (playlist.IsCurrentFinished())
                {
                    playlist.MoveNext();
                }
            }

            Render(playlist, isPlaying);

            while (Console.KeyAvailable)
            {
                var key = Console.ReadKey(true);

                switch (key.Key)
                {
                    case ConsoleKey.Spacebar:
                        isPlaying = !isPlaying;   // pause/resume
                        break;

                    case ConsoleKey.N:
                    case ConsoleKey.RightArrow:
                        playlist.MoveNext();
                        break;

                    case ConsoleKey.P:
                    case ConsoleKey.LeftArrow:
                        playlist.MovePrev();
                        break;

                    case ConsoleKey.R:
                        playlist.SetElapsed(TimeSpan.Zero); // restart
                        break;

                    case ConsoleKey.Q:
                    case ConsoleKey.Escape:
                        Console.CursorVisible = true;
                        return;
                }
            }

            //had issue with flicker in console, this resolves
            Thread.Sleep(50);
        }
    }
}

public static class CsvSongLoader
{
    public static List<Song> LoadSongs(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("CSV path is null/empty.", nameof(filePath));

        if (!File.Exists(filePath))
            throw new FileNotFoundException("CSV file not found.", filePath);

        string[] lines = File.ReadAllLines(filePath);

        if (lines.Length <= 1)
            return new List<Song>();

        var songs = new List<Song>();

        for (int i = 1; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (line.Length == 0) continue;

            string[] parts = line.Split(',');

            if (parts.Length < 6)
                throw new FormatException($"Invalid CSV format on line {i + 1}: {line}");

            int id = int.Parse(parts[0].Trim(), CultureInfo.InvariantCulture);
            string title = parts[1].Trim();
            string artist = parts[2].Trim();
            string album = parts[3].Trim();
            TimeSpan duration = ParseDuration(parts[4].Trim());
            string genre = parts[5].Trim();

            songs.Add(new Song(id, title, artist, album, duration, genre));
        }

        return songs;
    }

    private static TimeSpan ParseDuration(string raw)
    {
        //weird "AM" in csv, this trims it
        raw = raw.Replace("AM", "", StringComparison.OrdinalIgnoreCase).Trim();

        // csv is structured weirdly, this trims the track length to ignore the :00 at the end of all times. beforehand it read all songs as like 3 hours long. turns it into mmss
        var parts = raw.Split(':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (parts.Length == 3)
        {
            if (parts[2] == "00")
            {
                int minutes = int.Parse(parts[0], CultureInfo.InvariantCulture);
                int seconds = int.Parse(parts[1], CultureInfo.InvariantCulture);
                return new TimeSpan(0, 0, minutes, seconds);
            }

            //fallback if doesnt work, treats it as hhmmss
            int hours = int.Parse(parts[0], CultureInfo.InvariantCulture);
            int minutes2 = int.Parse(parts[1], CultureInfo.InvariantCulture);
            int seconds2 = int.Parse(parts[2], CultureInfo.InvariantCulture);
            return new TimeSpan(hours, minutes2, seconds2);
        }

        if (parts.Length == 2)
        {
            int minutes = int.Parse(parts[0], CultureInfo.InvariantCulture);
            int seconds = int.Parse(parts[1], CultureInfo.InvariantCulture);
            return new TimeSpan(0, 0, minutes, seconds);
        }

        throw new FormatException($"Invalid duration value: '{raw}'");
    }

}
