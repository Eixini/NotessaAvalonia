using System;

using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Notessa.ViewModels;

public partial class MainWindowViewModel : ObservableObject {
    [ObservableProperty]
    private ObservableObject? currentViewModelContent;
    // Управляющие кнопки
    public Bitmap CloseWindowImageSource => new Bitmap(AssetLoader.Open(new Uri("avares://Notessa/Assets/Buttons/close.ico")));
    // Иконки для заметок
    public Bitmap TextNoteIco => new Bitmap(AssetLoader.Open(new Uri("avares://Notessa/Assets/NoteType/text.ico")));
    public Bitmap VoiceNoteIco => new Bitmap(AssetLoader.Open(new Uri("avares://Notessa/Assets/NoteType/voice.ico")));
    public Bitmap VideoNoteIco => new Bitmap(AssetLoader.Open(new Uri("avares://Notessa/Assets/NoteType/video.ico")));
    public Bitmap PaintNoteIco => new Bitmap(AssetLoader.Open(new Uri("avares://Notessa/Assets/NoteType/paint.ico")));
    public Bitmap TodoNoteIco => new Bitmap(AssetLoader.Open(new Uri("avares://Notessa/Assets/NoteType/todo.ico")));

    public Bitmap TableNoteIco => new Bitmap(AssetLoader.Open(new Uri("avares://Notessa/Assets/Buttons/table_view.ico")));

    // Блок создания заметок
    public string CreateNoteLabel => "Создать";


    // Блок команд создания заметок
    [RelayCommand]
    private void CreateTextNoteMethod() {
        CurrentViewModelContent = new CreateTextNoteViewModel();
    }

    [RelayCommand]
    private void CreateVoiceNoteMethod() {
        CurrentViewModelContent = new CreateVoiceNoteViewModel();
    }

    [RelayCommand]
    private void CreateVideoNoteMethod() {
        CurrentViewModelContent = new CreateVideoNoteViewModel();
    }

    [RelayCommand]
    private void CreatePaintNoteMethod() {
        CurrentViewModelContent = new CreatePaintNoteViewModel();
    }

    [RelayCommand]
    private void CreateTodoNoteMethod() {
        CurrentViewModelContent = new CreateTodoNoteViewModel();
    }

    // Просмотр таблицы заметок
    [RelayCommand]
    private void NoteTableMethod() {
        CurrentViewModelContent = new NoteTableViewModel();
    }

    // Блок управляющих кнопок
    [RelayCommand]
    private void CloseWindowMethod() {
        if (Application.Current?.ApplicationLifetime
            is IClassicDesktopStyleApplicationLifetime app) {
            app.Shutdown();
        }

    }
}
