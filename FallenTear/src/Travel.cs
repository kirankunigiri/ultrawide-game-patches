using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Main.Gameplay.Environment;
using Main.Gameplay.Environment.Minimap;
using Main.Gameplay.Environment.Streaming;
using Main.View.UI.Ingame.GameMenu;
using Object = UnityEngine.Object;

public partial class Overlay
{
    const float HoldSeconds = 1.05f;
    float held, started, noticeUntil;
    bool latched, showTravel, streaming;
    string notice;
    Vector2 anchor;
    Vector3 target;
    GameArea destArea;
    GameMenuScreen menu;
    OpenWorldStreamer streamer;
    void ResetStream()
    {
        if (!streaming) return;
        streaming = false;
        if (streamer)
        {
            streamer.SetStreamLocation(false, Vector3.zero);
            streamer.ForceStream();
        }
    }
    void AbortTravel(string reason)
    {
        held = 0;
        latched = true;
        notice = reason;
        noticeUntil = Time.unscaledTime + 2;
        ResetStream();
    }
    bool Aim(Vector2 q)
    {
        var area = map.mapScene.GetCurrentArea();
        // Find the region beneath the cursor even when the menu still reports the last region.
        foreach (var entry in map.mapSections)
        {
            var col = entry.Value.Collider;
            if (col && col.isActiveAndEnabled && col.OverlapPoint(q)) { area = entry.Key; break; }
        }
        if (!map.mapSections.ContainsKey(area)) return false;
        var section = map.mapSections[area];
        var bounds = section.WorldBounds;
        Vector2 lo = section.GetMapPosition(bounds.min);
        Vector2 hi = section.GetMapPosition(bounds.max);
        var span = hi - lo;
        if (Math.Abs(span.x) < .001f || Math.Abs(span.y) < .001f) return false;
        float x = (q.x - lo.x) / span.x, y = (q.y - lo.y) / span.y;
        if (!(x >= 0 && x <= 1 && y >= 0 && y <= 1)) return false;
        target = new Vector3(bounds.min.x + x * bounds.size.x, bounds.min.y + y * bounds.size.y,
            map.playerReference.CurrentFormEntity.transform.position.z);
        destArea = area;
        return true;
    }
    bool Landing(out Vector3 result)
    {
        result = target;
        var p = map.playerReference.CurrentFormEntity;
        float feet = 2f, width = 1.2f, height = 2.6f;
        foreach (var c in p.GetComponentsInChildren<Collider2D>())
        {
            if (c.isTrigger || !c.enabled || c.name != "Body Collider") continue;
            feet = p.transform.position.y - c.bounds.min.y;
            width = c.bounds.size.x; height = c.bounds.size.y; break;
        }
        int terrain = 1 << 9;
        float best = float.MaxValue;
        foreach (float dx in new float[] { 0, -1.5f, 1.5f, -3, 3, -5, 5, -8, 8 })
        {
            var origin = new Vector2(target.x + dx, target.y + 12);
            foreach (var hit in Physics2D.RaycastAll(origin, Vector2.down, 30, terrain))
            {
                if (!hit.collider || hit.collider.isTrigger || hit.fraction <= 0 || hit.normal.y < .65f) continue;
                var point = hit.point;
                float score = Math.Abs(point.y + feet - target.y) + Math.Abs(dx) * 1.4f;
                if (score >= best) continue;
                var center = point + Vector2.up * (height * .5f + .18f);
                bool blocked = false;
                foreach (var wall in Physics2D.OverlapBoxAll(center, new Vector2(width * .96f, height), 0, terrain))
                {
                    if (wall && !wall.isTrigger) { blocked = true; break; }
                }
                if (blocked) continue;
                best = score;
                result = new Vector3(point.x, point.y + feet + .12f, target.z);
            }
        }
        return best < float.MaxValue;
    }
    void Travel()
    {
        var kb = Keyboard.current;
        var pad = Gamepad.current;
        bool down = (kb != null && kb.tKey.isPressed) || (pad != null && pad.buttonNorth.isPressed);
        if (!down && map && map.isActiveAndEnabled)
        {
            var pads = Gamepad.all;
            for (int i = 0; i < pads.Count; i++) if (pads[i].buttonNorth.isPressed) { down = true; break; }
        }
        if (!down) latched = false;
        showTravel = map && map.isActiveAndEnabled && map.mapScene &&
            map.mapScene.currentMapState == MinimapDataManager.MapState.Connected &&
            !map.mapScene.hasSelectedPin && !map.selectedMapPin &&
            !map.mapScene.isInChangePin && !map.mapScene.inPinFullShow && map.pointerTransform && map.levelLoader &&
            map.playerReference && map.playerReference.CurrentFormEntity && !map.playerScene.IsLevelTransitioning;
        if (!showTravel)
        {
             // A delete hold must be released before travel can start, even if the pin disappears.
            held = 0; latched = down;
            if (streaming) AbortTravel("Travel cancelled");
            return;
        }
        if (streaming)
        {
            float elapsed = Time.unscaledTime - started;
            if (elapsed > 6) { AbortTravel("No clear ground - aim closer to a platform"); return; }
            if (elapsed < .4f || streamer.IsLoading()) return;
            if (Time.frameCount % 12 != 0) return;
            if (Landing(out var landed)) Arrive(landed);
            return;
        }
        if (!down || latched) { held = 0; return; }
        Vector2 cursor = map.pointerTransform.position;
        if (held == 0 || (cursor - anchor).sqrMagnitude > .012f) { anchor = cursor; held = 0; noticeUntil = 0; }
        held += Math.Min(.1f, Time.unscaledDeltaTime);
        if (held < HoldSeconds) return;
        held = 0; latched = true;
        menu = Object.FindObjectOfType<GameMenuScreen>();
        if (!menu || !Aim(cursor)) { AbortTravel("Aim inside a mapped area"); return; }
        if (destArea == map.levelLoader.CurrentGameArea && Landing(out var local)) { Arrive(local); return; }
        streamer = map.levelLoader.openWorldStreamer;
        if (!streamer || !streamer.CanStream || streamer.IsStreamPositionOverriden())
        {
            AbortTravel("Destination unavailable"); return;
        }
        streaming = true; started = Time.unscaledTime;
        streamer.SetStreamLocation(true, target);
        streamer.ForceStream();
    }
    void Arrive(Vector3 destination)
    {
        var p = map.playerReference.CurrentFormEntity;
        if (!menu || !p) { AbortTravel("Travel cancelled"); return; }
        menu.Back();
        p.MovePosition(destination, p.IsFacingRight, true);
        if (map.levelLoader.CurrentGameArea != destArea) map.levelLoader.SetCurrentArea(destArea);
        ResetStream();
        noticeUntil = 0;
    }
    GUIStyle travelStyle;
    void TravelUI()
    {
        if (!showTravel) return;
        var old = GUI.color;
        try
        {
            float u = Screen.height / 1080f;
            float w = 375 * u, h = 42 * u, x = (Screen.width - w) / 2, y = Screen.height - 114 * u;
            Box(x, y, w, h, new Color(.015f, .055f, .08f, .94f));
            Box(x, y + h - 3 * u, w, 3 * u, new Color(.18f, .38f, .43f));
            Box(x, y + h - 3 * u, w * held / HoldSeconds, 3 * u, new Color(.33f, 1, .9f));
            GUI.color = Color.white;
            if (travelStyle == null) travelStyle = new GUIStyle(GUI.skin.label);
            travelStyle.alignment = TextAnchor.MiddleCenter;
            travelStyle.fontSize = (int)(17 * u);
            string msg = streaming ? "Finding ground..." : Time.unscaledTime < noticeUntil ? notice : "Hold Y / Triangle / T   •   Free teleport";
            GUI.Label(new Rect(x, y, w, h), msg, travelStyle);
        }
        finally { GUI.color = old; }
    }
}
