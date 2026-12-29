using System;
using UnityEngine;
using Main.View.Map;
using Main.Gameplay.Environment.Minimap;
using Object = UnityEngine.Object;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using UnityEngine.InputSystem;
[BepInPlugin("local.raoah.wide", "Raoah Wide & Map", "1.3.0")]
public class Mod : BasePlugin
{
    internal static bool DebugLogging;
    public override void Load()
    {
        DebugLogging = Array.Exists(Environment.GetCommandLineArgs(), arg => arg == "--raoah-debug");
        AddComponent<Overlay>();
        var cost = typeof(ConnectedAreaMap).GetMethod(nameof(ConnectedAreaMap.GetTeleporterKorrCost));
        var harmony = new HarmonyLib.Harmony("local.raoah.travel");
        harmony.Patch(cost, new HarmonyLib.HarmonyMethod(typeof(Mod), nameof(Free)));
        harmony.Patch(typeof(Main.Gameplay.Korr.Player.KorrShardManager).GetMethod("UseShard"), new HarmonyLib.HarmonyMethod(typeof(Mod), nameof(Charge)));
    }
    public static ConnectedAreaMap Active;
    // The game closes the map one frame before charging for the selected shrine.
    public static int SelectedFrame = -100;
    public static bool Charge(int __0)
    {
        var a = Active;
        bool travel = a && __0 > 0 && Time.frameCount - SelectedFrame <= 2 && a.selectedCheckpoint && Time.timeScale == 0;
        return !travel;
    }
    public static bool Free(ref int __result)
    {
        __result = 0;
        return false;
    }
}
public partial class Overlay : MonoBehaviour
{
    public Overlay(IntPtr p) : base(p) { }
    Main.View.UI.ShrineControllerUI shrine; Main.View.UI.HUDScreen hud; ConnectedAreaMap map;
    Camera[] cams = Array.Empty<Camera>();
    bool wide = true, visible = true;
    float scan, zoom = 1;
    Vector2 pos;
    SpriteMapScale section;
    bool ready;
    public void LateUpdate()
    {
        try
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.f7Key.wasPressedThisFrame) wide = !wide;
                if (kb.f8Key.wasPressedThisFrame) visible = !visible;
                if (kb.f9Key.wasPressedThisFrame) zoom = zoom == 1 ? 1.6f : zoom == 1.6f ? 0.65f : 1;
            }
            if (Time.unscaledTime > scan)
            {
                scan = Time.unscaledTime + 1;
                cams = Object.FindObjectsOfType<Camera>();
                if (!shrine) shrine = Object.FindObjectOfType<Main.View.UI.ShrineControllerUI>(true);
                if (!hud) hud = Object.FindObjectOfType<Main.View.UI.HUDScreen>(true);
                if (!map) map = Object.FindObjectOfType<ConnectedAreaMap>(true);
            }
            float asp = (float)Screen.width / Screen.height;
            if (asp > 16f / 9 + .001f) foreach (var c in cams)
                {
                    if (!c || c.targetTexture || (c.name != "Camera" && c.name != "BGCamera")) continue;
                    var r = c.rect;
                    if (!wide)
                    {
                        float f = (16f / 9) / asp;
                        c.rect = new Rect((1 - f) / 2, 0, f, 1);
                        c.aspect = 16f / 9;
                        continue;
                    }
                    if (Math.Abs(r.height - 1) < .01f && Math.Abs(r.width * asp - 16f / 9) < .04f) c.rect = new Rect(0, 0, 1, 1);
                    if (c.rect.width > .99f && Math.Abs(c.aspect - asp) > .01f) c.aspect = asp;
                }
            Mod.Active = map;
            try { ResumeSprint(); } catch (Exception ex) { Warn(ex); }
            if (map && map.isActiveAndEnabled && map.selectedCheckpoint) Mod.SelectedFrame = Time.frameCount;
            if (map && map.isActiveAndEnabled) refreshMap = true;
            ready = false;
            try { Travel(); } catch (Exception ex) { AbortTravel("Travel unavailable"); Warn(ex); }
            if (!visible || !hud || !hud.isActiveAndEnabled || !hud.currencyContainer || !hud.currencyContainer.gameObject.activeInHierarchy || (shrine && shrine.mainTransform && shrine.mainTransform.gameObject.activeInHierarchy) || Time.timeScale == 0 || !map || map.levelLoader == null || map.isActiveAndEnabled || map.mapSections == null || map.playerReference == null || map.minimapDataManager == null) return;
            var player = map.playerReference.CurrentFormEntity;
            if (!player || !player.gameObject.activeInHierarchy) return;
            var area = map.levelLoader.CurrentGameArea;
            if (!map.mapSections.ContainsKey(area)) return;
            section = map.mapSections[area];
            pos = section.GetMapPosition(player.transform.position);
            ready = true;
            SyncMap(area);
        }
        catch (Exception e) { Warn(e); }
    }
    float nextFog;
    Texture2D mask;
    IntPtr lastSection;
    bool hasFog;
    bool warned;
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    void Warn(Exception e)
    {
        if (Mod.DebugLogging && !warned)
        {
            warned = true;
            BepInEx.Logging.Logger.CreateLogSource("Raoah").LogWarning(e.ToString());
        }
    }
    static void Box(float x, float y, float w, float h, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
    }
    public void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (wide && map && Time.timeScale == 0 && hud && !hud.isActiveAndEnabled)
        {
            float edge = (Screen.width - Screen.height * 16f / 9) / 2;
            if (edge > 0)
            {
                var original = GUI.color;
                var shade = new Color(0, 0, 0, .81f);
                Box(0, 0, edge, Screen.height, shade);
                Box(Screen.width - edge, 0, edge, Screen.height, shade);
                GUI.color = original;
            }
        }
        try { TravelUI(); } catch (Exception ex) { Warn(ex); }
        if (!ready || !hasFog) return;
        var old = GUI.color;
        try
        {
            float u = Screen.height / 1080f, w = 310 * u, h = 174 * u, x = (Screen.width + Math.Min(Screen.width, 1920 * u)) / 2 - w - 32 * u, y = 146 * u;
            var gold = new Color(.91f, .76f, .46f, .9f);
            Box(x - 2, y - 2, w + 4, h + 4, gold);
            Box(x, y, w, h, new Color(.025f, .055f, .095f, .95f));
            GUI.BeginGroup(new Rect(x, y, w, h));
            try
            {
                float scale = 32 * u * zoom;
                GUI.color = Color.white;
                foreach (var r in section.SpriteRenderers)
                {
                    if (!r || !r.sprite) continue;
                    var b = r.bounds;
                    Rect dest = new Rect(w / 2 + (b.min.x - pos.x) * scale, h / 2 + (pos.y - b.max.y) * scale, b.size.x * scale, b.size.y * scale);
                    if (dest.xMax < 0 || dest.yMax < 0 || dest.x > w || dest.y > h) continue;
                    var t = r.sprite.texture;
                    GUI.DrawTexture(dest, t);
                    if (hasFog && mask) GUI.DrawTexture(dest, mask);
                }
                try { DrawMarkers(w, h, u, scale); } catch (Exception ex) { Warn(ex); }
                float dot = overMarker ? u*.56f : u;
                var matrix = GUI.matrix;
                try
                {
                    GUIUtility.RotateAroundPivot(45, new Vector2(w / 2, h / 2));
                    Box(w / 2 - 7 * dot, h / 2 - 7 * dot, 14 * dot, 14 * dot, new Color(.03f, .08f, .14f));
                    Box(w / 2 - 5 * dot, h / 2 - 5 * dot, 10 * dot, 10 * dot, new Color(1, .84f, .4f));
                    Box(w / 2 - 3 * dot, h / 2 - 3 * dot, 6 * dot, 6 * dot, Color.white);
                }
                finally { GUI.matrix = matrix; }
            }
            finally { GUI.EndGroup(); }
        }
        catch (Exception e) { Warn(e); }
        finally { GUI.color = old; }
    }
}
