using System;
using System.IO;
using System.Text.Json;

using Avalonia.Controls;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Notessa.Models;

namespace Notessa.ViewModels;

public partial class CreateTextNoteViewModel : ObservableObject {

    [ObservableProperty]
    private DateTimeOffset selectedDate;
    [ObservableProperty]
    private TimeSpan selectedTime;
    [ObservableProperty]
    private bool isDeadlineChecked = false;
    public string TextNoteNameLabel => "Имя заметки:";
    public string TextNoteContentLabel => "Содержание:";
    public string IsDeadlineLabel => "Есть дедлайн?";
    public string TextNoteCreateButtonText => "Создать";
    public string TextNoteCancelButtonText => "Отменить";

    [ObservableProperty]
    private string errorLabel = string.Empty;
    [ObservableProperty]
    private string textNoteName = string.Empty;
    [ObservableProperty]
    private string textNoteContent = string.Empty;

    [RelayCommand]
    private void CreateNoteMethod(Window mainWindow) {

        // Получение пути для сохранения файла
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var notesPath = Path.Combine(documents, "Notessa", "Notes", "TextNotes");

        if (!Directory.Exists(notesPath)) {
            Directory.CreateDirectory(notesPath);
        }

        if (TextNoteName != String.Empty) {
            // Если имя заметки не пустое

            string fileName = $"TextNote_{DateTime.Now.ToString().Replace(' ', '_').Replace('.', '-').Replace(':', '-')}";
            string filePath = Path.Combine(notesPath, fileName);

            string filePathText = filePath + ".txt";
            string filePathJson = filePath + ".json";

            if (!File.Exists(filePathText)) {
                // Если файл не существует

                // Создание файла заметки
                File.WriteAllText(filePathText, TextNoteContent);

                var dateTime = new DateTimeOffset(
                    SelectedDate.Year, SelectedDate.Month, SelectedDate.Day,
                    SelectedTime.Hours, SelectedTime.Minutes, SelectedTime.Seconds,
                    SelectedDate.Offset);

                // Заполнение мета-данных
                var jsonData = new JsonContentData {
                    NoteName = TextNoteName,
                    Deadline = dateTime.ToString(),
                    Uuid = Guid.NewGuid()
                };
                var options = new JsonSerializerOptions {
                    WriteIndented = true
                };
                string jsonString = JsonSerializer.Serialize(jsonData, options);
                File.WriteAllText(filePathJson, jsonString);

                // Если все хорошо, то сохраняем заметку и закрываем контрол

                // Закрытие контрола
                if (mainWindow != null &&
                   mainWindow.DataContext != null) {
                    ((MainWindowViewModel) mainWindow.DataContext).CurrentViewModelContent = null;
                }
            } else {
                // Собщить пользователю, что заметка, с таким именем уже существует, и нужно указать другое имя.
                ErrorLabel = "Заметка, с таким именем уже существует, укажите другое имя!";
            }

        } else {
            // Сообщить пользователю, чтобы он ввел имя заметки
            ErrorLabel = "Введите имя заметки!";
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
}
