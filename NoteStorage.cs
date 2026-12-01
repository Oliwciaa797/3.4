using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace notatnik;

public static class NoteStorage
{
    private static string? _resolvedPath;

    public static string FilePath
    {
        get
        {
            if (_resolvedPath != null)
            {
                return _resolvedPath;
            }

            string projectDir = ResolveProjectDirectory();
            _resolvedPath = Path.Combine(projectDir, "notatki.md");
            return _resolvedPath;
        }
    }

    private static string ResolveProjectDirectory()
    {
        // 1. Sprawdź bieżący katalog
        if (Directory.GetFiles(Directory.GetCurrentDirectory(), "*.csproj").Length > 0)
        {
            return Directory.GetCurrentDirectory();
        }

        // 2. Przeszukaj w górę od AppContext.BaseDirectory
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (dir.GetFiles("*.csproj").Length > 0)
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }

        // 3. Sprawdź, czy notatki.md już istnieje w bieżącym katalogu
        if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), "notatki.md")))
        {
            return Directory.GetCurrentDirectory();
        }

        return AppContext.BaseDirectory;
    }

    public static List<Note> LoadNotes()
    {
        var notes = new List<Note>();
        string path = FilePath;

        try
        {
            if (!File.Exists(path))
            {
                return notes;
            }

            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            Note? currentNote = null;
            var contentLines = new List<string>();

            // Wzorzec nagłówka: ## YYYY-MM-dd HH:mm — Tytuł
            var headerRegex = new Regex(@"^##\s+(\d{4}-\d{2}-\d{2}\s+\d{2}:\d{2})\s+[—–-]\s*(.*)$");

            void FlushCurrentNote()
            {
                if (currentNote != null)
                {
                    currentNote.Content = string.Join(Environment.NewLine, contentLines).Trim();
                    notes.Add(currentNote);
                    currentNote = null;
                    contentLines.Clear();
                }
            }

            foreach (var line in lines)
            {
                var match = headerRegex.Match(line);
                if (match.Success)
                {
                    FlushCurrentNote();

                    string dateStr = match.Groups[1].Value;
                    string title = match.Groups[2].Value.Trim();

                    DateTime dt = DateTime.Now;
                    if (DateTime.TryParseExact(dateStr, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDt))
                    {
                        dt = parsedDt;
                    }

                    currentNote = new Note
                    {
                        Title = title,
                        UpdatedAt = dt
                    };
                }
                else
                {
                    if (currentNote != null)
                    {
                        contentLines.Add(line);
                    }
                }
            }

            FlushCurrentNote();

            // Najnowsze notatki na górze
            return notes.OrderByDescending(n => n.UpdatedAt).ToList();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Błąd podczas odczytu pliku notatki.md: {ex.Message}");
            return notes;
        }
    }

    public static void SaveNotes(IEnumerable<Note> notes)
    {
        // Najnowsza notatka na górze pliku
        var orderedNotes = notes.OrderByDescending(n => n.UpdatedAt).ToList();
        var sb = new StringBuilder();

        for (int i = 0; i < orderedNotes.Count; i++)
        {
            var note = orderedNotes[i];
            string title = string.IsNullOrWhiteSpace(note.Title) ? "Bez tytułu" : note.Title.Trim();
            sb.AppendLine($"## {note.UpdatedAt:yyyy-MM-dd HH:mm} — {title}");

            if (!string.IsNullOrWhiteSpace(note.Content))
            {
                string normalizedContent = note.Content.Trim()
                    .Replace("\r\n", "\n")
                    .Replace("\r", "\n")
                    .Replace("\n", Environment.NewLine);
                sb.AppendLine(normalizedContent);
            }

            if (i < orderedNotes.Count - 1)
            {
                sb.AppendLine(); // Między wpisami pusta linia
            }
        }

        string path = FilePath;
        string? directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        git add .
git commit -m "wlasna reka: obsluga bledu zapisu"
    }
}
