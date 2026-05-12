using ManagedDoom;
using ManagedDoom.UserInput;
using UnityEngine.InputSystem;

namespace SecretMassacreDoom;

// IUserInput 実装。NullUserInput は cmd.Clear() するだけで動かないので、ゲーム中の
// 前進/後退/ストレイフ/旋回/射撃/使用 がここを通って TicCmd に組み立てられる。
// メニューの KeyDown/KeyUp は別経路 (DoomInputBridge.PostEvent) で送る。
internal sealed class UnityUserInput : IUserInput
{
    private readonly Config _config;
    private readonly bool[] _weaponKeys = new bool[7];
    private int _turnHeld;

    public UnityUserInput(Config config)
    {
        _config = config;
    }

    public void BuildTicCmd(TicCmd cmd)
    {
        cmd.Clear();
        var kb = Keyboard.current;
        if (kb == null)
            return;

        bool keyForward = IsBoundPressed(kb, _config.key_forward);
        bool keyBackward = IsBoundPressed(kb, _config.key_backward);
        bool keyStrafeLeft = IsBoundPressed(kb, _config.key_strafeleft);
        bool keyStrafeRight = IsBoundPressed(kb, _config.key_straferight);
        bool keyTurnLeft = IsBoundPressed(kb, _config.key_turnleft);
        bool keyTurnRight = IsBoundPressed(kb, _config.key_turnright);
        bool keyFire = IsBoundPressed(kb, _config.key_fire);
        bool keyUse = IsBoundPressed(kb, _config.key_use);
        bool keyRun = IsBoundPressed(kb, _config.key_run);
        bool keyStrafe = IsBoundPressed(kb, _config.key_strafe);

        _weaponKeys[0] = IsPressed(kb, Key.Digit1);
        _weaponKeys[1] = IsPressed(kb, Key.Digit2);
        _weaponKeys[2] = IsPressed(kb, Key.Digit3);
        _weaponKeys[3] = IsPressed(kb, Key.Digit4);
        _weaponKeys[4] = IsPressed(kb, Key.Digit5);
        _weaponKeys[5] = IsPressed(kb, Key.Digit6);
        _weaponKeys[6] = IsPressed(kb, Key.Digit7);

        var strafe = keyStrafe;
        var speed = keyRun ? 1 : 0;
        if (_config.game_alwaysrun)
            speed = 1 - speed;

        var forward = 0;
        var side = 0;

        if (keyTurnLeft || keyTurnRight)
            _turnHeld++;
        else
            _turnHeld = 0;

        int turnSpeed = (_turnHeld < PlayerBehavior.SlowTurnTics) ? 2 : speed;

        if (strafe)
        {
            if (keyTurnRight)
                side += PlayerBehavior.SideMove[speed];
            if (keyTurnLeft)
                side -= PlayerBehavior.SideMove[speed];
        }
        else
        {
            if (keyTurnRight)
                cmd.AngleTurn -= (short)PlayerBehavior.AngleTurn[turnSpeed];
            if (keyTurnLeft)
                cmd.AngleTurn += (short)PlayerBehavior.AngleTurn[turnSpeed];
        }

        if (keyForward)
            forward += PlayerBehavior.ForwardMove[speed];
        if (keyBackward)
            forward -= PlayerBehavior.ForwardMove[speed];
        if (keyStrafeLeft)
            side -= PlayerBehavior.SideMove[speed];
        if (keyStrafeRight)
            side += PlayerBehavior.SideMove[speed];

        if (keyFire)
            cmd.Buttons |= TicCmdButtons.Attack;
        if (keyUse)
            cmd.Buttons |= TicCmdButtons.Use;

        for (var i = 0; i < _weaponKeys.Length; i++)
        {
            if (_weaponKeys[i])
            {
                cmd.Buttons |= TicCmdButtons.Change;
                cmd.Buttons |= (byte)(i << TicCmdButtons.WeaponShift);
                break;
            }
        }

        if (forward > PlayerBehavior.MaxMove)
            forward = PlayerBehavior.MaxMove;
        else if (forward < -PlayerBehavior.MaxMove)
            forward = -PlayerBehavior.MaxMove;
        if (side > PlayerBehavior.MaxMove)
            side = PlayerBehavior.MaxMove;
        else if (side < -PlayerBehavior.MaxMove)
            side = -PlayerBehavior.MaxMove;

        cmd.ForwardMove += (sbyte)forward;
        cmd.SideMove += (sbyte)side;
    }

    private static bool IsBoundPressed(Keyboard kb, KeyBinding binding)
    {
        foreach (var dk in binding.Keys)
        {
            var uk = DoomKeyToUnity(dk);
            if (uk == Key.None)
                continue;
            if (IsPressed(kb, uk))
                return true;
        }
        return false;
    }

    private static bool IsPressed(Keyboard kb, Key key)
    {
        var ctrl = kb[key];
        return ctrl != null && ctrl.isPressed;
    }

    public void Reset()
    {
        _turnHeld = 0;
    }

    public void GrabMouse() { }

    public void ReleaseMouse() { }

    public int MaxMouseSensitivity => 9;
    public int MouseSensitivity
    {
        get => 3;
        set { }
    }

    // KeyBinding に出現する範囲だけ用意。それ以外は Key.None で無視される。
    private static Key DoomKeyToUnity(DoomKey k) =>
        k switch
        {
            DoomKey.A => Key.A,
            DoomKey.B => Key.B,
            DoomKey.C => Key.C,
            DoomKey.D => Key.D,
            DoomKey.E => Key.E,
            DoomKey.F => Key.F,
            DoomKey.G => Key.G,
            DoomKey.H => Key.H,
            DoomKey.I => Key.I,
            DoomKey.J => Key.J,
            DoomKey.K => Key.K,
            DoomKey.L => Key.L,
            DoomKey.M => Key.M,
            DoomKey.N => Key.N,
            DoomKey.O => Key.O,
            DoomKey.P => Key.P,
            DoomKey.Q => Key.Q,
            DoomKey.R => Key.R,
            DoomKey.S => Key.S,
            DoomKey.T => Key.T,
            DoomKey.U => Key.U,
            DoomKey.V => Key.V,
            DoomKey.W => Key.W,
            DoomKey.X => Key.X,
            DoomKey.Y => Key.Y,
            DoomKey.Z => Key.Z,
            DoomKey.Up => Key.UpArrow,
            DoomKey.Down => Key.DownArrow,
            DoomKey.Left => Key.LeftArrow,
            DoomKey.Right => Key.RightArrow,
            DoomKey.Space => Key.Space,
            DoomKey.Enter => Key.Enter,
            DoomKey.Escape => Key.Escape,
            DoomKey.LControl => Key.LeftCtrl,
            DoomKey.RControl => Key.RightCtrl,
            DoomKey.LShift => Key.LeftShift,
            DoomKey.RShift => Key.RightShift,
            DoomKey.LAlt => Key.LeftAlt,
            DoomKey.RAlt => Key.RightAlt,
            DoomKey.Tab => Key.Tab,
            DoomKey.Backspace => Key.Backspace,
            _ => Key.None,
        };
}
