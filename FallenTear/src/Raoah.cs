using System;
using UnityEngine;
using Main.View.Map;
using Main.Gameplay.Environment.Minimap;
using Object = UnityEngine.Object;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using UnityEngine.InputSystem;
[BepInPlugin("local.raoah.wide", "Raoah Wide & Map", "1.0.0")]
public class Mod : BasePlugin
{
    internal static bool DebugLogging;
    public override void Load()
    {
        DebugLogging = Array.Exists(Environment.GetCommandLineArgs(), arg => arg == "--raoah-debug");
        AddComponent<Overlay>();
    }
}
public class Overlay : MonoBehaviour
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
            ready = false;
            if (!visible || !hud || !hud.isActiveAndEnabled || !hud.currencyContainer || !hud.currencyContainer.gameObject.activeInHierarchy || (shrine && shrine.mainTransform && shrine.mainTransform.gameObject.activeInHierarchy) || Time.timeScale == 0 || !map || map.levelLoader == null || map.isActiveAndEnabled || map.mapSections == null || map.playerReference == null || map.minimapDataManager == null) return;
            var player = map.playerReference.CurrentFormEntity;
            if (!player || !player.gameObject.activeInHierarchy) return;
            var area = map.levelLoader.CurrentGameArea;
            if (!map.mapSections.ContainsKey(area)) return;
            section = map.mapSections[area];
            pos = section.GetMapPosition(player.transform.position);
            ready = true;
            if (Time.unscaledTime >= nextFog || lastSection != section.Pointer)
            {
                nextFog = Time.unscaledTime + 1;
                lastSection = section.Pointer;
                hasFog = false;
                if (map.fogOfWar?.fogAreas != null) foreach (var f in map.fogOfWar.fogAreas)
                    {
                        if (f.AreaType != area || !f.Texture || !f.Texture.isReadable) continue;
                        var tex = f.Texture;
                        if (!mask || mask.width != tex.width || mask.height != tex.height)
                        {
                            if (mask) Object.Destroy(mask);
                            mask = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
                        }
                        var colors = tex.GetPixels32();
                        for (int j = 0;
                   j < colors.Length;
                   j++) colors[j] = new Color32(8, 16, 26, (byte)(255 - colors[j].r));
                        mask.SetPixels32(colors);
                        mask.Apply(false, false);
                        hasFog = true;
                        break;
                    }
            }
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
                var matrix = GUI.matrix;
                try
                {
                    GUIUtility.RotateAroundPivot(45, new Vector2(w / 2, h / 2));
                    Box(w / 2 - 7 * u, h / 2 - 7 * u, 14 * u, 14 * u, new Color(.03f, .08f, .14f));
                    Box(w / 2 - 5 * u, h / 2 - 5 * u, 10 * u, 10 * u, new Color(1, .84f, .4f));
                    Box(w / 2 - 3 * u, h / 2 - 3 * u, 6 * u, 6 * u, Color.white);
                }
                finally { GUI.matrix = matrix; }
            }
            finally { GUI.EndGroup(); }
        }
        catch (Exception e) { Warn(e); }
        finally { GUI.color = old; }
    }
}
