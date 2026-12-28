using BetterAmongUs.Data.Config;
using HarmonyLib;
using System.Diagnostics;
using UnityEngine;

namespace BetterAmongUs.Patches.Gameplay.UI;

/// <summary>
/// Colours the rooms on the map (crewmate and impostor map alike) that show up on the admin table, each in a
/// colour that suits the room. Only the map's own room floor is coloured, pixel for pixel, so the colour lines
/// up exactly with the rooms drawn on the map; hallways, outside areas, outlines and anything the admin table
/// doesn't cover keep the normal map colour. The admin room areas only decide which room a floor pixel
/// belongs to.
/// </summary>
[HarmonyPatch]
internal static class MapRoomColorsPatch
{
    private const string OverlayName = "EBAU_RoomColors";
    private const float Alpha = 0.85f;
    // How far (in map units) a floor pixel may lie outside a room's area and still belong to that room
    private const float Reach = 0.35f;

    private static readonly Dictionary<string, Sprite> _cache = [];

    // With the rooms coloured, the impostor (sabotage) map keeps the same blue as the normal map, so the
    // hallways, outside and decontamination areas aren't tinted red
    [HarmonyPatch(typeof(MapBehaviour), nameof(MapBehaviour.ShowSabotageMap))]
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    private static void MapBehaviour_ShowSabotageMap_Postfix(MapBehaviour __instance)
    {
        try
        {
            if (BAUConfigs.ColoredMapRooms.Value && __instance.ColorControl != null)
                __instance.ColorControl.SetColor(new Color(0.05f, 0.6f, 1f, 1f));
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "MapRoomColors");
        }
    }
    [HarmonyPatch(typeof(MapBehaviour), nameof(MapBehaviour.Show))]
    [HarmonyPostfix]
    private static void MapBehaviour_Show_Postfix(MapBehaviour __instance)
    {
        try
        {
            var background = __instance.ColorControl != null ? __instance.ColorControl.rend : null;
            if (background == null || background.sprite == null || ShipStatus.Instance == null)
                return;

            var existing = background.transform.Find(OverlayName);
            if (existing != null)
            {
                existing.gameObject.SetActive(BAUConfigs.ColoredMapRooms.Value);
                return;
            }

            if (!BAUConfigs.ColoredMapRooms.Value)
                return;

            string key = $"{ShipStatus.Instance.name}/{background.sprite.name}";
            if (!_cache.TryGetValue(key, out var sprite) || sprite == null)
            {
                sprite = Build(__instance, background);
                if (sprite == null)
                    return;
                _cache[key] = sprite;
            }

            var go = new GameObject(OverlayName) { layer = background.gameObject.layer };
            go.transform.SetParent(background.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, -0.0005f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingLayerID = background.sortingLayerID;
            // Same layer as the map, just in front of it, so the room names and icons stay on top
            renderer.sortingOrder = background.sortingOrder;
            renderer.flipX = background.flipX;
            renderer.flipY = background.flipY;
            renderer.maskInteraction = background.maskInteraction;
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex, "MapRoomColors");
        }
    }

    private sealed class Room
    {
        internal SystemTypes Type;
        internal Color32 Color;
        internal List<Vector2[]> Polygons = [];
        internal Rect Bounds;
    }

    private static Sprite? Build(MapBehaviour map, SpriteRenderer background)
    {
        var watch = Stopwatch.StartNew();
        var ship = ShipStatus.Instance;
        var overlay = map.countOverlay;
        if (overlay == null || overlay.CountAreas == null)
            return null;

        // The admin rooms, as outlines in the background's own space
        var parent = map.HerePoint != null ? map.HerePoint.transform.parent : map.transform;
        float scale = ship.MapScale;
        float flip = Mathf.Sign(ship.transform.localScale.x);
        var rooms = new List<Room>();
        foreach (var area in overlay.CountAreas)
        {
            if (area == null || !ship.FastRooms.TryGetValue(area.RoomType, out var plain) || plain == null || plain.roomArea == null)
                continue;

            var room = new Room { Type = area.RoomType, Color = RoomColor(area.RoomType) };
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var outline in Outlines(plain.roomArea))
            {
                var points = new Vector2[outline.Count];
                for (int i = 0; i < outline.Count; i++)
                {
                    // Ship â†’ map (as the game places the player dot) â†’ background sprite space
                    var mapLocal = new Vector3(outline[i].x / scale * flip, outline[i].y / scale, 0f);
                    var world = parent.TransformPoint(mapLocal);
                    Vector2 p = background.transform.InverseTransformPoint(world);
                    points[i] = p;
                    minX = Mathf.Min(minX, p.x); minY = Mathf.Min(minY, p.y);
                    maxX = Mathf.Max(maxX, p.x); maxY = Mathf.Max(maxY, p.y);
                }
                room.Polygons.Add(points);
            }
            if (room.Polygons.Count == 0)
                continue;
            room.Bounds = Rect.MinMaxRect(minX - Reach, minY - Reach, maxX + Reach, maxY + Reach);
            rooms.Add(room);
        }

        var source = background.sprite;
        var pixels = ReadSprite(source, out int width, out int height);
        if (pixels == null)
            return null;

        float ppu = source.pixelsPerUnit;
        Vector2 pivot = source.pivot;
        var result = new Color32[pixels.Length];
        int coloured = 0;

        // Which room each small block of the picture belongs to (worked out once per block, not per pixel)
        const int Step = 4;
        int gw = (width + Step - 1) / Step, gh = (height + Step - 1) / Step;
        var labels = new Room?[gw * gh];
        for (int gy = 0; gy < gh; gy++)
        {
            for (int gx = 0; gx < gw; gx++)
            {
                var p = new Vector2((gx * Step + Step / 2f - pivot.x) / ppu, (gy * Step + Step / 2f - pivot.y) / ppu);
                labels[gy * gw + gx] = RoomAt(rooms, p);
            }
        }

        // The picture splits into patches of floor separated by the white outlines. Each patch goes, as a whole,
        // to the room most of it lies in, so the colour always follows the shapes drawn on the map exactly.
        var classes = new byte[pixels.Length];
        for (int i = 0; i < pixels.Length; i++)
            classes[i] = Classify(pixels[i]);

        var patchOf = new int[pixels.Length];
        var patches = new List<(byte cls, List<int> members, Room? room)>();
        var stack = new Stack<int>();
        for (int start = 0; start < pixels.Length; start++)
        {
            byte cls = classes[start];
            if (cls == 0 || patchOf[start] != 0)
                continue;

            var members = new List<int>();
            patchOf[start] = patches.Count + 1;
            stack.Push(start);
            while (stack.Count > 0)
            {
                int i = stack.Pop();
                members.Add(i);
                int x = i % width, y = i / width;
                if (x > 0) Visit(i - 1);
                if (x < width - 1) Visit(i + 1);
                if (y > 0) Visit(i - width);
                if (y < height - 1) Visit(i + width);
            }

            void Visit(int n)
            {
                if (patchOf[n] == 0 && classes[n] == cls)
                {
                    patchOf[n] = patches.Count + 1;
                    stack.Push(n);
                }
            }

            // Which room most of this patch is in
            var votes = new Dictionary<Room, int>();
            foreach (int i in members)
            {
                var room = labels[(i / width / Step) * gw + (i % width / Step)];
                if (room != null)
                    votes[room] = votes.TryGetValue(room, out int v) ? v + 1 : 1;
            }
            Room? winner = null;
            int best = 0;
            foreach (var pair in votes)
            {
                if (pair.Value > best)
                {
                    best = pair.Value;
                    winner = pair.Key;
                }
            }
            // The dark floor goes to its room when a good part of it is inside; a lighter patch only when most of it is
            float needed = cls == 1 ? 0.3f : 0.6f;
            if (best < members.Count * needed)
                winner = null;

            patches.Add((cls, members, winner));
        }

        // Every patch that lies (mostly) inside an admin room takes that room's colour: the dark floor, the lighter
        // parts of the room and the grey of the Dropship alike. Patches mostly outside every room (the hallways)
        // and the decontamination corridors keep the map colour.
        // Rooms that have floor of their own; only a room without any can take part of a shared patch
        var owners = new HashSet<Room>();
        foreach (var patch in patches)
            if (patch.room != null)
                owners.Add(patch.room);

        foreach (var patch in patches)
        {
            if (patch.room == null || patch.room.Type.ToString().StartsWith("Decontamination"))
                continue;

            // The lighter strip along Office and the doorway beside Admin are hallway, not part of the room
            if ((patch.room.Type == SystemTypes.Office || patch.room.Type == SystemTypes.Admin) && patch.cls != 1)
                continue;

            var col = patch.room.Color;
            int cutY = patch.cls == 30 ? DashedLine(patch.members, pixels, width) : -1;

            // One patch of floor drawn for two rooms (the Meeting Room and The Dorm on the Fungle) is split
            // between them along their areas
            bool shared = patch.cls == 1 && SharedPatch(patch.members, patch.room, labels, width, gw, owners);

            foreach (int i in patch.members)
            {
                // The Dropship's ramp below its dashed line is the way in, not the ship
                if (i / width <= cutY)
                    continue;
                var c = col;
                if (shared)
                {
                    var here = labels[(i / width / Step) * gw + (i % width / Step)];
                    if (here != null && !owners.Contains(here) && !here.Type.ToString().StartsWith("Decontamination"))
                        c = here.Color;
                }
                result[i] = new Color32(c.r, c.g, c.b, (byte)(pixels[i].a * Alpha));
                coloured++;
            }
        }
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            name = "EBAU_RoomColors",
            hideFlags = HideFlags.HideAndDontSave,
        };
        texture.SetPixels32(result);
        texture.Apply();

        var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(pivot.x / width, pivot.y / height), ppu);
        sprite.name = "EBAU_RoomColors";
        sprite.hideFlags = HideFlags.HideAndDontSave;

        BAUPlugin.Logger.Log($"Coloured {rooms.Count} rooms ({coloured} pixels of {width}x{height}) in {watch.ElapsedMilliseconds} ms", "MapRoomColors");
        return sprite;
    }

    // The map picture is drawn in shades of red that the game recolours: room floors are pure red, hallways and
    // the lighter parts of rooms are pale pink, outlines white. Only the pure red floor is coloured.
    // 1 = dark room floor (pure red), 2 = lighter floor (pink), 0 = anything else (outlines, edges, other colours)
    private static byte Classify(Color32 c)
    {
        if (c.a < 200)
            return 0;
        // grey (the Dropship on Polus)
        if (Math.Abs(c.r - c.g) <= 30 && Math.Abs(c.g - c.b) <= 30 && c.r >= 110 && c.r <= 215)
            return 30;
        if (c.r < 170)
            return 0;
        if (c.g <= 90 && c.b <= 90)
            return 1;
        if (c.g >= 110 && c.g <= 235 && Math.Abs(c.g - c.b) <= 25)
            return (byte)(2 + c.g / 24); // each shade of pink is its own kind of floor
        return 0;
    }

    private static Room? RoomAt(List<Room> rooms, Vector2 p)
    {
        Room? nearest = null;
        float best = Reach;
        foreach (var room in rooms)
        {
            if (!room.Bounds.Contains(p))
                continue;
            foreach (var polygon in room.Polygons)
            {
                if (Inside(polygon, p))
                    return room;
                float d = Distance(polygon, p);
                if (d < best)
                {
                    best = d;
                    nearest = room;
                }
            }
        }
        return nearest;
    }

    private static bool Inside(Vector2[] poly, Vector2 p)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            if ((poly[i].y > p.y) != (poly[j].y > p.y)
                && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                inside = !inside;
        }
        return inside;
    }

    private static float Distance(Vector2[] poly, Vector2 p)
    {
        float best = float.MaxValue;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            Vector2 a = poly[j], b = poly[i], ab = b - a;
            float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
        }
        return best;
    }

    // The sprite's pixels (the game's textures can't be read directly, so it is drawn into one that can)
    private static Color32[]? ReadSprite(Sprite sprite, out int width, out int height)
    {
        var source = sprite.texture;
        var rect = sprite.textureRect;
        // A sprite can be trimmed: its picture is smaller than the sprite and sits at an offset inside it.
        // The pixels are returned at the sprite's full size so they line up with its pivot.
        var full = sprite.rect;
        var trim = sprite.textureRectOffset;
        int fullWidth = Mathf.RoundToInt(full.width), fullHeight = Mathf.RoundToInt(full.height);
        int ox = Mathf.RoundToInt(trim.x), oy = Mathf.RoundToInt(trim.y);
        width = Mathf.RoundToInt(rect.width);
        height = Mathf.RoundToInt(rect.height);
        if (source == null || width < 1 || height < 1)
            return null;

        var target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var previous = RenderTexture.active;
        try
        {
            var texScale = new Vector2(rect.width / source.width, rect.height / source.height);
            var offset = new Vector2(rect.x / source.width, rect.y / source.height);
            Graphics.Blit(source, target, texScale, offset);
            RenderTexture.active = target;
            var copy = new Texture2D(width, height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            copy.Apply();
            Color32[] trimmed = copy.GetPixels32();
            UnityEngine.Object.Destroy(copy);
            if (fullWidth == width && fullHeight == height)
                return trimmed;

            var pixels = new Color32[fullWidth * fullHeight];
            for (int y = 0; y < height; y++)
            {
                int ty = y + oy;
                if (ty < 0 || ty >= fullHeight) continue;
                for (int x = 0; x < width; x++)
                {
                    int tx = x + ox;
                    if (tx < 0 || tx >= fullWidth) continue;
                    pixels[ty * fullWidth + tx] = trimmed[y * width + x];
                }
            }
            BAUPlugin.Logger.Log($"Map picture is trimmed: {width}x{height} at ({ox},{oy}) in {fullWidth}x{fullHeight}", "MapRoomColors");
            width = fullWidth;
            height = fullHeight;
            return pixels;
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
        }
    }

    // Whether a second room covers a real part (a twentieth or more) of this patch
    private static bool SharedPatch(List<int> members, Room owner, Room?[] labels, int width, int gw, HashSet<Room> owners)
    {
        const int Step = 4;
        var counts = new Dictionary<Room, int>();
        foreach (int i in members)
        {
            var r = labels[(i / width / Step) * gw + (i % width / Step)];
            if (r != null && r != owner && !owners.Contains(r) && !r.Type.ToString().StartsWith("Decontamination"))
                counts[r] = (counts.TryGetValue(r, out int n) ? n : 0) + 1;
        }
        foreach (var n in counts.Values)
            if (n >= members.Count * 0.05f)
                return true;
        return false;
    }
    // The row of a dashed line across a grey patch (mostly white pixels), or -1 when there is none.
    // The picture's rows go from the bottom up, so everything at or below the returned row is under the line.
    private static int DashedLine(List<int> members, Color32[] pixels, int width)
    {
        int minX = int.MaxValue, maxX = -1, minY = int.MaxValue, maxY = -1;
        foreach (int i in members)
        {
            int x = i % width, y = i / width;
            minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
            minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
        }
        int span = maxX - minX + 1;
        // Only the lower part of the patch is looked at
        for (int y = minY; y <= minY + (maxY - minY) / 2; y++)
        {
            int white = 0;
            for (int x = minX; x <= maxX; x++)
            {
                var c = pixels[y * width + x];
                if (c.a >= 200 && c.r >= 225 && c.g >= 225 && c.b >= 225)
                    white++;
            }
            if (white >= span * 0.3f)
                return y;
        }
        return -1;
    }
    // The room's area as world-space outlines
    private static List<List<Vector2>> Outlines(Collider2D collider)
    {
        var result = new List<List<Vector2>>();
        var t = collider.transform;

        var polygon = collider.TryCast<PolygonCollider2D>();
        if (polygon != null)
        {
            for (int p = 0; p < polygon.pathCount; p++)
            {
                var path = polygon.GetPath(p);
                var list = new List<Vector2>(path.Length);
                foreach (var point in path)
                    list.Add(t.TransformPoint(point + polygon.offset));
                result.Add(list);
            }
            return result;
        }

        var box = collider.TryCast<BoxCollider2D>();
        if (box != null)
        {
            Vector2 half = box.size / 2f;
            Vector2 o = box.offset;
            result.Add([
                t.TransformPoint(o + new Vector2(-half.x, -half.y)),
                t.TransformPoint(o + new Vector2(half.x, -half.y)),
                t.TransformPoint(o + new Vector2(half.x, half.y)),
                t.TransformPoint(o + new Vector2(-half.x, half.y)),
            ]);
            return result;
        }

        // Anything else: its bounding box
        var b = collider.bounds;
        result.Add([new(b.min.x, b.min.y), new(b.max.x, b.min.y), new(b.max.x, b.max.y), new(b.min.x, b.max.y)]);
        return result;
    }


    // A colour that fits what each room is
    private static Color32 RoomColor(SystemTypes room)
    {
        Color c = room.ToString() switch
        {
            "Electrical" => new(0.2f, 0.75f, 1f),
            "LifeSupp" => new(0.1f, 0.8f, 0.15f),
            "Office" => new(0.95f, 0.15f, 0.15f),
            "Storage" => new(1f, 0.45f, 0f),
            "Weapons" => new(1f, 0.5f, 0.05f),
            "Laboratory" => new(0f, 0.75f, 0.8f),
            "Specimens" => new(0.55f, 0.15f, 0.9f),
            "Comms" => new(0.5f, 0.1f, 0.75f),
            "Admin" => new(0.1f, 0.3f, 1f),
            "Dropship" => new(0.7f, 0.7f, 0.72f),
            "BoilerRoom" => new(0.85f, 0.1f, 0.1f),
            "Security" => new(1f, 0.9f, 0.1f),
            "MedBay" or "Medical" => new(0.35f, 1f, 0.65f),
            "Cafeteria" => new(0.55f, 0.7f, 1f),
            "Reactor" => new(1f, 0.25f, 0.1f),
            "UpperEngine" or "LowerEngine" or "Engine" => new(1f, 0.65f, 0f),
            "Nav" or "Cockpit" => new(0.2f, 0.5f, 1f),
            "Shields" => new(1f, 0.85f, 0.25f),
            "Launchpad" => new(0.6f, 0.6f, 0.65f),
            "LockerRoom" or "Showers" => new(0.5f, 0.8f, 1f),
            "Balcony" or "ViewingDeck" or "Lookout" => new(0.45f, 0.85f, 1f),
            "Greenhouse" or "Jungle" => new(0.2f, 0.7f, 0.2f),
            "Decontamination" or "Decontamination2" or "Decontamination3" => new(0.85f, 0.85f, 0.9f),
            "Armory" => new(0.65f, 0.1f, 0.1f),
            "Kitchen" => new(1f, 0.55f, 0.2f),
            "HallOfPortraits" or "Records" => new(0.65f, 0.45f, 0.25f),
            "CargoBay" => new(0.6f, 0.4f, 0.2f),
            "Ventilation" => new(0.6f, 0.65f, 0.7f),
            "Brig" => new(0.45f, 0.35f, 0.4f),
            "MeetingRoom" => new(0.95f, 0.75f, 0.2f),
            "MainHall" => new(0.8f, 0.6f, 0.95f),
            "Lounge" => new(0.95f, 0.45f, 0.75f),
            "GapRoom" => new(0.4f, 0.4f, 0.8f),
            "SleepingQuarters" => new(0.7f, 0.5f, 0.9f),
            "MiningPit" => new(0.55f, 0.4f, 0.3f),
            "FishingDock" or "Beach" => new(0.3f, 0.7f, 0.95f),
            "RecRoom" => new(1f, 0.6f, 0.3f),
            "Highlands" => new(0.4f, 0.65f, 0.3f),
            "MushroomMitigation" => new(0.75f, 0.35f, 0.85f),
            _ => Color.HSVToRGB((Mathf.Abs(room.ToString().GetHashCode()) % 360) / 360f, 0.7f, 1f),
        };
        return c;
    }
}

