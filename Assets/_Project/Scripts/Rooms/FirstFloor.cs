using System;
using System.Collections.Generic;
using Abyss.Core;
using UnityEngine;

namespace Abyss.Rooms
{
    public enum RoomSide { West, North, East, South }

    public sealed class FirstFloor
    {
        public const string Name = "Sporebound Caverns";

        readonly List<FloorRoom> _rooms = new List<FloorRoom>();
        readonly Dictionary<Vector2Int, FloorRoom> _positions = new Dictionary<Vector2Int, FloorRoom>();

        public IReadOnlyList<FloorRoom> Rooms => _rooms;
        public FloorRoom Start => _rooms[0];

        public FirstFloor(int seed, bool spawnAreaOnly = false)
        {
            var random = new RunRandom(seed);
            if (spawnAreaOnly)
            {
                var breach = Add(Vector2Int.zero, RoomKind.Start, RoomTemplate.Start, random);
                var descent = Add(Vector2Int.right, RoomKind.Passage, RoomTemplate.Passage, random);
                Link(breach, RoomSide.East, descent);
                return;
            }

            var templates = new List<RoomTemplate>(RoomTemplate.Combat);
            random.Shuffle(templates);

            var start = Add(Vector2Int.zero, RoomKind.Start, RoomTemplate.Start, random);
            var route = new[] { RoomKind.Combat, RoomKind.Item, RoomKind.Combat, RoomKind.Combat, RoomKind.Boss };
            int bend = random.Range(1, route.Length - 1);
            var vertical = random.Chance(.5f) ? RoomSide.North : RoomSide.South;
            var combat = new List<FloorRoom>();
            var current = start;
            for (int i = 0; i < route.Length; i++)
            {
                var side = i == bend ? vertical : RoomSide.East;
                var kind = route[i];
                var template = kind == RoomKind.Combat ? templates[combat.Count] : RoomTemplate.For(kind);
                var next = Add(current.Position + Offset(side), kind, template, random);
                Link(current, side, next);
                if (kind == RoomKind.Combat)
                    combat.Add(next);
                current = next;
            }

            AddBranch(RoomKind.Shop, combat, random);
            AddBranch(RoomKind.Secret, combat, random);
        }

        FloorRoom Add(Vector2Int position, RoomKind kind, RoomTemplate template, RunRandom random)
        {
            var room = new FloorRoom(position, kind, template, kind == RoomKind.Combat && random.Chance(.5f),
                random.Range(0, int.MaxValue));
            _positions.Add(position, room);
            _rooms.Add(room);
            return room;
        }

        void AddBranch(RoomKind kind, List<FloorRoom> hosts, RunRandom random)
        {
            var candidates = new List<(FloorRoom room, RoomSide side)>();
            foreach (var host in hosts)
            {
                foreach (var side in new[] { RoomSide.North, RoomSide.South })
                    if (!_positions.ContainsKey(host.Position + Offset(side)))
                        candidates.Add((host, side));
            }

            var (room, direction) = random.Pick(candidates);
            var branch = Add(room.Position + Offset(direction), kind, RoomTemplate.For(kind), random);
            Link(room, direction, branch);
            hosts.Remove(room);
        }

        static void Link(FloorRoom from, RoomSide side, FloorRoom to)
        {
            var passage = new FloorPassage(from, side, to);
            from.Passages.Add(side, passage);
            to.Passages.Add(Opposite(side), passage);
        }

        public static RoomSide Opposite(RoomSide side) => (RoomSide)(((int)side + 2) % 4);

        static Vector2Int Offset(RoomSide side) => side switch
        {
            RoomSide.West => Vector2Int.left,
            RoomSide.North => Vector2Int.up,
            RoomSide.East => Vector2Int.right,
            RoomSide.South => Vector2Int.down,
            _ => throw new ArgumentOutOfRangeException(nameof(side))
        };
    }

    public sealed class FloorRoom
    {
        public Vector2Int Position { get; }
        public RoomKind Kind { get; }
        public RoomTemplate Template { get; }
        public bool Mirrored { get; }
        public int RoomSeed { get; }
        public bool Visited { get; set; }
        public Dictionary<RoomSide, FloorPassage> Passages { get; } = new Dictionary<RoomSide, FloorPassage>();

        public FloorRoom(Vector2Int position, RoomKind kind, RoomTemplate template, bool mirrored, int roomSeed)
        {
            Position = position;
            Kind = kind;
            Template = template;
            Mirrored = mirrored;
            RoomSeed = roomSeed;
        }
    }

    public sealed class FloorPassage
    {
        public FloorRoom From { get; }
        public FloorRoom To { get; }
        public RoomSide FromSide { get; }
        public bool Revealed { get; set; }
        public bool UsesWallOpening => To.Kind == RoomKind.Passage;

        public FloorPassage(FloorRoom from, RoomSide fromSide, FloorRoom to)
        {
            From = from;
            FromSide = fromSide;
            To = to;
            Revealed = to.Kind != RoomKind.Secret;
        }

        public FloorRoom Other(FloorRoom room) => room == From ? To : From;
    }
}
