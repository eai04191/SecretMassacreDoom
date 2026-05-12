using ManagedDoom;
using UnityEngine.InputSystem;

namespace SecretMassacreDoom;

internal sealed class DoomInputBridge
{
    // Phase D で InputAction 化するまでの暫定: Keyboard.current を直接読んで DoomEvent に変換。
    // ゲーム側 PlayerInput とのキー競合は Phase D で対処予定。
    private static readonly (Key UnityKey, DoomKey DoomKey)[] Map = new[]
    {
        (Key.W, DoomKey.W),
        (Key.A, DoomKey.A),
        (Key.S, DoomKey.S),
        (Key.D, DoomKey.D),
        (Key.UpArrow, DoomKey.Up),
        (Key.DownArrow, DoomKey.Down),
        (Key.LeftArrow, DoomKey.Left),
        (Key.RightArrow, DoomKey.Right),
        (Key.Space, DoomKey.Space),
        (Key.Enter, DoomKey.Enter),
        (Key.NumpadEnter, DoomKey.Enter),
        (Key.Escape, DoomKey.Escape),
        (Key.LeftCtrl, DoomKey.LControl),
        (Key.RightCtrl, DoomKey.RControl),
        (Key.LeftShift, DoomKey.LShift),
        (Key.RightShift, DoomKey.RShift),
        (Key.LeftAlt, DoomKey.LAlt),
        (Key.RightAlt, DoomKey.RAlt),
        (Key.Tab, DoomKey.Tab),
        (Key.Backspace, DoomKey.Backspace),
        (Key.Digit1, DoomKey.Num1),
        (Key.Digit2, DoomKey.Num2),
        (Key.Digit3, DoomKey.Num3),
        (Key.Digit4, DoomKey.Num4),
        (Key.Digit5, DoomKey.Num5),
        (Key.Digit6, DoomKey.Num6),
        (Key.Digit7, DoomKey.Num7),
        (Key.Digit8, DoomKey.Num8),
        (Key.Digit9, DoomKey.Num9),
        (Key.Digit0, DoomKey.Num0),
        (Key.Y, DoomKey.Y),
        (Key.N, DoomKey.N),
    };

    private readonly bool[] _wasPressed = new bool[Map.Length];
    private readonly DoomRuntime _runtime;

    public DoomInputBridge(DoomRuntime runtime)
    {
        _runtime = runtime;
    }

    public void Poll()
    {
        var kb = Keyboard.current;
        if (kb == null)
            return;
        for (int i = 0; i < Map.Length; i++)
        {
            var ctrl = kb[Map[i].UnityKey];
            if (ctrl == null)
                continue;
            var isPressed = ctrl.isPressed;
            if (isPressed && !_wasPressed[i])
            {
                _runtime.PostEvent(new DoomEvent(EventType.KeyDown, Map[i].DoomKey));
            }
            else if (!isPressed && _wasPressed[i])
            {
                _runtime.PostEvent(new DoomEvent(EventType.KeyUp, Map[i].DoomKey));
            }
            _wasPressed[i] = isPressed;
        }
    }
}
