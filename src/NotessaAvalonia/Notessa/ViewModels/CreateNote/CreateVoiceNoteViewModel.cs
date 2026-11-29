using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;

using Avalonia.Controls;
using Avalonia.Threading;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using NAudio.CoreAudioApi;
using NAudio.Wave;

using Notessa.Models;

namespace Notessa.ViewModels;
public partial class CreateVoiceNoteViewModel : ObservableObject {


    private WaveIn? _waveIn;
    private WaveFileWriter? _writer;
    private DispatcherTimer? _timer;
    private DateTime _startedAt;
    private CancellationTokenSource? _autoStopCts;

    public ObservableCollection<MicrophoneDevice> Microphones { get; } = new();

    [ObservableProperty]
    private MicrophoneDevice? _selectedMicrophone;

    [ObservableProperty]
    private bool _isRecording;

    [ObservableProperty]
    private string voiceNoteName = string.Empty;
    [ObservableProperty]
    private string errorLabel = string.Empty;
    [ObservableProperty]
    private string durationLabel = "00:00:00";
    [ObservableProperty]
    private DateTimeOffset selectedDate;
    [ObservableProperty]
    private TimeSpan selectedTime;
    [ObservableProperty]
    private bool isDeadlineChecked = false;

    public string IsDeadlineLabel => "Есть дедлайн?";
    public string VoiceNoteNameLabel => "Имя заметки:";
    public string RefreshButtonText => "Обновить";
    public string VoiceNoteCancelButtonText => "Отменить";
    public string AudioListLabel => "Список микрофонов:";


    [RelayCommand]
    private void RecordVoiceNote() {

        // Получение пути для сохранения файла
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var notesPath = Path.Combine(documents, "Notessa", "Notes", "VoiceNotes");

        if (!Directory.Exists(notesPath)) {
            Directory.CreateDirectory(notesPath);
        }

        if (VoiceNoteName != String.Empty) {
            // Если имя заметки не пустое

            string fileName = $"VoiceNote_{DateTime.Now.ToString().Replace(' ', '_').Replace('.', '-').Replace(':', '-')}";
            string filePath = Path.Combine(notesPath, fileName);

            string filePathVoice = filePath + ".wav";
            string filePathJson = filePath + ".json";

            if (!File.Exists(filePathVoice)) {
                // Если файл не существует

                if (SelectedMicrophone is null) {
                    ErrorLabel = "Микрофон не выбран!";
                    return;
                }

                // ОСНОВНАЯ ЧАСТЬ КОДА

                LoadDevices();
                TimerTick();

                _waveIn = new WaveIn {
                    DeviceNumber = SelectedMicrophone.DeviceNumber,
                    WaveFormat = new WaveFormat(44100, 16, 1),
                    BufferMilliseconds = 50
                };

                _writer = new WaveFileWriter(filePathVoice, _waveIn.WaveFormat);
                _waveIn.DataAvailable += (_, e) => _writer?.Write(e.Buffer, 0, e.BytesRecorded);
                _waveIn.RecordingStopped += (_, _) => { _writer?.Dispose(); _writer = null; };

                _waveIn.StartRecording();
                IsRecording = true;

                // Запускаем счётчик времени
                _startedAt = DateTime.UtcNow;
                DurationLabel = "00:00:00";
                _timer?.Start();

                var dateTime = new DateTimeOffset(
                    SelectedDate.Year, SelectedDate.Month, SelectedDate.Day,
                    SelectedTime.Hours, SelectedTime.Minutes, SelectedTime.Seconds,
                    SelectedDate.Offset);

                // Заполнение мета-данных
                var jsonData = new JsonContentData {
                    NoteName = VoiceNoteName,
                    Deadline = dateTime.ToString(),
                    Uuid = Guid.NewGuid()
                };
                var options = new JsonSerializerOptions {
                    WriteIndented = true
                };
                string jsonString = JsonSerializer.Serialize(jsonData, options);
                File.WriteAllText(filePathJson, jsonString);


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
    private void StopVoiceNote(Window mainWindow) {
        if (!IsRecording)
            return;

        _autoStopCts?.Cancel();
        _autoStopCts?.Dispose();
        _autoStopCts = null;

        _waveIn?.StopRecording();
        _waveIn?.Dispose();
        _waveIn = null;

        // Останавливаем таймер и фиксируем итоговое время
        _timer?.Stop();
        DurationLabel = (DateTime.UtcNow - _startedAt).ToString(@"hh\:mm\:ss");

        IsRecording = false;

        // Закрываем контрол записи голосовой заметки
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

    [RelayCommand]
    private void RefreshDevices() => LoadDevices();

    private void TimerTick() {
        // Таймер обновляет счётчик времени на экране
        _timer = new DispatcherTimer {
            Interval = TimeSpan.FromMilliseconds(200)
        };
        _timer.Tick += (_, _) => {
            DurationLabel = (DateTime.UtcNow - _startedAt).ToString(@"hh\:mm\:ss");
        };
    }

    private void LoadDevices() {
        Microphones.Clear();

        var names = new MMDeviceEnumerator()
            .EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active)
            .Select(d => d.FriendlyName)
            .ToList();

        for (int i = 0; i < names.Count; i++)
            Microphones.Add(new MicrophoneDevice(i, names[i]));

        SelectedMicrophone = Microphones.FirstOrDefault();
    }

}
