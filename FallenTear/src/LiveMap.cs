using System;
using System.Collections.Generic;
using UnityEngine;
using Main.Gameplay.Environment;
using Main.View.Map;
using Object = UnityEngine.Object;

public partial class Overlay
{
    bool refreshMap = true;
    SpriteRenderer[] markerSources;
    bool overMarker;
    float nextIcons, nextTasks;
    uint fogVersion;
    IntPtr fogSource;
    class Marker
    {
        public Sprite Icon;
        public Vector2 Point;
        public float Size;
    }
    readonly List<Marker> markers = new List<Marker>();

    void SyncMap(GameArea area)
    {
        var fog = map.fogOfWar;
        if (fog?.fogAreas == null) { hasFog = false; return; }
        float now = Time.unscaledTime;
        bool refresh = refreshMap || section.Pointer != lastSection;
        if (refresh)
        {
            hasFog = false;
            markers.Clear();
            markerSources = null;
            lastSection = section.Pointer;
            refreshMap = false;
        }
        if (refresh || now >= nextTasks)
        {
            nextTasks = now + 1;
            try
            {
                map.UpdateExploredAreas();
                map.UpdateQuestMarkers();
                map.CheckCastleBondIcons();
            }
            catch (Exception e) { Warn(e); }
        }
        if (refresh || now >= nextFog)
        {
            nextFog = now + .12f;
            // Gameplay writes exploration to the native fog grid. Flush pending
            // tiles even when the full map is inactive, without opening its UI.
            FlushFog(fog, area);
        }
        if (refresh || now >= nextIcons)
        {
            nextIcons = now + .45f;
            CollectMarkers();
        }
    }

    void FlushFog(FogOfWar2D fog, GameArea area)
    {
        fog.UpdateTexturesIfNeeded();
        foreach (var f in fog.fogAreas)
        {
            if (f.AreaType != area) continue;
            var t = f.Texture;
            if (!t || !t.isReadable) { hasFog = false; break; }
            if (hasFog && fogSource == t.Pointer && fogVersion == t.updateCount) break;
            if (!mask || mask.width != t.width || mask.height != t.height)
            {
                if (mask) Object.Destroy(mask);
                mask = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false);
                mask.wrapMode = TextureWrapMode.Clamp;
            }
            var pixels = t.GetPixels32();
            var span = pixels.AsSpan();
            for (int i = 0; i < span.Length; i++)
                span[i] = new Color32(8,16,26,(byte)(255-span[i].r));
            mask.SetPixels32(pixels);
            mask.Apply(false,false);
            fogSource = t.Pointer;
            fogVersion = t.updateCount;
            hasFog = true;
            break;
        }
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    void AddMarker(Sprite icon, Vector2 location, float size)
    {
        if (icon) markers.Add(new Marker { Icon = icon, Point = location, Size = size });
    }

    void CollectMarkers()
    {
        markers.Clear();
        // The map parent is disabled during play. Read visibility below it,
        // using the game's unlock flags for entries initialized on menu open.
        var root = map.transform.Find("Elements");
        if (root && markerSources == null)
            markerSources = root.GetComponentsInChildren<SpriteRenderer>(true);
        if (root)
        foreach (var r in markerSources)
        {
            if (!r || !r.enabled || !r.sprite) continue;
            var t = r.transform;
            Vector2 loc = t.position;
            if (Math.Abs(loc.x-pos.x)>14 || Math.Abs(loc.y-pos.y)>10) continue;
            string group = t.parent.name;
            string id = t.name;
            if (group=="Map Pinning" || group=="Elemental Pointers") continue;
            bool enabled = t.gameObject.activeSelf;
            float size = 20;
            switch (group)
            {
                case "Checkpoints":
                case "Camps":
                    enabled = map.saveHandler.GetPlayerSaveKey(id,false);
                    size = group=="Checkpoints" ? 24 : 19;
                    break;
                case "Towers":
                    const string prefix = "exploration_tower_";
                    if (id.StartsWith(prefix) && Enum.TryParse<GameArea>(id.Substring(prefix.Length),true,out var region))
                        enabled = map.mapTowerManager.IsMapTowerVisible(region);
                    break;
                case "Hedwynn Parent":
                    enabled = map.saveHandler.GetPlayerSaveKey(map.SAVE_HEDWYNN_ICON_APPEARANCE,false);
                    size = 30;
                    break;
                case "Elemental Icons":
                    enabled = map.saveHandler.GetPlayerSaveKey(map.SAVE_ELEMENTALS_ICON,false);
                    break;
                default:
                    if (id=="BondPortrait") size=14;
                    var info = r.GetComponent<MapIcon>();
                    if (info && !string.IsNullOrEmpty(info.ID))
                        enabled = map.saveHandler.GetPlayerSaveKey(info.ID,false);
                    break;
            }
            if (!enabled) continue;
            for (var parent=t.parent; parent && parent!=root; parent=parent.parent)
                if (!parent.gameObject.activeSelf) { enabled=false; break; }
            if (enabled) AddMarker(r.sprite,loc,size);
        }
        // Read the live list so pin creation, edits and deletion do not depend
        // on the menu's pooled pin objects being populated.
        var pins = map.screenshotHandler;
        var records = map.saveHandler.CurrentPlayerSave?.ScreenshotData;
        if (pins && records != null)
        foreach (var p in records)
        {
            if (p==null) continue;
            Vector2 q=new Vector2(p.MapPositionX,p.MapPositionY);
            if(Math.Abs(q.x-pos.x)<14 && Math.Abs(q.y-pos.y)<10)
                AddMarker(pins.ReturnMapPinIcon(p.IconType),q,22);
        }
    }

    void DrawMarkers(float w,float h,float u,float scale)
    {
        overMarker=false;
        GUI.color=Color.white;
        foreach (var item in markers)
        {
            float x=w/2+(item.Point.x-pos.x)*scale;
            float y=h/2+(pos.y-item.Point.y)*scale;
            float size=item.Size*u;
            if(x < -size || x>w+size || y < -size || y>h+size || !item.Icon)continue;
            if (Math.Abs(x-w/2)<size*.6f && Math.Abs(y-h/2)<size*.6f) overMarker=true;
            var tex=item.Icon.texture;
            var rect=item.Icon.rect;
            if (!tex || rect.width<=0 || rect.height<=0)continue;
            float factor=size/Math.Max(rect.width,rect.height);
            float width=rect.width*factor,height=rect.height*factor;
            Rect dst=new Rect(x-width/2,y-height/2,width,height);
            if (rect.width==tex.width && rect.height==tex.height) GUI.DrawTexture(dst,tex);
            else
            {
                GUI.BeginGroup(dst);
                try { GUI.DrawTexture(new Rect(-rect.x*factor,(rect.yMax-tex.height)*factor,tex.width*factor,tex.height*factor),tex); }
                finally { GUI.EndGroup(); }
            }
        }
    }
}
