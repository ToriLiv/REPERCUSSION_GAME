using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Repercusion
{
    //--reads keyboard and mouse with the new Input System
    public static class InputReader
    {
        public static bool KeyDown(KeyCode keyCode)
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb == null) return false;
            if (keyCode == KeyCode.Return) return kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
            if (System.Enum.TryParse(keyCode.ToString(), out Key key) && key != Key.None)
                return kb[key].wasPressedThisFrame;
            return false;
#else
            return Input.GetKeyDown(keyCode);
#endif
        }

        //--any keyboard key
        public static bool AnyKey()
        {
#if ENABLE_INPUT_SYSTEM
            return (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) || Click();
#else
            return Input.anyKeyDown;
#endif
        }

        public static bool Click()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
            return Input.GetMouseButtonDown(0);
#endif
        }
    }
}
