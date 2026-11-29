using System;

using Avalonia.Controls;
using Avalonia.Media.Imaging;

namespace Notessa.Models;

public class NoteTableModel {

    public Image? NoteType { get; set; }
    public string? NoteName { get; set; }
    public DateTimeOffset? DateCreate { get; set; }
    public string? DateDeadline { get; set; }
    public string? NotePath { get; set; }

    public NoteTableModel(Image noteType, string noteName, DateTimeOffset? dateCreate, string? dateDeadline, string? notePath) {
        this.NoteType = noteType;
        this.NoteName = noteName;
        this.DateCreate = dateCreate;
        this.DateDeadline = dateDeadline;
        this.NotePath = notePath;
    }

}
