using System;
using System.Text.Json.Serialization;

namespace Notessa.Models;
public class JsonContentData {

    [JsonPropertyName("note_name")]
    public string? NoteName { get; set; }
    [JsonPropertyName("deadline")]
    public string? Deadline { get; set; }
    [JsonPropertyName("uuid")]
    public Guid? Uuid { get; set; }

}
