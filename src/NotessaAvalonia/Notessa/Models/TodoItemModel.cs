namespace Notessa.Models;
public class TodoItemModel {

    public bool IsChecked { get; set; }
    public string? Text { get; set; }

    public TodoItemModel(bool isChecked, string? text) {
        this.IsChecked = isChecked;
        this.Text = text;
    }

}
