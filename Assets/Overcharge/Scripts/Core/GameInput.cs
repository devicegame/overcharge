using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Overcharge
{
    /// <summary>One place for keyboard, mouse and gamepad. Gameplay code only reads these fields.</summary>
    public static class GameInput
    {
        public static bool Fake; public static float MouseSens = 1f; public static bool InvertY; public static bool PadActive;
        public static Vector2 Move, Look; public static bool Jump, JumpHeld, Sprint, Fire, FireDown, Aim, Drop, Melee, Blast, Grenade, Storm, Use, UseHeld, GiveHeld, Overcharge, Radio, Map, Skills, Pause, Skip, SkipHeld, Quests, Submit, ChoiceA, ChoiceB;
        static bool P(ButtonControl b) { return b != null && b.wasPressedThisFrame; } static bool H(ButtonControl b) { return b != null && b.isPressed; }
        public static void Clear() { Move = Look = Vector2.zero; Jump = JumpHeld = Sprint = Fire = FireDown = Aim = Drop = Melee = Blast = Grenade = Storm = Use = UseHeld = GiveHeld = Overcharge = Radio = Map = Skills = Pause = Skip = SkipHeld = Quests = Submit = ChoiceA = ChoiceB = false; }
        public static void Poll()
        {
            if (Fake) return; Clear(); var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current;
            if (k != null)
            {
                Move = new Vector2((H(k.dKey) || H(k.rightArrowKey) ? 1 : 0) - (H(k.aKey) || H(k.leftArrowKey) ? 1 : 0), (H(k.wKey) || H(k.upArrowKey) ? 1 : 0) - (H(k.sKey) || H(k.downArrowKey) ? 1 : 0)); Jump = P(k.spaceKey); JumpHeld = H(k.spaceKey); Sprint = H(k.leftShiftKey); Drop = P(k.leftCtrlKey) || P(k.cKey); Melee = P(k.fKey); Blast = P(k.qKey); Grenade = P(k.gKey); Storm = P(k.xKey); Use = P(k.eKey); UseHeld = H(k.eKey); GiveHeld = H(k.rKey); Overcharge = P(k.vKey); Radio = P(k.tKey); Map = P(k.mKey) || P(k.tabKey); Skills = P(k.kKey); Quests = P(k.jKey); Pause = P(k.escapeKey); Skip = P(k.spaceKey) || P(k.enterKey); SkipHeld = H(k.enterKey) || H(k.spaceKey); Submit = P(k.enterKey) || P(k.numpadEnterKey); ChoiceA = P(k.digit1Key) || P(k.numpad1Key); ChoiceB = P(k.digit2Key) || P(k.numpad2Key); if (k.anyKey.wasPressedThisFrame) PadActive = false;
            }
            if (m != null) { Look = m.delta.ReadValue() * .055f * MouseSens; Fire = H(m.leftButton); FireDown = P(m.leftButton); Aim = H(m.rightButton); if (P(m.middleButton)) Melee = true; if (FireDown) PadActive = false; }
            if (g != null)
            {
                Vector2 l = g.leftStick.ReadValue(), r = g.rightStick.ReadValue(); if (l.sqrMagnitude > .04f) { Move = l; PadActive = true; } if (r.sqrMagnitude > .02f) { Look += r * r.magnitude * 190f * Time.unscaledDeltaTime * MouseSens; PadActive = true; } if (P(g.buttonSouth)) { Jump = Skip = Submit = true; PadActive = true; } JumpHeld |= H(g.buttonSouth); SkipHeld |= H(g.buttonSouth); Sprint |= H(g.leftStickButton) || l.magnitude > .97f; Drop |= P(g.buttonEast); Melee |= P(g.buttonWest); Blast |= P(g.buttonNorth); Fire |= H(g.rightTrigger); FireDown |= P(g.rightTrigger); Aim |= H(g.leftTrigger); Grenade |= P(g.rightShoulder); Use |= P(g.leftShoulder); UseHeld |= H(g.leftShoulder); GiveHeld |= H(g.dpad.down); Overcharge |= P(g.dpad.up); Storm |= P(g.rightStickButton); Radio |= P(g.dpad.left); Skills |= P(g.dpad.right); Map |= P(g.selectButton); Pause |= P(g.startButton); ChoiceA |= P(g.buttonWest); ChoiceB |= P(g.buttonNorth);
            }
            if (InvertY) Look.y = -Look.y;
        }
        public static string Key(string a) { if (!PadActive) return a == "SPACE" ? "BOŞLUK" : a; switch (a) { case "E": return "LB"; case "R": return "D-Aşağı"; case "V": return "D-Yukarı"; case "SPACE": return "A"; case "CTRL": return "B"; case "F": return "X"; case "Q": return "Y"; case "G": return "RB"; case "T": return "D-Sol"; case "1": return "X"; case "2": return "Y"; case "X": return "R3"; case "ENTER": return "A"; case "M": return "View"; case "K": return "D-Sağ"; } return a; }
    }
}
