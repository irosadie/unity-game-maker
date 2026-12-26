using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace Example.Game
{
    /// <summary>Multi-touch steering controls. Panel coordinates: height 590, origin at the top left (same as UI Toolkit).</summary>
    public class Controls
    {
        public float steer, gas, brake; public bool horn, manual, left, active; public Vector2 drag; public float pinch = 1; public System.Func<Vector2, bool> blocked; public Vector2 padC, gasC, brakeC, hornC; public const float PadR = 92, PedalR = 62; public float padX;
        public const float ReverseR = 44;
        public bool reverse;
        public Vector2 reverseC;
        bool mouseReverse;
        readonly Dictionary<int, char> role = new Dictionary<int, char>(); float padStart; float lastPinch; Vector2 mousePrev; public bool viewKey, pauseKey, actKey;
        public static float Scale => 590f / Screen.height; public static float Width => Screen.width * Scale;
        public void Init() { if (!EnhancedTouchSupport.enabled) EnhancedTouchSupport.Enable(); }
        public void Layout(Rect safe)
        {
            float l = safe.xMin * Scale, r = safe.xMax * Scale; padC = new Vector2(l + 150, 478); gasC = new Vector2(r - 88, 462); brakeC = new Vector2(manual ? r - 232 : r - 96, manual ? 500 : 474); if (left) { float w = Width; padC.x = w - padC.x; gasC.x = w - gasC.x; brakeC.x = w - brakeC.x; } hornC = new Vector2(brakeC.x + (left ? 1 : -1) * (manual ? 112 : 134), 520);
            reverseC = new Vector2(brakeC.x, 295);
        }
        static Vector2 ToPanel(Vector2 s) => new Vector2(s.x * Scale, (Screen.height - s.y) * Scale);
        bool HitsReverse(Vector2 p) => Vector2.Distance(p, reverseC) < ReverseR;
        public void Read(float dt)
        {
            float tg = 0, tb = 0, ts = 0; bool th = false, tr = false, pad = false; drag = Vector2.zero; pinch = 1; viewKey = pauseKey = actKey = false; Vector2 f1 = default, f2 = default; int free = 0;
            if (active)
            {
                foreach (var t in Touch.activeTouches)
                {
                    var p = ToPanel(t.screenPosition); int id = t.touchId; if (t.phase == UnityEngine.InputSystem.TouchPhase.Began || !role.ContainsKey(id))
                    {
                        char c = 'c'; bool leftSide = left ? p.x > Width * .6f : p.x < Width * .4f; if (blocked != null && blocked(p)) c = 'x'; else if (HitsReverse(p)) c = 'r'; else if (manual && Vector2.Distance(p, gasC) < PedalR + 26) c = 'g'; else if (Vector2.Distance(p, brakeC) < PedalR + 24) c = 'b'; else if (Vector2.Distance(p, hornC) < 46) c = 'h'; else if (leftSide && p.y > 250) { c = 's'; padStart = Mathf.Clamp(p.x, padC.x - 70, padC.x + 70); if (Mathf.Abs(p.x - padC.x) < 130) padStart = padC.x; } role[id] = c;
                    }
                    switch (role[id]) { case 'g': tg = 1; break; case 'b': tb = 1; break; case 'r': tr |= t.inProgress; break; case 'h': th = true; break; case 's': pad = true; ts = Mathf.Clamp((p.x - padStart) / PadR, -1, 1); break; case 'c': drag += t.delta * Scale; if (free++ == 0) f1 = p; else f2 = p; break; }
                }
                var gone = new List<int>(); foreach (var k in role.Keys) { bool ok = false; foreach (var t in Touch.activeTouches) if (t.touchId == k) ok = true; if (!ok) gone.Add(k); } foreach (var k in gone) role.Remove(k);
                if (free >= 2) { float d = Vector2.Distance(f1, f2); if (lastPinch > 1) pinch = lastPinch / Mathf.Max(1, d); lastPinch = d; drag = Vector2.zero; } else lastPinch = 0;
                var kb = Keyboard.current; if (kb != null)
                {
                    tr |= kb.rKey.isPressed;
                    if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) ts = -1; if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) ts = 1; if (kb.wKey.isPressed || kb.upArrowKey.isPressed) tg = 1; if (kb.sKey.isPressed || kb.downArrowKey.isPressed || kb.spaceKey.isPressed) tb = 1; if (kb.hKey.isPressed) th = true; viewKey = kb.cKey.wasPressedThisFrame; pauseKey = kb.escapeKey.wasPressedThisFrame; actKey = kb.eKey.wasPressedThisFrame;
                }
                var ms = Mouse.current; if (ms != null && Touch.activeTouches.Count == 0)
                {
                    var m = ms.position.ReadValue();
                    if (!ms.leftButton.isPressed) mouseReverse = false;
                    else if (ms.leftButton.wasPressedThisFrame)
                    {
                        var p = ToPanel(m);
                        mouseReverse = HitsReverse(p) && (blocked == null || !blocked(p));
                    }
                    tr |= mouseReverse;
                    if (ms.rightButton.isPressed) drag = (m - mousePrev) * Scale; mousePrev = m; float w = ms.scroll.ReadValue().y; if (Mathf.Abs(w) > .01f) pinch = w > 0 ? .92f : 1.08f;
                }
                else mouseReverse = false;
            }
            else { role.Clear(); mouseReverse = false; }
            reverse = tr && tb == 0 && (!manual || tg == 0);
            padX = Mathf.Lerp(padX, ts, 1 - Mathf.Exp(-22 * dt)); float curve = Mathf.Sign(ts) * Mathf.Pow(Mathf.Abs(ts), 1.35f); steer = Mathf.MoveTowards(steer, curve, dt * (pad || ts != 0 ? 6.5f : 8.5f)); gas = Mathf.MoveTowards(gas, tg, dt * 5); brake = Mathf.MoveTowards(brake, tb, dt * 6); horn = th;
        }
    }
}
