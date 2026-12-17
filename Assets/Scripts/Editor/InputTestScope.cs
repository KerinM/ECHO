using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace Echo.EditorTools
{
    /// <summary>Isolates simulated input from typing or a connected controller during a test.</summary>
    internal sealed class InputTestScope : IDisposable
    {
        private readonly List<InputDevice> disabled=new List<InputDevice>();
        private readonly InputSettings.BackgroundBehavior previousBackground;
        public InputTestScope(){previousBackground=InputSystem.settings.backgroundBehavior;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;foreach(var device in InputSystem.devices)if(device.enabled&&(device is Keyboard||device is Mouse||device is Gamepad)){disabled.Add(device);InputSystem.DisableDevice(device);}}
        public void Dispose(){InputSystem.settings.backgroundBehavior=previousBackground;foreach(var device in disabled)if(device.added)InputSystem.EnableDevice(device);disabled.Clear();}
    }
}
