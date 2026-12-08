using System;
using System.Collections.Generic;
using Abyss.Core;
using Abyss.Enemies;
using Abyss.Player;
using Abyss.Rooms;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Abyss
{
    public enum RunState { Title, Playing, Dead, Victory, Paused }

    public class AbyssGame : MonoBehaviour
    {
        [SerializeField] bool spawnAreaOnly;
        [SerializeField] Texture2D cavernTiles;
        [SerializeField] Texture2D cavernBackdrop;
        [SerializeField] Texture2D cavernPillars;
        [SerializeField] Sprite[] playerIdle;
        [SerializeField] Sprite[] playerRun;
        [SerializeField] Sprite[] playerJump;

        public static AbyssGame Instance { get; private set; }
        public static RunState State { get; private set; } = RunState.Title;
        public AbyssPlayer Player { get; private set; }
        public int Seed { get; private set; }
        internal bool SpawnAreaOnly => spawnAreaOnly;

        readonly Dictionary<FloorRoom, FloorRoomView> _views = new Dictionary<FloorRoom, FloorRoomView>();
        readonly Dictionary<FloorRoom, ItemId> _rewards = new Dictionary<FloorRoom, ItemId>();
        FirstFloor _floor;
        FloorRoomView _room;
        CavernArt _art;
        Transform _world;
        Camera _camera;
        AudioSource _audio;
        string _toast = "", _seedEntry = "";
        float _toastUntil;
        bool _showCodex;
        GUIStyle _title, _label, _small, _button;
        Texture2D _white;

        void Awake()
        {
            Instance = this;
            State = RunState.Title;
            Application.targetFrameRate = 60;
            _art = new CavernArt(cavernTiles, cavernBackdrop, cavernPillars);
            _camera = Camera.main;
            if (!_camera)
            {
                var cameraObject = new GameObject("Abyss Camera");
                cameraObject.tag = "MainCamera";
                _camera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }
            _camera.orthographic = true;
            _camera.backgroundColor = new Color(.045f, .035f, .065f);
            _camera.transform.position = new Vector3(0, 0, -10);

            if (spawnAreaOnly)
            {
                NewRun();
                return;
            }

            _audio = gameObject.AddComponent<AudioSource>();
            _audio.clip = MakeTone();
            _audio.loop = true;
            _audio.volume = .45f;
            _audio.Play();
        }

        void Update()
        {
            _camera.orthographicSize = Mathf.Max(6.65f, 12f / _camera.aspect);
            if (spawnAreaOnly)
                return;

            var keys = Keyboard.current;
            if (keys == null)
                return;

            if (State == RunState.Playing || State == RunState.Paused)
            {
                if (keys.escapeKey.wasPressedThisFrame)
                    Pause(State == RunState.Playing);
                if (keys.tabKey.wasPressedThisFrame)
                    _showCodex = !_showCodex;
            }
            else if ((State == RunState.Dead || State == RunState.Victory) && keys.rKey.wasPressedThisFrame)
            {
                State = RunState.Title;
            }
        }

        void FixedUpdate()
        {
            if (State != RunState.Playing || _room == null || !_room.Cleared)
                return;

            foreach (var exit in _room.Doors)
            {
                if (!exit.CrossedOpening(Player.transform.position))
                    continue;

                OpenRoom(exit.Destination, FirstFloor.Opposite(exit.Side));
                return;
            }
        }

        void Pause(bool paused)
        {
            State = paused ? RunState.Paused : RunState.Playing;
            Time.timeScale = paused ? 0 : 1;
        }

        public void NewRun(int? seed = null)
        {
            Time.timeScale = 1;
            Seed = spawnAreaOnly ? 0 : seed ?? (Environment.TickCount & 0x7fffffff);
            _floor = new FirstFloor(Seed, spawnAreaOnly);
            if (_world)
            {
                _world.gameObject.SetActive(false);
                Destroy(_world.gameObject);
            }
            _world = new GameObject("Run World").transform;
            _room = null;
            _views.Clear();
            _rewards.Clear();
            _showCodex = false;

            if (spawnAreaOnly)
            {
                Player = MakePlayer();
                State = RunState.Playing;
                OpenRoom(_floor.Start);
                return;
            }

            var rewards = new List<ItemId>((ItemId[])Enum.GetValues(typeof(ItemId)));
            new RunRandom(Seed ^ 0x6982379).Shuffle(rewards);
            foreach (var room in _floor.Rooms)
                if (room.Kind is RoomKind.Item or RoomKind.Shop or RoomKind.Secret or RoomKind.Boss)
                    _rewards.Add(room, rewards[_rewards.Count]);

            Player = MakePlayer();
            State = RunState.Playing;
            OpenRoom(_floor.Start);
            Toast("Explore the caverns. Press E at a gate to travel.", 4f);
            Log.Info(LogCategory.Run, $"New run seed {Seed}");
        }

        AbyssPlayer MakePlayer()
        {
            var player = new GameObject("The Immune");
            player.transform.SetParent(_world, false);
            var capsule = player.AddComponent<CapsuleCollider2D>();
            capsule.size = new Vector2(.72f, 1.15f);
            var body = player.AddComponent<Rigidbody2D>();
            var movement = player.AddComponent<AbyssPlayer>();

            if (playerIdle is { Length: > 0 } && playerRun is { Length: > 0 } && playerJump is { Length: > 0 })
            {
                var visual = new GameObject("Knight sprites");
                visual.transform.SetParent(player.transform, false);
                visual.AddComponent<KnightPlayerView>().Bind(movement, body, capsule.size.y * -.5f,
                    playerIdle, playerRun, playerJump);
            }
            else
            {
                var renderer = player.AddComponent<SpriteRenderer>();
                renderer.sprite = AbyssArt.Player;
                renderer.sortingOrder = 5;
            }

            movement.Begin();
            return movement;
        }

        void OpenRoom(FloorRoom destination, RoomSide? entrance = null)
        {
            if (_room != null)
                _room.Root.gameObject.SetActive(false);

            if (!_views.TryGetValue(destination, out _room))
            {
                _room = new FloorRoomView(_world, destination, _art);
                _views.Add(destination, _room);
                PopulateRoom(_room);
            }

            destination.Visited = true;
            _room.Root.gameObject.SetActive(true);
            _room.RefreshDoors();
            Player.Arrive(entrance.HasValue
                ? _room.Arrival(entrance.Value)
                : new Vector2(-7.5f, FloorRoomView.FloorY + .62f));
            _toastUntil = 0;
            Log.Info(LogCategory.Rooms, $"{destination.Template.Name} at {destination.Position}");
        }

        void PopulateRoom(FloorRoomView view)
        {
            var room = view.Room;
            switch (room.Kind)
            {
                case RoomKind.Combat:
                    var random = new RunRandom(room.RoomSeed ^ 0x32715);
                    view.EnemiesRemaining = room.Position.x <= 1 ? 2 : random.Range(2, 4);
                    for (int i = 0; i < view.EnemiesRemaining; i++)
                    {
                        float x = view.EnemiesRemaining == 2 ? -4.6f + 9.2f * i : -5.6f + 5.6f * i;
                        if (view.Room.Passages.ContainsKey(RoomSide.South) && i == 1)
                            x += 1.1f;
                        SpawnEnemy(view.Root, (EnemyKind)random.Range(0, 3),
                            new Vector2(x + random.Range(-.35f, .35f), FloorRoomView.FloorY + .54f));
                    }
                    break;
                case RoomKind.Boss:
                    view.EnemiesRemaining = 1;
                    var boss = Prop(view.Root, "The Choir Mother", AbyssArt.Boss,
                        new Vector2(4.75f, FloorRoomView.FloorY + 1.15f), 1.15f, Color.white);
                    var bossBody = boss.AddComponent<Rigidbody2D>();
                    bossBody.gravityScale = 3;
                    bossBody.freezeRotation = true;
                    boss.AddComponent<CapsuleCollider2D>().size = new Vector2(1.8f, 1.8f);
                    boss.AddComponent<AbyssBoss>().Init(this);
                    break;
                case RoomKind.Item:
                    view.Pickup = SpawnPickup(view.Root, _rewards[room], 3.75f, room.Kind);
                    break;
                case RoomKind.Shop:
                    view.Pickup = SpawnPickup(view.Root, _rewards[room], -.5f, room.Kind);
                    break;
                case RoomKind.Secret:
                    view.Pickup = SpawnPickup(view.Root, _rewards[room], 5.25f, room.Kind);
                    break;
            }
        }

        void SpawnEnemy(Transform parent, EnemyKind kind, Vector2 position)
        {
            var sprite = kind switch
            {
                EnemyKind.Mycelium => AbyssArt.Fungus,
                EnemyKind.FungalWarden => AbyssArt.Shade,
                _ => AbyssArt.Stalker
            };
            var enemy = Prop(parent, kind.ToString(), sprite, position, 1, Color.white);
            var body = enemy.AddComponent<Rigidbody2D>();
            body.gravityScale = 3;
            body.freezeRotation = true;
            enemy.AddComponent<CapsuleCollider2D>().size = new Vector2(.85f, .85f);
            enemy.AddComponent<AbyssEnemy>().Init(kind, this);
        }

        ItemPickup SpawnPickup(Transform parent, ItemId id, float x, RoomKind kind)
        {
            bool shop = kind == RoomKind.Shop;
            var go = Prop(parent, ItemBook.Name(id), _art.Gem(kind), new Vector2(x, FloorRoomView.FloorY + .68f),
                1.45f, CavernArt.Accent(kind), 3);
            var trigger = go.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = .57f;
            var pickup = go.AddComponent<ItemPickup>();
            pickup.Init(id, shop ? 2 : 0);
            return pickup;
        }

        FloorRoomView.DoorView NearbyDoor(Vector2 position)
        {
            foreach (var door in _room.Doors)
                if (door.Visible && door.IsNear(position))
                    return door;
            return null;
        }

        public void Interact(AbyssPlayer player)
        {
            if (State != RunState.Playing)
                return;
            var door = NearbyDoor(player.transform.position);
            if (door != null)
            {
                if (!_room.Cleared)
                    Toast("Defeat the enemies to unseal this gate.", 1.5f);
                else if (door.Destination == null)
                    EndRun(true);
                else
                {
                    OpenRoom(door.Destination, FirstFloor.Opposite(door.Side));
                    Tone(330, .12f);
                }
            }
            else if (_room.Pickup && _room.Pickup.Cost > 0 &&
                Vector2.Distance(player.transform.position, _room.Pickup.transform.position) <= 1.65f)
            {
                CollectItem(_room.Pickup);
            }
        }

        public void CollectItem(ItemPickup pickup)
        {
            if (State != RunState.Playing || _room.Pickup != pickup)
                return;
            if (!Player.Spend(pickup.Cost))
            {
                Toast("Two shards required.", 1.4f);
                return;
            }

            _room.Pickup = null;
            Destroy(pickup.gameObject);
            Toast(ItemBook.Name(pickup.Item) + "  /  " + ItemBook.Effect(pickup.Item), 3.4f);
            Player.Give(pickup.Item);
            Tone(420, .13f);
        }

        public void OnItemGained(ItemId id)
        {
            if (Player.Has(ItemId.RottingFang) && Player.Has(ItemId.SporeBurst))
                Toast("SYNERGY   Infected strikes release spore bursts.", 2.5f);
            else if (Player.Has(ItemId.HollowBones) && Player.Has(ItemId.LarvalWings) && Player.Has(ItemId.Bloodstep))
                Toast("THE ACROBAT   Jump, dash and steer through the air.", 2.6f);
            else if (Player.Has(ItemId.AbyssalWeight) && Player.Has(ItemId.GroundPound))
                Toast("THE COLOSSUS   Plunge into broad shockwaves.", 2.6f);
        }

        public void EnemyKilled(Vector3 position)
        {
            _room.EnemiesRemaining--;
            Player.AddCoins(1);
            if (_room.Cleared)
            {
                _room.RefreshDoors();
                Toast("The room falls quiet. Its gates open.", 1.8f);
                Tone(270, .2f);
            }
        }

        public void BossDefeated()
        {
            if (_room.Cleared)
                return;
            _room.EnemiesRemaining = 0;
            _room.RefreshDoors();
            _room.Pickup = SpawnPickup(_room.Root, _rewards[_room.Room], 0, RoomKind.Boss);
            Toast("The Choir falls silent. The descent is open.", 3.2f);
            Tone(620, .7f);
        }

        public void EndRun(bool victory)
        {
            State = victory ? RunState.Victory : RunState.Dead;
        }

        public void TrySecretAttack(Vector2 center, float reach)
        {
            foreach (var door in _room.Doors)
            {
                if (door.Visible || Vector2.Distance(door.Position + Vector2.up * .7f, center) > reach)
                    continue;

                door.Passage.Revealed = true;
                _room.RefreshDoors();
                Fx(door.Position + Vector2.up, CavernArt.Accent(RoomKind.Secret), .45f);
                Toast("The rock gives way to a veiled passage.", 2.3f);
                Tone(510, .22f);
                return;
            }
        }

        public void DamageEnemies(Vector2 center, float radius, float damage)
        {
            foreach (var enemy in FindObjectsByType<AbyssEnemy>())
                if (Vector2.Distance(center, enemy.transform.position) < radius)
                    enemy.Hit(damage);
        }

        public void SpawnSpore(Vector3 position, float damage, bool hazard = false)
        {
            var tint = hazard ? new Color(.94f, .44f, .52f) : new Color(.58f, .88f, .54f);
            var spore = Prop(_room.Root, "Falling spore", AbyssArt.Orb, position, 1, tint, 4);
            spore.AddComponent<CircleCollider2D>().isTrigger = true;
            spore.AddComponent<Rigidbody2D>().gravityScale = .4f;
            spore.AddComponent<Spore>().Init(damage, hazard);
            Destroy(spore, 4f);
        }

        public void Fx(Vector3 position, Color color, float duration)
        {
            var mote = Prop(_room.Root, "Spore motes", AbyssArt.Orb, position, .6f, color, 7);
            Destroy(mote, duration);
        }

        public void Toast(string message, float seconds)
        {
            _toast = message;
            _toastUntil = Time.time + seconds;
        }

        static GameObject Prop(Transform parent, string name, Sprite sprite, Vector2 position, float scale,
            Color color, int order = 0)
        {
            return FloorRoomView.Draw(parent, name, sprite, position, (Vector2)sprite.bounds.size * scale,
                color, order).gameObject;
        }

        void OnGUI()
        {
            if (spawnAreaOnly)
                return;

            InitStyles();
            switch (State)
            {
                case RunState.Title: DrawTitle(); break;
                case RunState.Playing:
                case RunState.Paused: DrawHud(); break;
                case RunState.Dead: DrawEnd(false); break;
                case RunState.Victory: DrawEnd(true); break;
            }
        }

        void InitStyles()
        {
            if (_title != null)
                return;
            _title = Center(48, new Color(.82f, .88f, .77f));
            _title.fontStyle = FontStyle.Bold;
            _label = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
            _label.normal.textColor = new Color(.85f, .84f, .76f);
            _small = new GUIStyle(GUI.skin.label) { fontSize = 14 };
            _small.normal.textColor = new Color(.72f, .75f, .71f);
            _button = new GUIStyle(GUI.skin.button) { fontSize = 20, fontStyle = FontStyle.Bold };
            _button.normal.textColor = new Color(.9f, .88f, .75f);
        }

        void DrawTitle()
        {
            Box(new Rect(0, 0, Screen.width, Screen.height), new Color(.03f, .035f, .055f, .97f));
            GUI.Label(new Rect(0, Screen.height * .16f, Screen.width, 70), "IN THE ABYSS", _title);
            GUI.Label(new Rect(0, Screen.height * .16f + 65, Screen.width, 36),
                "Depth I  /  " + FirstFloor.Name, Center(19, CavernArt.Accent(RoomKind.Start)));
            GUI.Label(new Rect(0, Screen.height * .42f, Screen.width, 68),
                "The fungus has swallowed the world. You alone are immune.", Center(17, Color.white));
            GUI.Label(new Rect(Screen.width / 2 - 160, Screen.height * .59f, 320, 30),
                "RUN SEED  (leave blank for random)", Center(13, new Color(.64f, .7f, .65f)));
            _seedEntry = GUI.TextField(new Rect(Screen.width / 2 - 110, Screen.height * .64f, 220, 34),
                _seedEntry, 12, Center(17, Color.white));
            if (GUI.Button(new Rect(Screen.width / 2 - 130, Screen.height * .72f, 260, 55), "DESCEND", _button)
                || Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Return)
                NewRun(int.TryParse(_seedEntry, out int seed) ? seed : (int?)null);

            GUI.Label(new Rect(0, Screen.height - 60, Screen.width, 30),
                "A / D  MOVE      SPACE  JUMP      J  ATTACK      SHIFT  DASH      E  INTERACT",
                Center(13, new Color(.62f, .68f, .67f)));
        }

        void DrawHud()
        {
            Box(new Rect(18, 16, 275, 96), new Color(.035f, .035f, .05f, .88f));
            GUI.Label(new Rect(30, 23, 252, 29), _room.Room.Template.Name, _label);
            string hearts = new string('♥', Mathf.Max(0, Player.Health)) +
                new string('♡', Mathf.Max(0, Player.MaxHealth - Player.Health));
            GUI.Label(new Rect(30, 52, 250, 25), "VITALITY   " + hearts,
                new GUIStyle(_small) { normal = { textColor = new Color(.96f, .54f, .57f) } });
            GUI.Label(new Rect(30, 78, 250, 25), $"SHARDS  {Player.Coins}     SEED  {Seed}", _small);

            DrawMap();
            if (!_room.Cleared && _room.Room.Kind == RoomKind.Boss)
            {
                var boss = FindAnyObjectByType<AbyssBoss>();
                GUI.Label(new Rect(Screen.width / 2 - 170, 23, 340, 29), "THE CHOIR MOTHER",
                    Center(16, CavernArt.Accent(RoomKind.Boss)));
                Box(new Rect(Screen.width / 2 - 135, 56, 270, 7), new Color(.18f, .09f, .15f));
                if (boss)
                    Box(new Rect(Screen.width / 2 - 135, 56, 270f * boss.Health / boss.MaxHealth, 7),
                        CavernArt.Accent(RoomKind.Boss));
            }

            if (_toastUntil > Time.time)
                DrawMessage(Screen.height - 116, _toast, Color.white);

            var door = NearbyDoor(Player.transform.position);
            if (door != null)
            {
                string action = _room.Cleared
                    ? "E   " + (door.Destination?.Template.Name ?? "Descend")
                    : "Gate sealed   /   clear the room";
                DrawMessage(Screen.height - 58, action,
                    _room.Cleared ? CavernArt.Accent(door.Destination?.Kind ?? RoomKind.Boss) : new Color(.93f, .62f, .62f));
            }
            else if (_room.Pickup && _room.Pickup.Cost > 0 &&
                Vector2.Distance(Player.transform.position, _room.Pickup.transform.position) <= 1.65f)
            {
                DrawMessage(Screen.height - 58, $"E   Buy {ItemBook.Name(_room.Pickup.Item)}   /   2 shards",
                    CavernArt.Accent(RoomKind.Shop));
            }

            if (_showCodex)
                DrawCodex();
            if (State == RunState.Paused)
                DrawPause();
        }

        void DrawMap()
        {
            const float step = 25;
            const float node = 18;
            float left = Screen.width - 161;
            float top = 16;
            Box(new Rect(left - 12, top, 155, 158), new Color(.035f, .035f, .05f, .88f));
            GUI.Label(new Rect(left, top + 3, 115, 24), "DEPTH  I", _small);

            Vector2 Point(FloorRoom room) => new Vector2(left + 6 + room.Position.x * step, top + 77 - room.Position.y * 20);

            foreach (var room in _floor.Rooms)
            {
                if (!room.Visited)
                    continue;
                foreach (var passage in room.Passages.Values)
                {
                    if (!passage.Revealed || passage.To == room && passage.From.Visited)
                        continue;
                    var a = Point(passage.From);
                    var b = Point(passage.To);
                    Box(new Rect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y),
                        Mathf.Max(2, Mathf.Abs(b.x - a.x)), Mathf.Max(2, Mathf.Abs(b.y - a.y))),
                        new Color(.43f, .43f, .47f));
                }
            }
            foreach (var room in _floor.Rooms)
            {
                if (!room.Visited && !KnownNeighbor(room))
                    continue;
                var p = Point(room);
                var color = CavernArt.Accent(room.Kind);
                if (!room.Visited)
                    color = Color.Lerp(new Color(.18f, .17f, .22f), color, .35f);
                if (room == _room.Room)
                    Box(new Rect(p.x - node / 2 - 2, p.y - node / 2 - 2, node + 4, node + 4), Color.white);
                var square = new Rect(p.x - node / 2, p.y - node / 2, node, node);
                Box(square, color);
                string symbol = room.Kind switch
                {
                    RoomKind.Start => "S", RoomKind.Item => "I", RoomKind.Shop => "$",
                    RoomKind.Secret => "?", RoomKind.Boss => "B", _ => "·"
                };
                GUI.Label(square, symbol, Center(11, room.Visited ? new Color(.09f, .07f, .13f) : Color.white));
            }
            if (GUI.Button(new Rect(left - 5, top + 129, 140, 20), "CODEX  [TAB]"))
                _showCodex = !_showCodex;
        }

        static bool KnownNeighbor(FloorRoom room)
        {
            foreach (var passage in room.Passages.Values)
                if (passage.Revealed && passage.Other(room).Visited)
                    return true;
            return false;
        }

        void DrawMessage(float y, string message, Color color)
        {
            float width = Mathf.Min(650, Screen.width - 32);
            var rect = new Rect((Screen.width - width) / 2, y, width, 35);
            Box(rect, new Color(.035f, .035f, .05f, .9f));
            GUI.Label(rect, message, Center(16, color));
        }

        void DrawCodex()
        {
            float left = Screen.width - 344;
            Box(new Rect(left, 186, 326, Screen.height - 222), new Color(.045f, .04f, .06f, .96f));
            GUI.Label(new Rect(left + 17, 196, 285, 34), "FIELD NOTES", _label);
            int index = 0;
            foreach (var id in Player.Items)
            {
                GUI.Label(new Rect(left + 17, 234 + index * 69, 295, 27), ItemBook.Name(id), _label);
                GUI.Label(new Rect(left + 17, 261 + index * 69, 289, 40), ItemBook.Effect(id),
                    new GUIStyle(_small) { wordWrap = true });
                index++;
            }
            if (index == 0)
                GUI.Label(new Rect(left + 17, 234, 285, 40), "No memories gathered yet.", _small);
        }

        void DrawPause()
        {
            Box(new Rect(Screen.width / 2 - 210, Screen.height / 2 - 150, 420, 300),
                new Color(.035f, .035f, .055f, .96f));
            GUI.Label(new Rect(Screen.width / 2 - 180, Screen.height / 2 - 125, 360, 60),
                "DESCENT PAUSED", Center(30, Color.white));
            if (GUI.Button(new Rect(Screen.width / 2 - 125, Screen.height / 2 - 40, 250, 48), "RETURN", _button))
                Pause(false);
            if (GUI.Button(new Rect(Screen.width / 2 - 125, Screen.height / 2 + 25, 250, 48), "ABANDON RUN", _button))
            {
                Pause(false);
                State = RunState.Title;
            }
        }

        void DrawEnd(bool win)
        {
            Box(new Rect(0, 0, Screen.width, Screen.height), new Color(.025f, .03f, .045f, .94f));
            GUI.Label(new Rect(0, Screen.height * .25f, Screen.width, 80),
                win ? "THE CHOIR FALLS SILENT" : "THE SPORES CLAIM YOU",
                Center(42, win ? CavernArt.Accent(RoomKind.Start) : CavernArt.Accent(RoomKind.Boss)));
            GUI.Label(new Rect(0, Screen.height * .42f, Screen.width, 70),
                win ? "The Sporebound Caverns are clear." : "Every run ends. What you discovered remains.",
                Center(20, Color.white));
            if (GUI.Button(new Rect(Screen.width / 2 - 145, Screen.height * .62f, 290, 55), "DESCEND AGAIN", _button))
                State = RunState.Title;
            GUI.Label(new Rect(0, Screen.height * .75f, Screen.width, 30), "SEED  " + Seed,
                Center(15, new Color(.7f, .72f, .66f)));
        }

        void Box(Rect rect, Color color)
        {
            if (!_white)
            {
                _white = new Texture2D(1, 1);
                _white.SetPixel(0, 0, Color.white);
                _white.Apply();
            }
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, _white);
            GUI.color = previous;
        }

        static GUIStyle Center(int size, Color color) => new GUIStyle(GUI.skin.label)
        {
            fontSize = size,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            normal = { textColor = color }
        };

        AudioClip MakeTone()
        {
            int count = 44100 * 8;
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float time = i / 44100f;
                float swell = .65f + .35f * Mathf.Sin(2 * Mathf.PI * .25f * time);
                samples[i] = (Mathf.Sin(2 * Mathf.PI * 110 * time) + .35f * Mathf.Sin(2 * Mathf.PI * 55 * time)) * swell * .025f;
            }
            var clip = AudioClip.Create("Abyss hum", count, 1, 44100, false);
            clip.SetData(samples, 0);
            return clip;
        }

        void Tone(float hz, float seconds)
        {
            if (!_audio)
                return;

            int count = Mathf.Clamp((int)(44100 * seconds), 1, 44100);
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float time = i / 44100f;
                samples[i] = (Mathf.Sin(2 * Mathf.PI * hz * time) + .35f * Mathf.Sin(2 * Mathf.PI * hz * 1.51f * time))
                    * Mathf.Exp(-time * 14) * .13f;
            }
            var clip = AudioClip.Create("Spore tone", count, 1, 44100, false);
            clip.SetData(samples, 0);
            _audio.PlayOneShot(clip);
            Destroy(clip, seconds + .1f);
        }
    }

    public class Spore : MonoBehaviour
    {
        float _damage;
        bool _hazard;

        public void Init(float damage, bool hazard)
        {
            _damage = damage;
            _hazard = hazard;
        }

        void OnTriggerEnter2D(Collider2D collider)
        {
            if (AbyssGame.State != RunState.Playing)
                return;
            if (_hazard)
            {
                var player = collider.GetComponent<AbyssPlayer>();
                if (player)
                {
                    player.Hurt();
                    Destroy(gameObject);
                }
                return;
            }

            var enemy = collider.GetComponent<AbyssEnemy>();
            var boss = collider.GetComponent<AbyssBoss>();
            if (enemy)
                enemy.Hit(_damage, true);
            if (boss)
                boss.Hit(_damage);
            if (enemy || boss)
                Destroy(gameObject);
        }
    }

    public class ItemPickup : MonoBehaviour
    {
        public ItemId Item { get; private set; }
        public int Cost { get; private set; }

        public void Init(ItemId item, int cost)
        {
            Item = item;
            Cost = cost;
        }

        void OnTriggerEnter2D(Collider2D collider)
        {
            if (Cost == 0 && collider.GetComponent<AbyssPlayer>())
                AbyssGame.Instance.CollectItem(this);
        }
    }
}
