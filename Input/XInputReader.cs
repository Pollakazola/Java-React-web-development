using System;
using System.Numerics;
using Vortice.XInput;

namespace ControllerMouseClamp.Input
{
    public struct ControllerState
    {
        public bool connected;
        public Vector2 leftStick;
    }

    public class XInputReader
    {
        public XInputReader() { }

        public ControllerState GetState()
        {
            Capabilities caps;
            var isConnected = XInput.GetCapabilities(0, DeviceQueryType.Any, out caps);

            if (!isConnected)
                return new ControllerState { connected = false };

            State state;
            var stateValid = XInput.GetState(0, out state);

            if (!stateValid)
                return new ControllerState { connected = false };

            var gamepad = state.Gamepad;

            float normLX = NormalizeStick(gamepad.LeftThumbX);
            float normLY = NormalizeStick(gamepad.LeftThumbY);

            return new ControllerState
            {
                connected = true,
                leftStick = new Vector2(normLX, normLY)
            };
        }

        private static float NormalizeStick(short value)
        {
            // Value is in [-32768, 32767]
            const float range = 32768f;
            float norm = Math.Max(-1.0f, Math.Min(1.0f, value / range));
            return Math.Abs(norm) < 0.01f ? 0f : norm;
        }
    }
}
