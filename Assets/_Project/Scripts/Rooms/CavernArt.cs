using System.Collections.Generic;
using Abyss.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Abyss.Rooms
{
    public sealed class CavernArt
    {
        readonly Texture2D _sheet;
        readonly Dictionary<Vector2Int, Tile> _tiles = new Dictionary<Vector2Int, Tile>();
        public Sprite Backdrop { get; }
        public Sprite Shrine { get; }
        public Sprite Glow { get; }

        public CavernArt(Texture2D sheet, Texture2D backdrop, Texture2D pillars)
        {
            _sheet = sheet;
            if (backdrop)
                Backdrop = Sprite.Create(backdrop, new Rect(0, 0, backdrop.width, backdrop.height),
                    Vector2.one * .5f, 32, 0, SpriteMeshType.FullRect);
            if (pillars)
                Shrine = Sprite.Create(pillars, new Rect(96, 0, 32, 48), new Vector2(.5f, 0), 32);

            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Cavern light falloff",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float radius = new Vector2(x + .5f - size * .5f, y + .5f - size * .5f).magnitude / (size * .5f);
                float falloff = 1 - Mathf.Clamp01(radius);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * falloff * falloff));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            Glow = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, size, 0, SpriteMeshType.FullRect);
        }

        public Tile GetTile(int column, int row)
        {
            var key = new Vector2Int(column, row);
            if (_tiles.TryGetValue(key, out var tile))
                return tile;
            var sprite = _sheet
                ? Sprite.Create(_sheet, new Rect(column * 16, _sheet.height - (row + 1) * 16, 16, 16),
                    Vector2.one * .5f, 32, 0, SpriteMeshType.FullRect)
                : AbyssArt.Stone;
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.None;
            _tiles.Add(key, tile);
            return tile;
        }

        public Sprite Gem(RoomKind kind) => GetTile(kind switch
        {
            RoomKind.Boss => 0,
            RoomKind.Shop => 3,
            RoomKind.Item => 2,
            _ => 1
        }, 10).sprite;

        public static Color Accent(RoomKind kind) => kind switch
        {
            RoomKind.Start => new Color(.56f, .86f, .70f),
            RoomKind.Item => new Color(.56f, .89f, .98f),
            RoomKind.Shop => new Color(1f, .73f, .38f),
            RoomKind.Secret => new Color(.85f, .55f, .92f),
            RoomKind.Boss => new Color(1f, .46f, .53f),
            _ => new Color(.69f, .91f, .62f)
        };
    }
}
