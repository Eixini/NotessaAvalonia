using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using Avalonia.Logging;

using Avalonia.Controls;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Notessa.Models;
using System.Linq;

namespace Notessa.ViewModels;
public partial class CreateTodoNoteViewModel : ObservableObject {

    [ObservableProperty]
    private DateTimeOffset selectedDate;
    [ObservableProperty]
    private TimeSpan selectedTime;
    [ObservableProperty]
    private bool isDeadlineChecked = false;
    public string TextNoteNameLabel => "Имя заметки:";
    public string IsDeadlineLabel => "Есть дедлайн?";
    public string NoteCreateButtonText => "Создать";
    public string NoteCancelButtonText => "Отменить";
    public string NoteItemContent => "Добавить пункт:";

    [ObservableProperty]
    private string errorLabel = string.Empty;
    [ObservableProperty]
    private string textNoteName = string.Empty;
    [ObservableProperty]
    private string? _noteItem = string.Empty;
    [ObservableProperty]
    private TodoItemModel? _selectedItem = null;

    [ObservableProperty]
    private ObservableCollection<TodoItemModel>? _noteItems = new();

    [RelayCommand]
    private void AddNoteItem() {

        TodoItemModel todoItem = new TodoItemModel(false, NoteItem);

        NoteItems?.Add(todoItem);

        // Очистка поле ввода
        NoteItem = string.Empty;
    }

    [RelayCommand]
    private void DeleteNoteItem() {

        if (SelectedItem is  null) return;

        NoteItems?.Remove(SelectedItem);
    }

    [RelayCommand]
    private void CreateNoteMethod(Window mainWindow) {

        // Получение пути для сохранения файла
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var notesPath = Path.Combine(documents, "Notessa", "Notes", "TodoNotes");

        if (!Directory.Exists(notesPath)) {
            Directory.CreateDirectory(notesPath);
        }

        if (TextNoteName != String.Empty) {
            // Если имя заметки не пустое

            string fileName = $"TodoNote_{DateTime.Now.ToString().Replace(' ', '_').Replace('.', '-').Replace(':', '-')}";
            string filePath = Path.Combine(notesPath, fileName);

            string filePathJson = filePath + ".json";

            if (!File.Exists(filePathJson)) {
                // Если файл не существует

                // Создание файла заметки


                var dateTime = new DateTimeOffset(
                    SelectedDate.Year, SelectedDate.Month, SelectedDate.Day,
                    SelectedTime.Hours, SelectedTime.Minutes, SelectedTime.Seconds,
                    SelectedDate.Offset);

                // Заполнение мета-данных
                var jsonMetaData = new JsonContentData {
                    NoteName = TextNoteName,
                    Deadline = dateTime.ToString(),
                    Uuid = Guid.NewGuid()
                };
                var options = new JsonSerializerOptions {
                    WriteIndented = true
                };

                var data = new TodoDataWithMetaData {
                    Items = NoteItems?.ToList(),
                    MetaData = jsonMetaData
                };

                string jsonString = JsonSerializer.Serialize(data, options);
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

