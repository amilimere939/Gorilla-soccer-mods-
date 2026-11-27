// HoldPlayerMod v0.2 - GorillaLib menu version. UNTESTED (written without a compiler).
// Adds a "Hold Player" page to the GorillaLib menu (right thumbstick click opens the menu).
// Local-only: you see the held player attached to your hand; others may not.
using System;
using MelonLoader;
using UnityEngine;
using GorillaLib;

[assembly: MelonInfo(typeof(HoldPlayer.HoldPlayerMod), "HoldPlayer", "0.2.0", "you")]
[assembly: MelonAdditionalDependencies("GorillaLib")]

namespace HoldPlayer
{
    public class HoldPlayerMod : MelonMod
    {
        bool _enabled = true;
        bool _leftHand;
        float _range = 1.5f;

        ModPage _page;
        float _nextRegisterTry;
        bool _wasGrip;
        PlayerRig _held;
        Vector3 _offset;

        public override void OnLateInitializeMelon() => TryRegister();

        void TryRegister()
        {
            if (_page != null) return;
            try
            {
                if (GorillaLib.Menu.Page.Root == null) return;   // menu not ready yet
                _page = ModPage.Create("Hold Player", new Color(0.95f, 0.55f, 0.1f));
                _page.Toggle("Hold Players", true, v => { _enabled = v; if (!v) _held = null; }, null);
                _page.Toggle("Use Left Hand", false, v => { _leftHand = v; _held = null; }, null);
                _page.Slider("Range (m)", 1.5f, 0.25f, 0.5f, 4f, v => _range = v, null);
            }
            catch (Exception e) { LoggerInstance.Error("Menu register failed: " + e.Message); }
        }

        public override void OnUpdate()
        {
            // Retry menu registration every 2s until it works, then this costs nothing.
            if (_page == null && Time.unscaledTime >= _nextRegisterTry)
            {
                _nextRegisterTry = Time.unscaledTime + 2f;
                TryRegister();
            }
        }

        // LateUpdate so our position wins over the game's own movement for that frame.
        public override void OnLateUpdate()
        {
            if (!_enabled) return;

            var ctrl = _leftHand ? Controllers.Left : Controllers.Right;
            if (ctrl == null || !ctrl.IsValid) return;

            bool grip = ctrl.GripPressed;
            if (!grip) { _held = null; _wasGrip = false; return; }

            var hand = _leftHand ? Player.LeftHand : Player.RightHand;
            if (hand == null) return;
            Vector3 handPos = hand.position;

            if (_held == null)
            {
                // Only look for a target on the frame grip is first pressed (no per-frame scanning).
                if (_wasGrip) return;
                _wasGrip = true;

                var all = Players.All();
                if (all == null) return;

                float best = _range * _range;
                PlayerRig pick = null;
                for (int i = 0; i < all.Count; i++)
                {
                    var p = all[i];
                    if (p == null || p.IsLocal) continue;
                    var t = p.Root != null ? p.Root : p.Transform;
                    if (t == null) continue;
                    float d = (t.position - handPos).sqrMagnitude;
                    if (d < best) { best = d; pick = p; }
                }
                if (pick == null) return;

                _held = pick;
                var tt = _held.Root != null ? _held.Root : _held.Transform;
                _offset = tt.position - handPos;
                ctrl.Haptic(0.4f, 0.1f);
            }
            else
            {
                var tt = _held.Root != null ? _held.Root : _held.Transform;
                if (tt == null) { _held = null; return; }   // player left
                tt.position = handPos + _offset;
            }
        }
    }
}
