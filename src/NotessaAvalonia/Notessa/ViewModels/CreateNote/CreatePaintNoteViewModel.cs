using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Notessa.Models;


namespace Notessa.ViewModels;

public partial class CreatePaintNoteViewModel : ObservableObject {

    [ObservableProperty]
    private DateTimeOffset selectedDate;
    [ObservableProperty]
    private TimeSpan selectedTime;
    [ObservableProperty]
    private bool isDeadlineChecked = false;
    [ObservableProperty]
    private string errorLabel = string.Empty;
    [ObservableProperty]
    private string noteName = string.Empty;

    public string TextNoteNameLabel => "Имя заметки:";
    public string IsDeadlineLabel => "Есть дедлайн?";
    public string NoteCreateButtonText => "Создать";
    public string NoteCancelButtonText => "Отменить";
    public string ClearCanvasButtonText => "Очистить";
    public string UndoButton => "Undo";
    public string RedoButton => "Redo";


    private readonly Stack<Stroke> _redoStack = new();
    private Stroke? _currentStroke;

    public ObservableCollection<Stroke> Strokes { get; } = new();

    [ObservableProperty]
    private Color _selectedColor = Colors.Black;

    [ObservableProperty]
    private double _selectedThickness = 3.0;

    // Начало рисования
    public void StartStroke(Point point) {
        _redoStack.Clear(); // Очищаем историю Redo при новом действии
        _currentStroke = new Stroke {
            Color = new SolidColorBrush(SelectedColor),
            Thickness = SelectedThickness
        };
        _currentStroke.Points.Add(point);
        Strokes.Add(_currentStroke);

        UpdateCommandsState();
    }

    // Продолжение линии
    public void AddPoint(Point point) {
        _currentStroke?.Points.Add(point);
    }

    // Завершение линии
    public void EndStroke() {
        _currentStroke = null;
    }

    [RelayCommand(CanExecute = nameof(CanUndo))]
    private void Undo() {
        if (Strokes.Count == 0) return;

        var lastStroke = Strokes[^1];
        Strokes.RemoveAt(Strokes.Count - 1);
        _redoStack.Push(lastStroke);

        UpdateCommandsState();
    }

    private bool CanUndo() => Strokes.Count > 0;

    [RelayCommand(CanExecute = nameof(CanRedo))]
    private void Redo() {
        if (_redoStack.Count == 0) return;

        var stroke = _redoStack.Pop();
        Strokes.Add(stroke);

        UpdateCommandsState();
    }

    private bool CanRedo() => _redoStack.Count > 0;

    [RelayCommand]
    private void Clear() {
        Strokes.Clear();
        _redoStack.Clear();
        UpdateCommandsState();
    }

    // Сохранение контрола в PNG
    [RelayCommand]
    private void SaveImage(Control? canvasControl) {
        if (canvasControl is null) return;

        // Получение пути для сохранения файла
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var notesPath = Path.Combine(documents, "Notessa", "Notes", "PaintNotes");

        if (!Directory.Exists(notesPath)) {
            Directory.CreateDirectory(notesPath);
        }

        if (NoteName != String.Empty) {
            // Если имя заметки не пустое

            string fileName = $"PaintNote_{DateTime.Now.ToString().Replace(' ', '_').Replace('.', '-').Replace(':', '-')}";
            string filePath = Path.Combine(notesPath, fileName);

            string filePathText = filePath + ".png";
            string filePathJson = filePath + ".json";

            var pixelSize = new PixelSize((int) canvasControl.Bounds.Width, (int) canvasControl.Bounds.Height);
            var dpi = new Vector(96, 96);

            using var renderTarget = new RenderTargetBitmap(pixelSize, dpi);
            renderTarget.Render(canvasControl);

            // ------------------------ Мета-данные -----------------------------
            var dateTime = new DateTimeOffset(
                SelectedDate.Year, SelectedDate.Month, SelectedDate.Day,
                SelectedTime.Hours, SelectedTime.Minutes, SelectedTime.Seconds,
                SelectedDate.Offset);

            // Заполнение мета-данных
            var jsonData = new JsonContentData {
                NoteName = NoteName,
                Deadline = dateTime.ToString(),
                Uuid = Guid.NewGuid()
            };
            var options = new JsonSerializerOptions {
                WriteIndented = true
            };
            string jsonString = JsonSerializer.Serialize(jsonData, options);
            File.WriteAllText(filePathJson, jsonString);
            // -----------------------------------------------------------

            using var stream = File.Create(filePathText);
            renderTarget.Save(stream);

        }
        
    }

    private void UpdateCommandsState() {
        UndoCommand.NotifyCanExecuteChanged();
        RedoCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private void CancelNoteMethod(Window mainWindow) {
        // Закрытие контрола
        if (mainWindow != null &&
            mainWindow.DataContext != null) {
            ((MainWindowViewModel) mainWindow.DataContext).CurrentViewModelContent = null;
        }
    }

}
