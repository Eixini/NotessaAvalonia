using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Notessa.Models; 
public record MicrophoneDevice(int deviceNumber, string name) {
    public int DeviceNumber => deviceNumber;
    public string Name => name;
    public override string ToString() => Name;  // Чтобы ComboBox показывал имя

}
