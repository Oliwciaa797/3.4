using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace notatnik;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<Note> _notes = new();
    private Note? _selectedNote;

    public MainWindow()
    {
        InitializeComponent();

        NotesListBox.ItemsSource = _notes;

        LoadSavedNotes();
    }

    private void LoadSavedNotes()
    {
        _notes.Clear();
        var loaded = NoteStorage.LoadNotes();
        foreach (var note in loaded)
        {
            _notes.Add(note);
        }

        if (_notes.Count > 0)
        {
            NotesListBox.SelectedIndex = 0;
            StatusTextBlock.Text = $"Wczytano {_notes.Count} notatek z pliku: {NoteStorage.FilePath}";
        }
        else
        {
            StatusTextBlock.Text = $"Plik zapisu: {NoteStorage.FilePath} (brak notatek)";
        }
    }

    private void NotesListBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (NotesListBox.SelectedItem is Note note)
        {
            _selectedNote = note;
            TitleTextBox.Text = note.Title;
            ContentTextBox.Text = note.Content;
            StatusTextBlock.Text = $"Wybrano notatkę: {note.DisplayTitle}";
        }
    }

    private void SaveButton_Click(object? sender, RoutedEventArgs e)
    {
        string title = TitleTextBox.Text?.Trim() ?? string.Empty;
        string content = ContentTextBox.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(title) && string.IsNullOrWhiteSpace(content))
        {
            StatusTextBlock.Text = "⚠️ Nie można zapisać pustej notatki. Wprowadź tytuł lub treść.";
            return;
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            title = "Bez tytułu";
        }

        if (_selectedNote != null && _notes.Contains(_selectedNote))
        {
            _selectedNote.Title = title;
            _selectedNote.Content = content;
            _selectedNote.UpdatedAt = DateTime.Now;

            // Przenosimy na początek listy (najnowsza notatka na górze)
            _notes.Remove(_selectedNote);
            _notes.Insert(0, _selectedNote);
            NotesListBox.SelectedItem = _selectedNote;

            StatusTextBlock.Text = $"Zaktualizowano: \"{title}\" ({DateTime.Now:yyyy-MM-dd HH:mm})";
        }
        else
        {
            var newNote = new Note
            {
                Title = title,
                Content = content,
                UpdatedAt = DateTime.Now
            };

            // Wstawiamy na początek (najnowsza notatka na górze)
            _notes.Insert(0, newNote);
            _selectedNote = newNote;
            NotesListBox.SelectedItem = newNote;

            StatusTextBlock.Text = $"Zapisano: \"{title}\" ({DateTime.Now:yyyy-MM-dd HH:mm})";
        }

        try
        {
            NoteStorage.SaveNotes(_notes);
            StatusTextBlock.Text += $" -> {Path.GetFileName(NoteStorage.FilePath)}";
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = $"Błąd zapisu do pliku: {ex.Message}";
        }
    }

    private void NewNoteButton_Click(object? sender, RoutedEventArgs e)
    {
        _selectedNote = null;
        NotesListBox.SelectedItem = null;
        TitleTextBox.Text = string.Empty;
        ContentTextBox.Text = string.Empty;
        TitleTextBox.Focus();
        StatusTextBlock.Text = "Tworzenie nowej notatki. Wpisz tytuł i treść, a następnie kliknij Zapisz.";
    }

    private void DeleteNoteButton_Click(object? sender, RoutedEventArgs e)
    {
        if (_selectedNote != null && _notes.Contains(_selectedNote))
        {
            string deletedTitle = _selectedNote.DisplayTitle;
            _notes.Remove(_selectedNote);
            _selectedNote = null;
            NotesListBox.SelectedItem = null;
            TitleTextBox.Text = string.Empty;
            ContentTextBox.Text = string.Empty;

            try
            {
                NoteStorage.SaveNotes(_notes);
                StatusTextBlock.Text = $"Usunięto notatkę \"{deletedTitle}\" i zaktualizowano plik.";
            }
            catch (Exception ex)
            {
                StatusTextBlock.Text = $"Błąd zapisu po usunięciu: {ex.Message}";
            }
        }
        else
        {
            StatusTextBlock.Text = "Wybierz notatkę z listy, którą chcesz usunąć.";
        }
    }

    private void OpenFolderButton_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            string? dir = Path.GetDirectoryName(NoteStorage.FilePath);
            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = dir,
                    UseShellExecute = true
                });
            }
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = $"Nie udało się otworzyć folderu: {ex.Message}";
        }
    }
}
