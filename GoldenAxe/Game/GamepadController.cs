using System;
using System.Diagnostics;
using Avalonia.Input;
using SDL;
using static SDL.SDL3;
using static SDL.SDL_GamepadAxis;
using static SDL.SDL_GamepadButton;

namespace GoldenAxe;

internal sealed unsafe class GamepadController : IDisposable
{
    // Process the dismount modifier before jump if both arrive in the same sample.
    private static readonly (SDL_GamepadButton Button, Key Key)[] Bindings =
    [
        (SDL_GAMEPAD_BUTTON_LEFT_SHOULDER, Key.LeftShift),
        (SDL_GAMEPAD_BUTTON_DPAD_LEFT, Key.Left), (SDL_GAMEPAD_BUTTON_DPAD_RIGHT, Key.Right),
        (SDL_GAMEPAD_BUTTON_DPAD_UP, Key.Up), (SDL_GAMEPAD_BUTTON_DPAD_DOWN, Key.Down),
        (SDL_GAMEPAD_BUTTON_WEST, Key.LeftCtrl), (SDL_GAMEPAD_BUTTON_NORTH, Key.Space),
        (SDL_GAMEPAD_BUTTON_EAST, Key.Tab), (SDL_GAMEPAD_BUTTON_START, Key.P),
        (SDL_GAMEPAD_BUTTON_BACK, Key.Escape)
    ];

    private readonly Action<Key, bool> m_setKey;
    private readonly bool[] m_held = new bool[Bindings.Length];
    private SDL_Gamepad* m_pad;
    private long m_nextScan;

    private GamepadController(Action<Key, bool> setKey) => m_setKey = setKey;

    public static GamepadController TryOpen(Action<Key, bool> setKey)
    {
        try
        {
            if (!SDL_InitSubSystem(SDL_InitFlags.SDL_INIT_GAMEPAD))
            {
                Trace.WriteLine($"Gamepad input unavailable: {SDL_GetError()}");
                return null;
            }
            // Avalonia owns the window and event loop. Poll SDL on the same UI thread.
            SDL_SetJoystickEventsEnabled(false);
            SDL_SetGamepadEventsEnabled(false);
            return new GamepadController(setKey);
        }
        catch (DllNotFoundException e)
        {
            Trace.WriteLine(e.Message);
            return null;
        }
    }

    public void Poll(bool active)
    {
        SDL_UpdateGamepads();
        if (m_pad != null && !SDL_GamepadConnected(m_pad))
        {
            SDL_CloseGamepad(m_pad);
            m_pad = null;
            m_nextScan = 0;
            UpdateButtons(active); // Release the disconnected pad, even if another is waiting.
        }
        if (m_pad == null && Environment.TickCount64 >= m_nextScan)
        {
            m_nextScan = Environment.TickCount64 + 500;
            using var pads = SDL_GetGamepads();
            foreach (var id in pads)
            {
                m_pad = SDL_OpenGamepad(id);
                if (m_pad != null)
                    break;
            }
        }
        UpdateButtons(active);
    }

    private void UpdateButtons(bool active)
    {
        const int deadZone = 12000;
        var x = m_pad == null ? 0 : SDL_GetGamepadAxis(m_pad, SDL_GAMEPAD_AXIS_LEFTX);
        var y = m_pad == null ? 0 : SDL_GetGamepadAxis(m_pad, SDL_GAMEPAD_AXIS_LEFTY);
        for (var i = 0; i < Bindings.Length; i++)
        {
            var (button, key) = Bindings[i];
            var down = m_pad != null && (SDL_GetGamepadButton(m_pad, button) || (key switch
            {
                Key.Left => x < -deadZone,
                Key.Right => x > deadZone,
                Key.Up => y < -deadZone,
                Key.Down => y > deadZone,
                _ => false
            }));
            if (down == m_held[i])
                continue;
            m_held[i] = down;
            if (active)
                m_setKey(key, down);
        }
    }

    public void Dispose()
    {
        if (m_pad != null)
            SDL_CloseGamepad(m_pad);
        SDL_QuitSubSystem(SDL_InitFlags.SDL_INIT_GAMEPAD);
    }
}
