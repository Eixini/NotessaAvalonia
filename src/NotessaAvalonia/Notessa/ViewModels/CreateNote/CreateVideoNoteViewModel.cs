using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

using Avalonia;
using Avalonia.Media;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Notessa.Models;

using OpenCvSharp;
using AvaloniaWindow = Avalonia.Controls.Window;


namespace Notessa.ViewModels;
public partial class CreateVideoNoteViewModel : ObservableObject {

    public string NoteNameLabel => "Имя заметки:";
    public string IsDeadlineLabel => "Есть дедлайн?";
    public string SelectCameraLabel => "Выберите камеру:";
    public string NoteCancelButtonText => "Отменить";

    [ObservableProperty]
    private string errorLabel = string.Empty;
    [ObservableProperty]
    private string textNoteName = string.Empty;
    [ObservableProperty]
    private DateTimeOffset selectedDate;
    [ObservableProperty]
    private TimeSpan selectedTime;
    [ObservableProperty]
    private bool isDeadlineChecked = false;

    // ////////////////////////////////////////////
    private VideoCapture? _capture;
    private CancellationTokenSource? _previewCts;
    private Task? _previewTask;
    private VideoWriter? _writer;
    private WriteableBitmap? _previewBitmap;
    private DateTime _recordStarted;
    private int _lastFrameWidth, _lastFrameHeight;

    public ObservableCollection<CameraItem> Cameras { get; } = new();

    [ObservableProperty]
    private CameraItem? _selectedCamera;
    [ObservableProperty]
    private bool _isCameraRunning;
    [ObservableProperty]
    private bool _isRecording;
    [ObservableProperty]
    private string _timerText = "00:00";
    [ObservableProperty]
    private string? _status;
    [ObservableProperty]
    private IImage? _previewImage;
    [ObservableProperty]
    private string _recordLabel = "● Запись";

    public CreateVideoNoteViewModel() => LoadCameras();

    // --- Перечисление камер ---
    private void LoadCameras() {
        Cameras.Clear();
        var api = OperatingSystem.IsWindows() ? VideoCaptureAPIs.DSHOW : VideoCaptureAPIs.ANY;

        for (int i = 0; i < 10; i++) {
            using var probe = new VideoCapture(i, api);
            if (probe.IsOpened()) {
                var backend = probe.GetBackendName();
                Cameras.Add(new CameraItem(i, string.IsNullOrEmpty(backend)
                    ? $"Камера {i}"
                    : $"Камера {i} ({backend})"));
            }
        }
        SelectedCamera = Cameras.FirstOrDefault();
        if (SelectedCamera is null) Status = "Камеры не найдены";
    }

    // --- Включение камеры и цикл предпросмотра ---
    [RelayCommand]
    private void StartCamera() {
        if (_capture is not null || SelectedCamera is null) return;

        var api = OperatingSystem.IsWindows() ? VideoCaptureAPIs.DSHOW : VideoCaptureAPIs.ANY;
        var cap = new VideoCapture(SelectedCamera.Index, api);

        if (!cap.IsOpened()) {
            cap.Dispose();
            Status = $"Не удалось открыть {SelectedCamera.Name}";
            return;
        }

        cap.Set(VideoCaptureProperties.FrameWidth, 1280);
        cap.Set(VideoCaptureProperties.FrameHeight, 720);
        cap.Set(VideoCaptureProperties.Fps, 30);

        _capture = cap;
        IsCameraRunning = true;
        Status = null;
        TimerText = "00:00";

        _previewCts = new CancellationTokenSource();
        var token = _previewCts.Token;
        _previewTask = Task.Run(() => PreviewLoop(token), CancellationToken.None);
    }

    private void PreviewLoop(CancellationToken token) {
        while (!token.IsCancellationRequested) {
            using var frame = new Mat();
            if (_capture is null || !_capture.Read(frame) || frame.Empty()) {
                if (token.WaitHandle.WaitOne(100)) break;
                continue;
            }

            _lastFrameWidth = frame.Width;
            _lastFrameHeight = frame.Height;


            if (IsRecording && _writer is {  }) {
                _writer.Write(frame);
                var elapsed = DateTime.Now - _recordStarted;
                Dispatcher.UIThread.Post(() => TimerText = elapsed.ToString(@"mm\:ss"));
            }

            var uiFrame = frame.Clone();
            Dispatcher.UIThread.Post(() => {
                try { RenderFrame(uiFrame); } finally { uiFrame.Dispose(); }
            });

            if (token.WaitHandle.WaitOne(33)) break; // ~30 fps на UI
        }
    }

    // Копируем кадр в WriteableBitmap (BGR -> BGRA, построчно с учётом stride)
    private void RenderFrame(Mat frame) {
        if (_previewBitmap is null
            || _previewBitmap.PixelSize.Width != frame.Width
            || _previewBitmap.PixelSize.Height != frame.Height) {
            _previewBitmap?.Dispose();
            _previewBitmap = new WriteableBitmap(
                new PixelSize(frame.Width, frame.Height),
                new Vector(96, 96), PixelFormats.Bgra8888);
            PreviewImage = _previewBitmap;
        }

        using var bgra = new Mat();
        Cv2.CvtColor(frame, bgra, ColorConversionCodes.BGR2BGRA);

        using var buf = _previewBitmap.Lock();
        unsafe {
            int bytesPerRow = frame.Width * 4;
            byte* src = (byte*) bgra.DataPointer;
            byte* dst = (byte*) buf.Address;
            for (int y = 0; y < frame.Height; y++)
                Buffer.MemoryCopy(src + y * bytesPerRow,
                    dst + y * buf.RowBytes, bytesPerRow, bytesPerRow);
        }
    }

    // --- Запись видео ---
    [RelayCommand]
    private void ToggleRecording() {
        if (IsRecording) StopRecordingInternal();
        else StartRecordingInternal();
    }

    private void StartRecordingInternal() {
        if (_capture is null) return;
        if (_lastFrameWidth == 0 || _lastFrameHeight == 0) return;

        // Получение пути для сохранения файла
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var notesPath = Path.Combine(documents, "Notessa", "Notes", "VideoNotes");

        if (!Directory.Exists(notesPath)) {
            Directory.CreateDirectory(notesPath);
        }

        if (TextNoteName != String.Empty) {
            // Если имя заметки не пустое

            string fileName = $"VideoNote_{DateTime.Now.ToString().Replace(' ', '_').Replace('.', '-').Replace(':', '-')}";
            string filePath = Path.Combine(notesPath, fileName);

            string filePathText = filePath + ".mp4";
            string filePathJson = filePath + ".json";

            if (!File.Exists(filePathText)) {
                // Если файл не существует

                var fps = _capture.Get(VideoCaptureProperties.Fps);
                if (fps <= 0) fps = 30;

                _writer = new VideoWriter(filePathText, FourCC.FromString("mp4v"),
                    fps, new OpenCvSharp.Size(_lastFrameWidth, _lastFrameHeight));

                if (_writer.IsOpened()) {
                    _recordStarted = DateTime.Now;
                    IsRecording = true;
                } else {
                    _writer.Dispose();
                    _writer = null;
                }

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
            }

        }

    }

    private void StopRecordingInternal() {
        _writer?.Dispose();
        _writer = null;
        IsRecording = false;
    }

    // --- Выключение камеры ---
    [RelayCommand]
    private async Task StopCameraAsync() {
        _previewCts?.Cancel();
        if (_previewTask is not null) await _previewTask;
        _previewCts?.Dispose();
        _previewCts = null;

        StopRecordingInternal();
        _capture?.Dispose();
        _capture = null;
        IsCameraRunning = false;

        _previewBitmap?.Dispose();
        _previewBitmap = null;
        PreviewImage = null;
        TimerText = "00:00";
    }

    [RelayCommand]
    private void CancelNoteMethod(AvaloniaWindow mainWindow) {
        // Закрытие контрола
        if (mainWindow != null &&
            mainWindow.DataContext != null) {
            ((MainWindowViewModel) mainWindow.DataContext).CurrentViewModelContent = null;
        }
    }

}
