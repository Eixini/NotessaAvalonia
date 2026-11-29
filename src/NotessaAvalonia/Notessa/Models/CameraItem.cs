namespace Notessa.Models;

public record CameraItem(int index, string name) {
    public int Index => index;
    public string Name => name;
    public override string ToString() => Name;  // Чтобы ComboBox показывал имя

}
