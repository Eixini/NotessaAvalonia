using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;

using Notessa.ViewModels;

namespace Notessa.Views;

public partial class CreatePaintNoteView : UserControl {

    private bool _isDrawing;

    public CreatePaintNoteView() {
        InitializeComponent();
        DataContext = new CreatePaintNoteViewModel();
    }

    private CreatePaintNoteViewModel? ViewModel => DataContext as CreatePaintNoteViewModel;

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e) {
        if (ViewModel is null || sender is not Control control) return;

        var point = e.GetCurrentPoint(control);
        if (point.Properties.IsLeftButtonPressed) {
            _isDrawing = true;
            ViewModel.StartStroke(point.Position);
        }
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e) {
        if (!_isDrawing || ViewModel is null || sender is not Control control) return;

        var position = e.GetPosition(control);
        ViewModel.AddPoint(position);
    }

    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e) {
        if (!_isDrawing || ViewModel is null) return;

        _isDrawing = false;
        ViewModel.EndStroke();
    }

    private void Binding(object? sender, Avalonia.Controls.ColorChangedEventArgs e) {
    }
}
