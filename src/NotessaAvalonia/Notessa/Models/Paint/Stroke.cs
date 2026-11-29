using System.Collections.ObjectModel;

using Avalonia;
using Avalonia.Media;

namespace Notessa.Models;

public class Stroke {
    public ObservableCollection<Point> Points { get; } = new();
    public IBrush Color { get; set; } = Brushes.Black;
    public double Thickness { get; set; } = 3.0;
}
