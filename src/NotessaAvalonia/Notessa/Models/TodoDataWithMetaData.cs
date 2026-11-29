using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Notessa.Models; 
public class TodoDataWithMetaData {

    [JsonPropertyName("note_data")]
    public List<TodoItemModel>? Items { get; set; }
    [JsonPropertyName("meta_data")]
    public JsonContentData? MetaData { get; set; }

}
