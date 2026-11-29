using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;

using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Notessa.Models;

namespace Notessa.ViewModels;
public partial class NoteTableViewModel : ObservableObject {


    public string NoteListLabel => "Список ваших заметок";
    public string NoteTypeColumn => "Тип";
    public string NoteNameColumn => "Имя заметки";
    public string NoteDateCreateColumn => "Дата создания";
    public string NoteDateChangeColumn => "Дедлайн";
    public string CancelButtonText => "Закрыть";
    public string NoteTypePlaceholder => "Сортировать заметки";

    [ObservableProperty]
    private int? _selectedTypeNote;

    [ObservableProperty]
    private NoteTableModel? _selectedNote;

    [ObservableProperty]
    private string errorLabel = string.Empty;

    [ObservableProperty]
    private ObservableCollection<NoteTableModel>? _notes = new();

    [ObservableProperty]
    private ObservableCollection<string> _errorNotes = new();

    public ObservableCollection<string> NoteTypeList => ["Текстовые", "Голосовые", "Видео", "Графические", "Список дел"];

    public NoteTableViewModel() {
        NotesInitilization();
    }

    partial void OnSelectedTypeNoteChanged(int? value) {

        switch (value) {
            case 0: {
                    Notes?.Clear();
                    LoadTextNotes();
                    break;
                }
            case 1: {
                    Notes?.Clear();
                    LoadVoiceNotes();
                    break;
                }

            case 2: {
                    Notes?.Clear();
                    LoadVideoNotes();
                    break;
                }

            case 3: {
                    Notes?.Clear();
                    LoadPaintNotes();
                    break;
                }

            case 4: {
                    Notes?.Clear();
                    LoadTodoNotes();
                    break;
                }

        }

    }

    // Логика по открытию заметок по нажатию на строчку таблицы (на саму заметку)
    [RelayCommand]
    private void OpenNote(Window mainWindow) {
        var notePath = SelectedNote?.NotePath;

        if (notePath == null) return;


        // Пока что заметки открываются встроенными средствами ОС, по крайней мерей,
        // нужно сделать для TODO заметок отдельную логику открытия через UserControl
        if (!notePath.Contains(".json")) {
            try {
                Process.Start(new ProcessStartInfo {
                    FileName = notePath,
                    UseShellExecute = true
                });
            } catch (Exception ex) {
                // Логирование или уведомление об ошибке
            }
        } else {
            // Логика по открытию ToDo заметки

            if (mainWindow != null &&
                mainWindow.DataContext != null) {
                ((MainWindowViewModel) mainWindow.DataContext).CurrentViewModelContent = new ShowTodoNoteViewModel(notePath);
            }

        }

    }


    // Метод инициализации и переинициализации данных
    [RelayCommand]
    private void NotesInitilization() {

        // Очищаем данные (если они есть) перед заполнением (или повторным)
        Notes?.Clear();

        // Чтобы обновить CheckBox и вернуть Placeholder на него
        SelectedTypeNote = null;

        LoadTextNotes();
        LoadVoiceNotes();
        LoadVideoNotes();
        LoadPaintNotes();
        LoadTodoNotes();

        // Логика по удалению файлом пойманных сломанных заметок
        foreach (var err in ErrorNotes) {
            if (File.Exists(err)) {
                File.Delete(err);
            }
        }

    }

    [RelayCommand]
    private void CancelNoteMethod(Window mainWindow) {
        // Закрытие контрола
        if (mainWindow != null &&
            mainWindow.DataContext != null) {
            ((MainWindowViewModel) mainWindow.DataContext).CurrentViewModelContent = null;
        }
    }

    private void LoadTextNotes() {
        // Получение пути 
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var notesPath = Path.Combine(documents, "Notessa", "Notes");

        // Путь к текстовым заметкам
        var textPath = Path.Combine(notesPath, "TextNotes");

        // Если директории не существуют, то создать их, во избежании ошибок
        if (!Directory.Exists(textPath))
            Directory.CreateDirectory(textPath);

        // ТЕКСТОВЫЕ ЗАМЕТКИ
        string[] txtFiles = Directory.GetFiles(textPath, "*.txt");


        foreach (string txtFile in txtFiles) {

            FileInfo fileInfoTxt = new FileInfo(txtFile);

            if (File.Exists(txtFile.Replace(".txt", ".json"))) {
                try {

                    // Часть с открытием соответсвующего JSON файла и чтения из него метаданных
                    // Замена расширения файла, чтобы подключиться к JSON файлу
                    string jsonString = File.ReadAllText(txtFile.Replace(".txt", ".json"));

                    var itemsList = JsonSerializer.Deserialize<JsonContentData>(jsonString);

                    var deadline = itemsList?.Deadline;

                    var name = itemsList?.NoteName ?? string.Empty;

                    // Формирование изображения для вывода в ячейку таблицы
                    var tempImg = new Bitmap(AssetLoader.Open(new Uri("avares://Notessa/Assets/NoteType/text.ico")));

                    var imageControl = new Image {
                        Source = tempImg,
                        Width = 24,
                        Height = 24
                    };

                    var temp = new NoteTableModel(imageControl, name, fileInfoTxt.CreationTime, deadline, txtFile);
                    Notes?.Add(temp);

                } catch (FileNotFoundException ex) {
                    ErrorLabel = $"Файл не найден: {ex.Message}";

                } catch (InvalidOperationException ex) when (ex.InnerException is JsonException) {
                    // Это именно твоя ошибка JSON
                    ErrorLabel = "Файл содержит повреждённый JSON. Проверьте структуру файла.";

                    // Логика по отлову и удалению поврежденных заметок
                    ErrorNotes.Add(txtFile);
                    ErrorNotes.Add(txtFile.Replace(".txt", ".json"));

                } catch (Exception ex) {
                    ErrorLabel = $"Произошла ошибка при чтении файла: {ex.Message}";

                    // Логика по отлову и удалению поврежденных заметок
                    ErrorNotes.Add(txtFile);
                    ErrorNotes.Add(txtFile.Replace(".txt", ".json"));
                }
            }

        }
    }

    private void LoadVoiceNotes() {
        // Получение пути 
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var notesPath = Path.Combine(documents, "Notessa", "Notes");

        // Путь к голосовым заметкам
        var voicePath = Path.Combine(notesPath, "VoiceNotes");

        // Если директории не существуют, то создать их, во избежании ошибок
        if (!Directory.Exists(voicePath))
            Directory.CreateDirectory(voicePath);

        // ГОЛОСОВЫЕ ЗАМЕТКИ
        string[] voiceFiles = Directory.GetFiles(voicePath, "*.wav");

        foreach (string voiceFile in voiceFiles) {

            FileInfo fileInfo = new FileInfo(voiceFile);

            if (File.Exists(voiceFile.Replace(".wav", ".json"))) {
                try {
                    string jsonString = File.ReadAllText(voiceFile.Replace(".wav", ".json"));

                    var itemsList = JsonSerializer.Deserialize<JsonContentData>(jsonString);

                    var deadline = itemsList?.Deadline;

                    var name = itemsList?.NoteName ?? string.Empty;

                    // Формирование изображения для вывода в ячейку таблицы
                    var tempImg = new Bitmap(AssetLoader.Open(new Uri("avares://Notessa/Assets/NoteType/voice.ico")));

                    var imageControl = new Image {
                        Source = tempImg,
                        Width = 24,
                        Height = 24
                    };

                    var temp = new NoteTableModel(imageControl, name, fileInfo.CreationTime, deadline, voiceFile);
                    Notes.Add(temp);
                } catch (FileNotFoundException ex) {
                    ErrorLabel = $"Файл не найден: {ex.Message}";

                } catch (InvalidOperationException ex) when (ex.InnerException is JsonException) {
                    // Это именно твоя ошибка JSON
                    ErrorLabel = "Файл содержит повреждённый JSON. Проверьте структуру файла.";

                    // Логика по отлову и удалению поврежденных заметок
                    ErrorNotes.Add(voiceFile);
                    ErrorNotes.Add(voiceFile.Replace(".wav", ".json"));

                } catch (Exception ex) {
                    ErrorLabel = $"Произошла ошибка при чтении файла: {ex.Message}";

                    // Логика по отлову и удалению поврежденных заметок
                    ErrorNotes.Add(voiceFile);
                    ErrorNotes.Add(voiceFile.Replace(".wav", ".json"));
                }

            }

        }
    }

    private void LoadVideoNotes() {
        // Получение пути 
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var notesPath = Path.Combine(documents, "Notessa", "Notes");

        // Путь к видеозаметкам
        var videoPath = Path.Combine(notesPath, "VideoNotes");

        // Если директории не существуют, то создать их, во избежании ошибок
        if (!Directory.Exists(videoPath))
            Directory.CreateDirectory(videoPath);

        // ВИДЕОЗАМЕТКИ
        string[] videoFiles = Directory.GetFiles(videoPath, "*.mp4");

        foreach (string videoFile in videoFiles) {

            FileInfo fileInfoVideo = new FileInfo(videoFile);

            if (File.Exists(videoFile.Replace(".mp4", ".json"))) {
                try {
                    string jsonString = File.ReadAllText(videoFile.Replace(".mp4", ".json"));

                    var itemsList = JsonSerializer.Deserialize<JsonContentData>(jsonString);

                    var deadline = itemsList?.Deadline;

                    var name = itemsList?.NoteName ?? string.Empty;

                    // Формирование изображения для вывода в ячейку таблицы
                    var tempImg = new Bitmap(AssetLoader.Open(new Uri("avares://Notessa/Assets/NoteType/video.ico")));

                    var imageControl = new Image {
                        Source = tempImg,
                        Width = 24,
                        Height = 24
                    };

                    var temp = new NoteTableModel(imageControl, name, fileInfoVideo.CreationTime, deadline, videoFile);
                    Notes.Add(temp);
                } catch (FileNotFoundException ex) {
                    ErrorLabel = $"Файл не найден: {ex.Message}";

                } catch (InvalidOperationException ex) when (ex.InnerException is JsonException) {
                    // Это именно твоя ошибка JSON
                    ErrorLabel = "Файл содержит повреждённый JSON. Проверьте структуру файла.";

                    // Логика по отлову и удалению поврежденных заметок
                    ErrorNotes.Add(videoFile);
                    ErrorNotes.Add(videoFile.Replace(".mp4", ".json"));

                } catch (Exception ex) {
                    ErrorLabel = $"Произошла ошибка при чтении файла: {ex.Message}";

                    // Логика по отлову и удалению поврежденных заметок
                    ErrorNotes.Add(videoFile);
                    ErrorNotes.Add(videoFile.Replace(".mp4", ".json"));
                }

            }

        }
    }

    private void LoadPaintNotes() {
        // Получение пути 
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var notesPath = Path.Combine(documents, "Notessa", "Notes");

        // Путь к графическим заметкам
        var paintPath = Path.Combine(notesPath, "PaintNotes");

        // Если директории не существуют, то создать их, во избежании ошибок
        if (!Directory.Exists(paintPath))
            Directory.CreateDirectory(paintPath);

        // ГРАФИЧЕСКИЕ ЗАМЕТКИ
        string[] paintFiles = Directory.GetFiles(paintPath, "*.png");

        foreach (string paintFile in paintFiles) {

            FileInfo fileInfoPaint = new FileInfo(paintFile);

            if (File.Exists(paintFile.Replace(".png", ".json"))) {
                try {
                    string jsonString = File.ReadAllText(paintFile.Replace(".png", ".json"));

                    var itemsList = JsonSerializer.Deserialize<JsonContentData>(jsonString);

                    var deadline = itemsList?.Deadline;

                    var name = itemsList?.NoteName ?? string.Empty;

                    // Формирование изображения для вывода в ячейку таблицы
                    var tempImg = new Bitmap(AssetLoader.Open(new Uri("avares://Notessa/Assets/NoteType/paint.ico")));

                    var imageControl = new Image {
                        Source = tempImg,
                        Width = 24,
                        Height = 24
                    };

                    var temp = new NoteTableModel(imageControl, name, fileInfoPaint.CreationTime, deadline, paintFile);
                    Notes.Add(temp);
                } catch (FileNotFoundException ex) {
                    ErrorLabel = $"Файл не найден: {ex.Message}";

                } catch (InvalidOperationException ex) when (ex.InnerException is JsonException) {
                    // Это именно твоя ошибка JSON
                    ErrorLabel = "Файл содержит повреждённый JSON. Проверьте структуру файла.";

                    // Логика по отлову и удалению поврежденных заметок
                    ErrorNotes.Add(paintFile);
                    ErrorNotes.Add(paintFile.Replace(".png", ".json"));

                } catch (Exception ex) {
                    ErrorLabel = $"Произошла ошибка при чтении файла: {ex.Message}";

                    // Логика по отлову и удалению поврежденных заметок
                    ErrorNotes.Add(paintFile);
                    ErrorNotes.Add(paintFile.Replace(".png", ".json"));

                }

            }


        }
    }

    private void LoadTodoNotes() {
        // Получение пути 
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var notesPath = Path.Combine(documents, "Notessa", "Notes");

        // Путь к TODO заметкам
        var todoPath = Path.Combine(notesPath, "TodoNotes");

        // Если директории не существуют, то создать их, во избежании ошибок
        if (!Directory.Exists(todoPath))
            Directory.CreateDirectory(todoPath);

        // TODO ЗАМЕТКИ

        string[] todoFiles = Directory.GetFiles(todoPath, "*.json");

        foreach (string todoFile in todoFiles) {

            FileInfo fileInfoPaint = new FileInfo(todoFile);

            if (File.Exists(todoFile)) {
                try {
                    string jsonString = File.ReadAllText(todoFile);

                    var doc = JsonDocument.Parse(jsonString);

                    var jsonMetaData = doc.RootElement.GetProperty("meta_data");

                    var deadline = jsonMetaData.GetProperty("deadline").ToString();

                    var name = jsonMetaData.GetProperty("note_name").ToString();

                    // Формирование изображения для вывода в ячейку таблицы
                    var tempImg = new Bitmap(AssetLoader.Open(new Uri("avares://Notessa/Assets/NoteType/todo.ico")));

                    var imageControl = new Image {
                        Source = tempImg,
                        Width = 24,
                        Height = 24
                    };

                    var temp = new NoteTableModel(imageControl, name, fileInfoPaint.CreationTime, deadline, todoFile);
                    Notes.Add(temp);
                } catch (FileNotFoundException ex) {
                    ErrorLabel = $"Файл не найден: {ex.Message}";

                } catch (InvalidOperationException ex) when (ex.InnerException is JsonException) {
                    // Это именно твоя ошибка JSON
                    ErrorLabel = "Файл содержит повреждённый JSON. Проверьте структуру файла.";

                    // Логика по отлову и удалению поврежденных заметок
                    ErrorNotes.Add(todoFile);

                } catch (Exception ex) {
                    ErrorLabel = $"Произошла ошибка при чтении файла: {ex.Message}";

                    // Логика по отлову и удалению поврежденных заметок
                    ErrorNotes.Add(todoFile);

                }

            }


        }
    }

}
