using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace TesteFPS
{
    // Nome em português da tecla ou botão ligado a cada ação. Acompanha as teclas trocadas no menu.
    public static class BindingNames
    {
        private static readonly Dictionary<string, string> Names = new Dictionary<string, string>
        {
            { "<Keyboard>/space", "ESPAÇO" }, { "<Keyboard>/leftShift", "SHIFT" }, { "<Keyboard>/rightShift", "SHIFT DIR" },
            { "<Keyboard>/leftCtrl", "CTRL" }, { "<Keyboard>/rightCtrl", "CTRL DIR" }, { "<Keyboard>/leftAlt", "ALT" },
            { "<Keyboard>/enter", "ENTER" }, { "<Keyboard>/tab", "TAB" }, { "<Keyboard>/backspace", "BACKSPACE" },
            { "<Keyboard>/upArrow", "SETA CIMA" }, { "<Keyboard>/downArrow", "SETA BAIXO" },
            { "<Keyboard>/leftArrow", "SETA ESQ" }, { "<Keyboard>/rightArrow", "SETA DIR" },
            { "<Mouse>/leftButton", "MOUSE ESQ" }, { "<Mouse>/rightButton", "MOUSE DIR" }, { "<Mouse>/middleButton", "MOUSE MEIO" },
            { "<Mouse>/forwardButton", "MOUSE 5" }, { "<Mouse>/backButton", "MOUSE 4" },
            { "<Gamepad>/buttonSouth", "A" }, { "<Gamepad>/buttonEast", "B" }, { "<Gamepad>/buttonWest", "X" }, { "<Gamepad>/buttonNorth", "Y" },
            { "<Gamepad>/leftShoulder", "LB" }, { "<Gamepad>/rightShoulder", "RB" }, { "<Gamepad>/leftTrigger", "LT" }, { "<Gamepad>/rightTrigger", "RT" },
            { "<Gamepad>/leftStickPress", "L3" }, { "<Gamepad>/rightStickPress", "R3" }, { "<Gamepad>/select", "VIEW" },
            { "<Gamepad>/dpad/up", "CRUZ CIMA" }, { "<Gamepad>/dpad/down", "CRUZ BAIXO" }, { "<Gamepad>/dpad/left", "CRUZ ESQ" }, { "<Gamepad>/dpad/right", "CRUZ DIR" }
        };

        public static bool IsGamepad(string path) => path != null && path.StartsWith("<Gamepad>");

        // part: só para o movimento ("up", "down", "left", "right"). Devolve -1 se não achar.
        public static int Find(InputAction action, bool gamepad, string part = null)
        {
            for (int i = 0; i < action.bindings.Count; i++)
            {
                InputBinding binding = action.bindings[i];
                if (binding.isComposite || IsGamepad(binding.path) != gamepad) continue;
                if (part == null || binding.name == part) return i;
            }
            return -1;
        }

        public static string Get(InputAction action, bool gamepad, string part = null)
        {
            int index = Find(action, gamepad, part);
            if (index < 0) return "";
            string path = action.bindings[index].effectivePath;
            if (Names.TryGetValue(path, out string label)) return label;
            return InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice).ToUpper();
        }

        public static string Movement(InputAction move, bool gamepad)
        {
            if (gamepad) return "ANALÓGICO ESQ";
            string keys = Get(move, false, "up") + Get(move, false, "left") + Get(move, false, "down") + Get(move, false, "right");
            return keys.Length == 4 ? keys : Get(move, false, "up") + ", " + Get(move, false, "left") + ", " + Get(move, false, "down") + ", " + Get(move, false, "right");
        }
    }
}
