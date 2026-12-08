using UnityEngine;

namespace Abyss.Rooms
{
    public enum RoomKind { Start, Combat, Item, Shop, Secret, Boss, Passage }

    // Ledges are expressed in half-unit tiles: left edge, walkable top, then width.
    public readonly struct RoomLedge
    {
        public readonly int Left;
        public readonly int Top;
        public readonly int Width;

        public RoomLedge(int left, int top, int width)
        {
            Left = left;
            Top = top;
            Width = width;
        }

        public RoomLedge Mirrored() => new RoomLedge(-Left - Width, Top, Width);
        public float CenterX => (Left + Width * .5f) * FloorRoomView.TileSize;
        public float TopY => Top * FloorRoomView.TileSize;
    }

    public sealed class RoomTemplate
    {
        public string Name { get; }
        public RoomLedge[] Ledges { get; }

        RoomTemplate(string name, params RoomLedge[] ledges)
        {
            Name = name;
            Ledges = ledges;
        }

        public static readonly RoomTemplate Start = new RoomTemplate("The Breach",
            new RoomLedge(-10, -6, 5), new RoomLedge(-4, -4, 5),
            new RoomLedge(2, -2, 6), new RoomLedge(9, -5, 6));
        public static readonly RoomTemplate Passage = new RoomTemplate("The Descent",
            new RoomLedge(-11, -6, 5), new RoomLedge(-3, -4, 7), new RoomLedge(8, -6, 6));
        public static readonly RoomTemplate Item = new RoomTemplate("Spore Reliquary",
            new RoomLedge(-10, -5, 4), new RoomLedge(-3, -5, 6), new RoomLedge(6, -5, 4));
        public static readonly RoomTemplate Shop = new RoomTemplate("The Shard Exchange",
            new RoomLedge(-13, -5, 5), new RoomLedge(8, -5, 5));
        public static readonly RoomTemplate Secret = new RoomTemplate("The Veiled Nest",
            new RoomLedge(-12, -5, 4), new RoomLedge(-8, -3, 4), new RoomLedge(5, -5, 5));
        public static readonly RoomTemplate Boss = new RoomTemplate("Choir Mother’s Hollow",
            new RoomLedge(-17, -5, 5), new RoomLedge(12, -5, 5));

        public static readonly RoomTemplate[] Combat =
        {
            new RoomTemplate("Moss Steps", new RoomLedge(-16, -5, 5), new RoomLedge(-11, -3, 4),
                new RoomLedge(-7, 0, 5), new RoomLedge(6, -5, 8)),
            new RoomTemplate("Broken Nave", new RoomLedge(-17, -5, 6), new RoomLedge(-12, -2, 5),
                new RoomLedge(1, -5, 6), new RoomLedge(8, -2, 7)),
            new RoomTemplate("Fungal Rise", new RoomLedge(-15, -5, 5), new RoomLedge(-10, -3, 5),
                new RoomLedge(3, -5, 5), new RoomLedge(8, -2, 5), new RoomLedge(13, 0, 4)),
            new RoomTemplate("Sunken Choir", new RoomLedge(-16, -5, 5), new RoomLedge(-13, -2, 5),
                new RoomLedge(6, -2, 5), new RoomLedge(10, -5, 7)),
            new RoomTemplate("Root Bridge", new RoomLedge(-15, -5, 6), new RoomLedge(-9, -2, 6),
                new RoomLedge(-3, 0, 7), new RoomLedge(4, -3, 6), new RoomLedge(10, -5, 5)),
            new RoomTemplate("Spore Gallery", new RoomLedge(-17, -5, 7), new RoomLedge(-8, -3, 5),
                new RoomLedge(2, -5, 5), new RoomLedge(7, -2, 4), new RoomLedge(11, -5, 6))
        };

        public static RoomTemplate For(RoomKind kind) => kind switch
        {
            RoomKind.Start => Start,
            RoomKind.Item => Item,
            RoomKind.Shop => Shop,
            RoomKind.Secret => Secret,
            RoomKind.Boss => Boss,
            _ => throw new System.ArgumentOutOfRangeException(nameof(kind))
        };
    }
}
