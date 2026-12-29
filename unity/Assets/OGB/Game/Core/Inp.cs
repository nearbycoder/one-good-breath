using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using OGB.Rules;

namespace OGB
{
    public enum Device { Mouse, Keys, Pad, Touch }

    /// <summary>What the player wants this frame, whichever hands they have: mouse, keyboard, gamepad, fingers, a test script or the autopilot.</summary>
    public sealed class Inp
    {
        // ---- the glass
        /// <summary>Held: air is going down the pipe.</summary>
        public bool Blow { get; private set; }
        /// <summary>How fast the hands rub the pipe, radians per second, either sign, within TurnMax.</summary>
        public float Turn { get; private set; }
        public const float TurnMax = 14;
        // ---- the rest. True for one frame, except the axes
        /// <summary>Escape, B, the phone's back button.</summary>
        public bool Back { get; private set; }
        /// <summary>E / Q, shoulder buttons, Page Down / Up: along the views and sections.</summary>
        public bool Next { get; private set; }
        public bool Prev { get; private set; }
        /// <summary>Enter, or A and Space when they are not busy with glass.</summary>
        public bool Confirm { get; private set; }
        /// <summary>P, or Start on a pad: the menu.</summary>
        public bool Menu { get; private set; }
        /// <summary>X and Y on a pad (F and R on keys): secondary actions of whatever is open.</summary>
        public bool Alt { get; private set; }
        public bool Info { get; private set; }
        /// <summary>Anything at all was pressed this frame.</summary>
        public bool Any { get; private set; }
        /// <summary>Arrows, D-pad and left stick for menus. Move is analogue; Nav is one step per press, repeating while held (y up = +1).</summary>
        public Vector2 Move { get; private set; }
        public Vector2Int Nav { get; private set; }
        /// <summary>Number row 1..9 pressed this frame, else 0. Wheel in notches.</summary>
        public int Digit { get; private set; }
        public float Scroll { get; private set; }
        /// <summary>Pointer in pixels, origin bottom left, and whether it is pressed.</summary>
        public Vector2 Pointer { get; private set; }
        public bool PointerDown { get; private set; }

        /// <summary>What was used last. Changed fires when that changes, so the prompts can follow.</summary>
        public Device Last { get; private set; } = Device.Mouse;
        public event Action<Device> Changed;
        /// <summary>The UI sets this while its focus ring is on something: then A and Enter press that thing, and arrows and stick move the ring instead of the pipe.</summary>
        public bool Captured;
        /// <summary>True while the breath comes from the player's own hands (false for the autopilot, scripts and the assist).</summary>
        public bool Human { get; private set; }

        // ---- tests and the autopilot: added to what the hands do
        public bool FakeBlow; public float FakeTurn; public bool FakeOnly;

        bool latch, buffer, mouseMine, edge, wait; float bufferT, rub, keyTurn, navT, touchQuiet; Vector2Int navLast; Vector2 mouseLast; bool haveMouse; readonly bool[] fingerMine = new bool[16];
        /// <summary>Everything is let go: focus was lost, or a window opened.</summary>
        public void Release() { latch = buffer = mouseMine = edge = false; haveMouse = false; rub = keyTurn = 0; Blow = false; Turn = 0; for (int i = 0; i < fingerMine.Length; i++) fingerMine[i] = false; }
        /// <summary>The breath must be started again by a fresh press (used after the assist has let go).</summary>
        public void NeedFreshPress() { wait = true; }

        public void Poll(float dt)
        {
            Back = Next = Prev = Confirm = Menu = Alt = Info = Any = false; Move = default; Nav = default; Digit = 0; Scroll = 0; edge = false;
            if (dt <= 0) dt = .0001f;
            bool modal = false, work = true; try { modal = G.Ui != null && G.Ui.ModalOpen; work = G.Stage == null || G.Stage.View == View.Work; } catch (Exception e) { Main.Report("Inp.modal", e); }
            bool held = false; float px = 0; Device now = Last; touchQuiet -= dt;
            float unit = Mathf.Max(240, Mathf.Min(Screen.width, Screen.height));

            // fingers: any finger that did not start on a button blows, and sliding any of them rubs the pipe
            var ts = Touchscreen.current;
            if (ts != null)
            {
                var all = ts.touches; int n = Mathf.Min(all.Count, fingerMine.Length);
                for (int i = 0; i < n; i++)
                {
                    var t = all[i]; var ph = t.phase.ReadValue();
                    if (ph is UnityEngine.InputSystem.TouchPhase.None or UnityEngine.InputSystem.TouchPhase.Canceled || ph == UnityEngine.InputSystem.TouchPhase.Ended && !t.press.wasPressedThisFrame) { fingerMine[i] = false; continue; }
                    var p = t.position.ReadValue(); touchQuiet = .8f; now = Device.Touch; Pointer = p; PointerDown = true;
                    if (t.press.wasPressedThisFrame || ph == UnityEngine.InputSystem.TouchPhase.Began) { fingerMine[i] = !Blocked(p); Any = true; edge |= fingerMine[i]; }
                    if (fingerMine[i]) { held = true; float dx = t.delta.ReadValue().x; if (Mathf.Abs(dx) > Mathf.Abs(px)) px = dx; }
                }
                if (touchQuiet <= 0) PointerDown = false; else if (!held) PointerDown = ts.primaryTouch.press.isPressed;
            }

            // mouse: browsers send a pretend one after every touch, so it is ignored for a moment after a finger
            var ms = Mouse.current;
            if (ms != null && touchQuiet <= 0)
            {
                var p = ms.position.ReadValue(); bool over = Blocked(p); float dx = haveMouse ? p.x - mouseLast.x : 0; if (haveMouse && (p - mouseLast).sqrMagnitude > 9) now = Device.Mouse; mouseLast = p; haveMouse = true; Pointer = p; PointerDown = ms.leftButton.isPressed;
                if (Cursor.lockState == CursorLockMode.Locked) dx = ms.delta.ReadValue().x;
                Scroll = Mathf.Clamp(ms.scroll.ReadValue().y, -3, 3);
                if (ms.leftButton.wasPressedThisFrame) { mouseMine = !over; edge |= mouseMine; Any = true; now = Device.Mouse; }
                if (!ms.leftButton.isPressed && !ms.leftButton.wasPressedThisFrame) mouseMine = false;
                held |= mouseMine; if (!modal && (mouseMine || !over)) if (Mathf.Abs(dx) > Mathf.Abs(px)) px = dx;
                if (ms.rightButton.wasPressedThisFrame || ms.backButton.wasPressedThisFrame) { Any = true; if (ms.backButton.wasPressedThisFrame) Back = true; }
            }

            // keys
            float keys = 0; Vector2 mv = default; var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.anyKey.wasPressedThisFrame) { Any = true; now = Device.Keys; }
                bool space = !Captured && !modal, mod = kb.ctrlKey.isPressed || kb.leftMetaKey.isPressed || kb.rightMetaKey.isPressed; if (kb.spaceKey.wasPressedThisFrame) { if (space) edge = true; else Confirm = true; } if (space && kb.spaceKey.isPressed) held = true;
                mv.x += (kb.rightArrowKey.isPressed ? 1 : 0) - (kb.leftArrowKey.isPressed ? 1 : 0); mv.y += (kb.upArrowKey.isPressed ? 1 : 0) - (kb.downArrowKey.isPressed ? 1 : 0);
                keys += (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0); if (work && !Captured) keys += mv.x; else { mv.x += keys; mv.y += (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0); }
                Back |= kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame; Next |= !mod && kb.eKey.wasPressedThisFrame || kb.pageDownKey.wasPressedThisFrame; Prev |= !mod && kb.qKey.wasPressedThisFrame || kb.pageUpKey.wasPressedThisFrame;
                Confirm |= kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame; if (!mod) { Menu |= kb.pKey.wasPressedThisFrame; Alt |= kb.fKey.wasPressedThisFrame; Info |= kb.rKey.wasPressedThisFrame; }
                for (var k = Key.Digit1; k <= Key.Digit9; k++) if (kb[k].wasPressedThisFrame) Digit = k - Key.Digit1 + 1;
            }

            // pad: the right trigger always blows, A blows unless a menu wants it
            var gp = Gamepad.current;
            if (gp != null)
            {
                var ls = gp.leftStick.ReadValue(); var dp = gp.dpad.ReadValue(); bool a = !Captured && !modal && work, rt = !modal;
                if (gp.buttonSouth.wasPressedThisFrame || gp.rightTrigger.wasPressedThisFrame || gp.leftTrigger.wasPressedThisFrame || gp.buttonEast.wasPressedThisFrame || gp.buttonNorth.wasPressedThisFrame || gp.buttonWest.wasPressedThisFrame || gp.startButton.wasPressedThisFrame || gp.leftShoulder.wasPressedThisFrame || gp.rightShoulder.wasPressedThisFrame || dp.sqrMagnitude > .2f || ls.sqrMagnitude > .2f) { now = Device.Pad; Any |= ls.sqrMagnitude <= .2f; }
                if (a && gp.buttonSouth.wasPressedThisFrame || rt && gp.rightTrigger.wasPressedThisFrame) edge = true; held |= a && gp.buttonSouth.isPressed || rt && gp.rightTrigger.isPressed;
                if (!a) Confirm |= gp.buttonSouth.wasPressedThisFrame; Back |= gp.buttonEast.wasPressedThisFrame; Alt |= gp.buttonWest.wasPressedThisFrame; Info |= gp.buttonNorth.wasPressedThisFrame; Menu |= gp.startButton.wasPressedThisFrame; Next |= gp.rightShoulder.wasPressedThisFrame; Prev |= gp.leftShoulder.wasPressedThisFrame;
                mv += dp; if (work && !Captured && !modal) { if (Mathf.Abs(ls.x) > .15f) keys += ls.x; if (Mathf.Abs(ls.y) > .5f) mv.y += ls.y; } else mv += ls; Scroll += gp.rightStick.ReadValue().y * dt * 8;
            }
            Move = Vector2.ClampMagnitude(mv, 1); Steps(dt);

            // a rub is measured in screens, so a phone, a laptop and a wall of monitors feel the same; mouse steps arrive in lumps and are smoothed
            float want = px / unit / dt * (now == Device.Touch ? 7.5f : 9); rub = Mathf.Lerp(rub, want, 1 - Mathf.Exp(-dt * 22)); if (Mathf.Abs(rub) < .02f) rub = 0;
            keyTurn = Mathf.MoveTowards(keyTurn, modal ? 0 : Mathf.Clamp(keys, -1, 1) * 8, dt * 40);

            // hold, or press once and press again
            if (modal) { held = edge = false; latch = false; }
            if (wait) { if (edge) wait = false; else if (!held) wait = false; else held = false; }
            if (G.Prefs != null && G.Prefs.HoldToggle) { if (edge) latch = !latch; held = latch; } else latch = false;
            if (held || edge) { Main.WakeSound(); }
            // a press while the next gather is still coming counts: it is kept until there is glass to blow into
            var ph2 = Main.Phase; bool ready = ph2 is Phase.Ready or Phase.Blowing or Phase.Finale; if (edge && !ready) { buffer = true; bufferT = .9f; } if (buffer) { bufferT -= dt; if (ready && ph2 != Phase.Ready || bufferT <= 0) buffer = false; }
            bool mine = held || edge || buffer; Human = mine && !FakeOnly;
            if (FakeOnly) { mine = false; rub = keyTurn = 0; }
            Blow = mine || FakeBlow; Turn = Mathf.Clamp((Mathf.Abs(rub) > Mathf.Abs(keyTurn) ? rub : keyTurn) + FakeTurn, -TurnMax, TurnMax);
            if (now != Last) { Last = now; try { Changed?.Invoke(now); } catch (Exception e) { Main.Report("Inp.Changed", e); } }
        }

        /// <summary>Main tells us that the piece is gone, so a toggled breath ends with it.</summary>
        public void PieceGone(bool burst) { if (G.Prefs != null && G.Prefs.HoldToggle && !burst) latch = false; }

        void Steps(float dt)
        {
            var n = new Vector2Int(Mathf.Abs(Move.x) > .5f ? (int)Mathf.Sign(Move.x) : 0, Mathf.Abs(Move.y) > .5f ? (int)Mathf.Sign(Move.y) : 0);
            if (n == Vector2Int.zero) { navLast = n; navT = 0; return; }
            if (n != navLast) { navLast = n; navT = .38f; Nav = n; return; }
            navT -= dt; if (navT <= 0) { navT = .11f; Nav = n; }
        }
        static bool Blocked(Vector2 p) { try { return G.Ui != null && G.Ui.Blocks(p); } catch (Exception e) { Main.Report("Ui.Blocks", e); return false; } }

        // ---------------------------------------------------------------- pretend devices for the test scripts: they go through the real input system
        Gamepad fakePad; Mouse fakeMouse; Keyboard fakeKeys; Touchscreen fakeTouch; GamepadState padS;
        static T New<T>(string name) where T : InputDevice { var d = InputSystem.AddDevice<T>(name); d.MakeCurrent(); return d; }
        public Gamepad FakePad => fakePad ??= New<Gamepad>("Test pad");
        public void PadButton(GamepadButton b, bool down) { padS = padS.WithButton(b, down); if (b == GamepadButton.RightTrigger) padS.rightTrigger = down ? 1 : 0; InputSystem.QueueStateEvent(FakePad, padS); }
        public void PadStick(Vector2 v) { padS.leftStick = v; InputSystem.QueueStateEvent(FakePad, padS); }
        public void MouseTo(Vector2 p, bool down) { fakeMouse ??= New<Mouse>("Test mouse"); InputSystem.QueueStateEvent(fakeMouse, new MouseState { position = p }.WithButton(MouseButton.Left, down)); }
        public void KeyHold(Key k, bool down) { fakeKeys ??= New<Keyboard>("Test keys"); var s = new KeyboardState(); if (down) s.Set(k, true); InputSystem.QueueStateEvent(fakeKeys, s); }
        public void Finger(int id, Vector2 p, UnityEngine.InputSystem.TouchPhase ph) { fakeTouch ??= New<Touchscreen>("Test glass"); InputSystem.QueueStateEvent(fakeTouch, new TouchState { touchId = id + 1, phase = ph, position = p, pressure = ph == UnityEngine.InputSystem.TouchPhase.Ended ? 0 : 1, isPrimaryTouch = id == 0 }); }
    }
}
