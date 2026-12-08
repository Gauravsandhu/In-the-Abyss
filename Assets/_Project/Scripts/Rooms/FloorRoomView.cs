using System.Collections.Generic;
using Abyss.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Abyss.Rooms
{
    public sealed class FloorRoomView
    {
        public const float FloorY = -4f;
        public const float TileSize = .5f;
        const int FloorRow = -9;
        const int CeilingRow = 9;
        const int WallOpeningTopRow = -3;
        const float WallExitX = 11.45f;

        readonly CavernArt _art;
        readonly Tilemap _stone;
        readonly Tilemap _detail;
        readonly RunRandom _random;
        readonly Color _accent;
        readonly List<DoorView> _doors = new List<DoorView>();

        public FloorRoom Room { get; }
        public Transform Root { get; }
        public IReadOnlyList<DoorView> Doors => _doors;
        public int EnemiesRemaining { get; set; }
        public bool Cleared => EnemiesRemaining == 0;
        public ItemPickup Pickup { get; set; }

        public FloorRoomView(Transform parent, FloorRoom room, CavernArt art)
        {
            Room = room;
            _art = art;
            _accent = CavernArt.Accent(room.Kind);
            _random = new RunRandom(room.RoomSeed);
            Root = new GameObject(room.Template.Name).transform;
            Root.SetParent(parent, false);
            var grid = Root.gameObject.AddComponent<Grid>();
            grid.cellSize = new Vector3(TileSize, TileSize, 1);

            if (room.Kind != RoomKind.Start && art.Backdrop)
                Draw(Root, "Cavern depths", art.Backdrop, new Vector2(0, .15f), new Vector2(24, 13.5f),
                    Color.Lerp(Color.white, _accent, .48f), -20);

            _stone = MakeTilemap("Solid cave and ledges", -2, RoomTint(room.Kind));
            _detail = MakeTilemap("Ceiling and fungal growth", -3, Color.Lerp(Color.white, _accent, .22f));
            BuildShell();

            bool hasUpperDoor = room.Passages.ContainsKey(RoomSide.North);
            foreach (var original in room.Template.Ledges)
            {
                var ledge = room.Mirrored ? original.Mirrored() : original;
                if (hasUpperDoor && ledge.Left < 4 && ledge.Left + ledge.Width > -4)
                    continue;
                MakeLedge(ledge);
            }
            if (hasUpperDoor)
                MakeLedge(new RoomLedge(-4, -5, 8));

            DressRoom();
            foreach (var entry in room.Passages)
                _doors.Add(new DoorView(this, entry.Key, entry.Value));
            if (room.Kind == RoomKind.Boss)
                _doors.Add(new DoorView(this, RoomSide.East, null));
            RefreshDoors();
        }

        public void RefreshDoors()
        {
            foreach (var door in _doors)
                door.Refresh(Cleared);
        }

        public static Vector2 DoorPosition(RoomSide side) => side switch
        {
            RoomSide.West => new Vector2(-9.4f, FloorY),
            RoomSide.East => new Vector2(9.4f, FloorY),
            RoomSide.North => new Vector2(0, -2.5f),
            _ => new Vector2(2.5f, FloorY)
        };

        public Vector2 Arrival(RoomSide side)
        {
            if (HasWallOpening(side))
                return new Vector2(side == RoomSide.West ? -10.2f : 10.2f, FloorY + .62f);

            var point = DoorPosition(side);
            if (side == RoomSide.West)
                point.x += 1.15f;
            if (side == RoomSide.East)
                point.x -= 1.15f;
            return point + Vector2.up * .62f;
        }

        bool HasWallOpening(RoomSide side) =>
            Room.Passages.TryGetValue(side, out var passage) && passage.UsesWallOpening;

        void BuildWall(RoomSide side, int leftColumn, int outerTile, int innerTile)
        {
            int baseRow = HasWallOpening(side) ? WallOpeningTopRow : FloorRow + 1;
            for (int y = baseRow; y < CeilingRow; y++)
            {
                Stamp(_stone, leftColumn, y, outerTile, 2);
                Stamp(_stone, leftColumn + 1, y, innerTile, 1);
            }

            float bottom = baseRow * TileSize;
            Block(side == RoomSide.West ? "West wall" : "East wall",
                new Vector2((leftColumn + 1) * TileSize, (bottom + 5f) * .5f),
                new Vector2(1f, 5f - bottom));
        }

        void BuildShell()
        {
            bool openRoof = Room.Kind == RoomKind.Start;
            for (int x = -24; x < 24; x++)
            {
                for (int y = -14; y < FloorRow; y++)
                    Stamp(_stone, x, y, _random.Range(0, 3), _random.Range(1, 4));
                Stamp(_stone, x, FloorRow, 3 + _random.Range(0, 3), 0);
                if (!openRoof)
                {
                    Stamp(_stone, x, CeilingRow, _random.Range(0, 3), 3);
                    for (int y = CeilingRow + 1; y <= 13; y++)
                        Stamp(_stone, x, y, _random.Range(0, 3), _random.Range(1, 3));
                }
            }

            Block("Bedrock", new Vector2(0, FloorY - 1.5f), new Vector2(24, 3));
            BuildWall(RoomSide.West, -24, 1, 2);
            BuildWall(RoomSide.East, 22, 0, 1);
            if (openRoof)
            {
                BuildSurfaceRim();
                return;
            }

            Block("Ceiling", new Vector2(0, 5.5f), new Vector2(24, 2));
            for (int x = -20; x <= 19; x++)
            {
                if (_random.Chance(.38f))
                    Stamp(_detail, x, CeilingRow - 1, 7, 10);
            }
            foreach (int side in new[] { -1, 1 })
            {
                int edge = side < 0 ? -22 : 21;
                int jagged = side < 0 ? -21 : 20;
                for (int i = 1; i <= 5; i++)
                    Stamp(_detail, edge, CeilingRow - i, side < 0 ? 2 : 0, 3);
                for (int i = 1; i <= 3; i++)
                    Stamp(_detail, jagged, CeilingRow - i, side < 0 ? 2 : 0, 3);
            }
        }

        void BuildSurfaceRim()
        {
            // The left rim and the right overhang leave the sky open above the player.
            var shadow = MakeTilemap("Recessed rock beneath the overhang", -13, new Color(.39f, .31f, .44f));
            for (int x = -24; x < 24; x++)
                for (int y = -14; y <= FloorRow; y++)
                    Stamp(shadow, x, y, 7, 2);

            int[] leftEdge = { -22, -21, -20, -20, -19, -18, -18 };
            int[] rightEdge = { 20, 17, 13, 10, 8, 7, 5 };
            const int firstRow = 7;
            for (int i = 0; i < leftEdge.Length; i++)
            {
                int row = firstRow + i;
                for (int x = -24; x < leftEdge[i]; x++)
                    Stamp(_stone, x, row, x == leftEdge[i] - 1 ? 2 : 1, 2);
                for (int x = rightEdge[i]; x < 24; x++)
                {
                    Stamp(_stone, x, row, x == rightEdge[i] ? 0 : _random.Range(1, 3), 3);
                    if (x > rightEdge[i])
                        Stamp(shadow, x, row, 7, 2);
                }
            }

            int shadowBottom = HasWallOpening(RoomSide.East) ? WallOpeningTopRow : FloorRow + 1;
            for (int y = shadowBottom; y < firstRow; y++)
            {
                int edge = 18 - Mathf.Max(0, y + 4) / 2;
                for (int x = edge; x < 24; x++)
                    Stamp(shadow, x, y, x == edge ? 0 : 1, 2);
            }
        }

        void MakeLedge(RoomLedge ledge)
        {
            for (int i = 0; i < ledge.Width; i++)
            {
                int x = ledge.Left + i;
                Stamp(_stone, x, ledge.Top - 1, i == 0 ? 3 : i == ledge.Width - 1 ? 5 : 4, 0);
                if (i > 0 && i < ledge.Width - 1 && _random.Chance(.6f))
                    Stamp(_detail, x, ledge.Top - 2, 1, 3);
                if (_random.Chance(.28f))
                    Stamp(_detail, x, ledge.Top, _random.Range(5, 7), _random.Range(8, 10));
            }
            var platform = Block("One-way ledge", new Vector2(ledge.CenterX, ledge.TopY - .11f),
                new Vector2(ledge.Width * TileSize, .22f));
            platform.gameObject.AddComponent<PlatformEffector2D>().useOneWay = true;
            platform.usedByEffector = true;
        }

        void DressRoom()
        {
            if (Room.Kind == RoomKind.Start)
            {
                DressSpawn();
                return;
            }

            for (int i = 0; i < 11; i++)
            {
                int x = _random.Range(-21, 22);
                Stamp(_detail, x, FloorRow + 1, _random.Range(5, 7), _random.Range(8, 10));
            }

            int chain = Room.Kind == RoomKind.Boss ? 8 : 4;
            Chain(-15, chain);
            Chain(15, chain - 1);
            Chain(Room.Kind == RoomKind.Item ? 7 : -4, 3);

            for (int i = 0; i < 25; i++)
            {
                var position = new Vector2(_random.Range(-10f, 10f), _random.Range(-3.5f, 3.8f));
                float size = _random.Range(.025f, .085f);
                Draw(Root, "Airborne spore", _art.GetTile(1, 10).sprite, position, Vector2.one * size,
                    new Color(_accent.r, _accent.g, _accent.b, _random.Range(.18f, .55f)), -9);
            }

            switch (Room.Kind)
            {
                case RoomKind.Item:
                    Shrine(3.75f, 1.8f);
                    Light(new Vector2(3.75f, -2.9f), 5.8f);
                    break;
                case RoomKind.Shop:
                    Shrine(-2.5f, 1.15f);
                    Shrine(1.5f, 1.15f);
                    Light(new Vector2(-.5f, -3f), 6.3f);
                    break;
                case RoomKind.Secret:
                    for (int x = -19; x <= 19; x += 2)
                        Stamp(_detail, x, FloorRow + 1, 6, 9);
                    Shrine(5.25f, 1.6f);
                    Light(new Vector2(5.25f, -2.8f), 7.5f);
                    break;
                case RoomKind.Boss:
                    Shrine(-4f, 1.55f);
                    Shrine(4f, 1.55f);
                    Draw(Root, "Choir effigy", _art.Shrine, new Vector2(0, FloorY),
                        new Vector2(4f, 6f), new Color(.63f, .33f, .43f, .58f), -7);
                    Light(new Vector2(0, -.65f), 10f);
                    break;
                case RoomKind.Passage:
                    break;
                default:
                    Light(new Vector2(-5.3f, -2f), 4.6f);
                    Light(new Vector2(5.8f, -2.8f), 4.1f);
                    break;
            }
        }

        void DressSpawn()
        {
            // A lowering chain marks where the knight entered from the surface.
            for (int y = 8; y >= -5; y--)
                Stamp(_detail, -21, y, 4, y == 8 ? 8 : y == -5 ? 10 : 9);

            Stamp(_detail, -18, FloorRow + 1, 3, 9);
            Stamp(_detail, 12, FloorRow + 1, 5, 8);
            Stamp(_detail, 17, FloorRow + 1, 5, 9);
            Stamp(_detail, 19, FloorRow + 1, 6, 9);
        }

        void Shrine(float x, float height)
        {
            Draw(Root, "Stone effigy", _art.Shrine, new Vector2(x, FloorY),
                new Vector2(height * 2 / 3, height), Color.Lerp(Color.white, _accent, .36f), -4);
        }

        void Chain(int x, int length)
        {
            for (int i = 0; i < length; i++)
                Stamp(_detail, x, CeilingRow - i - 1, 4, i == 0 ? 8 : i == length - 1 ? 10 : 9);
        }

        void Light(Vector2 point, float size)
        {
            Draw(Root, "Bioluminescence", _art.Glow, point, Vector2.one * size,
                new Color(_accent.r, _accent.g, _accent.b, .32f), -8);
        }

        Tilemap MakeTilemap(string name, int order, Color tint)
        {
            var go = new GameObject(name);
            go.transform.SetParent(Root, false);
            var map = go.AddComponent<Tilemap>();
            map.color = tint;
            go.AddComponent<TilemapRenderer>().sortingOrder = order;
            return map;
        }

        void Stamp(Tilemap map, int x, int y, int column, int row)
            => map.SetTile(new Vector3Int(x, y, 0), _art.GetTile(column, row));

        BoxCollider2D Block(string name, Vector2 center, Vector2 size)
        {
            var collider = new GameObject(name).AddComponent<BoxCollider2D>();
            collider.transform.SetParent(Root, false);
            collider.transform.localPosition = center;
            collider.size = size;
            return collider;
        }

        static Color RoomTint(RoomKind kind) => kind switch
        {
            RoomKind.Start => new Color(.77f, .75f, .86f),
            RoomKind.Item => new Color(.76f, .82f, .98f),
            RoomKind.Shop => new Color(.98f, .81f, .68f),
            RoomKind.Secret => new Color(.77f, .65f, .94f),
            RoomKind.Boss => new Color(.95f, .61f, .67f),
            _ => new Color(.87f, .79f, .88f)
        };

        public static SpriteRenderer Draw(Transform parent, string name, Sprite sprite, Vector2 position,
            Vector2 size, Color color, int order)
        {
            if (!sprite)
                return null;
            var view = new GameObject(name).AddComponent<SpriteRenderer>();
            view.transform.SetParent(parent, false);
            view.transform.localPosition = position;
            view.transform.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1);
            view.sprite = sprite;
            view.color = color;
            view.sortingOrder = order;
            return view;
        }

        public sealed class DoorView
        {
            readonly Transform _frame;
            readonly Transform _seal;
            readonly SpriteRenderer _light;
            readonly Color _accent;

            public RoomSide Side { get; }
            public FloorPassage Passage { get; }
            public FloorRoom Destination { get; }
            public bool IsWallOpening => Passage?.UsesWallOpening == true;
            public Vector2 Position => DoorPosition(Side);
            public bool Visible => Passage == null || Passage.Revealed;

            public DoorView(FloorRoomView room, RoomSide side, FloorPassage passage)
            {
                Side = side;
                Passage = passage;
                Destination = passage?.Other(room.Room);
                if (IsWallOpening)
                    return;

                _accent = CavernArt.Accent(Destination?.Kind ?? RoomKind.Boss);
                var art = room._art;

                _frame = new GameObject(Destination?.Template.Name ?? "Descent").transform;
                _frame.SetParent(room.Root, false);
                _frame.localPosition = Position;
                Draw(_frame, "Threshold", art.GetTile(7, 2).sprite, new Vector2(0, .92f),
                    new Vector2(1.25f, 1.84f), new Color(.54f, .49f, .68f), -1);
                for (int y = 0; y < 4; y++)
                {
                    for (int s = -1; s <= 1; s += 2)
                        Draw(_frame, "Gate masonry", art.GetTile(1, 8).sprite, new Vector2(s * .76f, .25f + y * .43f),
                            new Vector2(.53f, .5f), new Color(.86f, .81f, .92f), 0);
                }
                Draw(_frame, "Lintel", art.GetTile(4, 0).sprite, new Vector2(0, 1.99f),
                    new Vector2(2.05f, .45f), new Color(.92f, .82f, .93f), 0);
                _light = Draw(_frame, "Gate signal", art.Gem(Destination?.Kind ?? RoomKind.Boss),
                    new Vector2(0, 2.23f), Vector2.one * .52f, _accent, 1);

                if (Destination?.Kind == RoomKind.Secret)
                {
                    _seal = new GameObject("Brittle fungal seam").transform;
                    _seal.SetParent(room.Root, false);
                    _seal.localPosition = Position;
                    for (int y = 0; y < 4; y++)
                    {
                        for (int x = -1; x <= 1; x++)
                            Draw(_seal, "Calcified rock", art.GetTile(1 + (x + y + 3) % 3, 2).sprite,
                                new Vector2(x * .5f, .25f + y * .5f), Vector2.one * .5f,
                                new Color(.65f, .56f, .79f), 1);
                    }
                    Draw(_seal, "Spores in the crack", art.GetTile(5, 9).sprite, new Vector2(.25f, .32f),
                        Vector2.one * .55f, new Color(.76f, .68f, .86f), 2);
                }
            }

            public bool IsNear(Vector2 player)
            {
                return !IsWallOpening && Mathf.Abs(player.x - Position.x) <= 1.12f &&
                    Mathf.Abs(player.y - (Position.y + .58f)) <= .68f;
            }

            public bool CrossedOpening(Vector2 player) =>
                IsWallOpening && player.y >= FloorY && player.y < WallOpeningTopRow * TileSize &&
                (Side == RoomSide.East ? player.x >= WallExitX : player.x <= -WallExitX);

            public void Refresh(bool unlocked)
            {
                if (IsWallOpening)
                    return;

                _frame.gameObject.SetActive(Visible);
                if (_seal)
                    _seal.gameObject.SetActive(!Visible);
                _light.color = unlocked ? _accent : new Color(.55f, .36f, .42f);
            }
        }
    }
}
