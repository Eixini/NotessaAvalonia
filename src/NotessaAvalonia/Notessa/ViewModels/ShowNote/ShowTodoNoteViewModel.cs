using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;

using Avalonia.Controls;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Notessa.Models;

namespace Notessa.ViewModels;
public partial class ShowTodoNoteViewModel : ObservableObject {

    public ShowTodoNoteViewModel(string? path) {
        NotePath = path;

        // Парсинг JSON
        if (NotePath != null) {

            string jsonString = File.ReadAllText(NotePath);

            var doc = JsonDocument.Parse(jsonString);

            // Получение Мета-данных
            var jsonMetaData = doc.RootElement.GetProperty("meta_data");
            JsonMetaData = JsonSerializer.Deserialize<JsonContentData>(jsonMetaData, new JsonSerializerOptions {
                PropertyNameCaseInsensitive = true
            });

            var deadline = jsonMetaData.GetProperty("deadline").ToString();

            var name = jsonMetaData.GetProperty("note_name").ToString();

            // Получение основных данных
            // Перевод массива в коллекцию модели TodoItemModel
            var jsonArray = JsonSerializer.Deserialize<ObservableCollection<TodoItemModel>>(doc.RootElement.GetProperty("note_data"), new JsonSerializerOptions {
                PropertyNameCaseInsensitive = true
            });

            if (jsonArray is not null) {

                NoteItems?.Clear();

                foreach (var item in jsonArray) {
                
                    NoteItems?.Add(item);

                }


            } // if(jsonArray is not null)

            NoteNameLabel = name;
            //NoteNameLabel = NotePath;



        } // if (NotePath != null)

    } // public ShowTodoNoteViewModel

    public string NoteSaveButtonText => "Сохранить";
    public string NoteCancelButtonText => "Закрыть";
    public string TextNoteNameLabel => "Имя заметки:";

    [ObservableProperty]
    public string? _notePath;
    [ObservableProperty]
    public string? _noteNameLabel;
    [ObservableProperty]
    private TodoItemModel? _selectedItem = null;
    [ObservableProperty]
    private JsonContentData? _jsonMetaData = null;
    [ObservableProperty]
    private ObservableCollection<TodoItemModel>? _noteItems = new();


    [RelayCommand]
    private void SaveNoteMethod(Window mainWindow) {

        var options = new JsonSerializerOptions {
            WriteIndented = true
        };

        var data = new TodoDataWithMetaData {
            Items = NoteItems?.ToList(),
            MetaData = JsonMetaData
        };

        string jsonString = JsonSerializer.Serialize(data, options);
        File.WriteAllText(NotePath, jsonString);


        // Закрытие контрола
        if (mainWindow != null &&
            mainWindow.DataContext != null) {
            ((MainWindowViewModel) mainWindow.DataContext).CurrentViewModelContent = null;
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
