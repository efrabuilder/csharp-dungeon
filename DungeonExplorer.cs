// DungeonExplorer.cs — Efraín Rojas Artavia
// C# console dungeon crawler game

using System;
using System.Collections.Generic;
using System.Threading;

namespace DungeonExplorer
{
    // ── Enums ──────────────────────────────────────────────────────────────────
    enum Direction { North, South, East, West }
    enum ItemType  { Weapon, Armor, Potion, Gold }
    enum EnemyType { Goblin, Orc, Dragon, Skeleton }

    // ── Item ───────────────────────────────────────────────────────────────────
    class Item
    {
        public string   Name    { get; set; }
        public ItemType Type    { get; set; }
        public int      Value   { get; set; }
        public string   Emoji   { get; set; }

        public Item(string name, ItemType type, int value, string emoji)
        {
            Name = name; Type = type; Value = value; Emoji = emoji;
        }

        public override string ToString() => $"{Emoji} {Name} (+{Value})";
    }

    // ── Enemy ──────────────────────────────────────────────────────────────────
    class Enemy
    {
        public string    Name    { get; set; }
        public EnemyType Type    { get; set; }
        public int       HP      { get; set; }
        public int       MaxHP   { get; set; }
        public int       Attack  { get; set; }
        public int       Defense { get; set; }
        public int       GoldDrop { get; set; }
        public string    Emoji   { get; set; }

        public bool IsAlive => HP > 0;

        public Enemy(string name, EnemyType type, int hp, int atk, int def, int gold, string emoji)
        {
            Name = name; Type = type; HP = MaxHP = hp;
            Attack = atk; Defense = def; GoldDrop = gold; Emoji = emoji;
        }

        public int TakeDamage(int dmg)
        {
            int actual = Math.Max(1, dmg - Defense);
            HP = Math.Max(0, HP - actual);
            return actual;
        }
    }

    // ── Room ───────────────────────────────────────────────────────────────────
    class Room
    {
        public int    Id          { get; set; }
        public string Name        { get; set; }
        public string Description { get; set; }
        public Enemy  Enemy       { get; set; }
        public Item   Item        { get; set; }
        public bool   Visited     { get; set; }
        public Dictionary<Direction, int> Exits { get; set; } = new();

        public Room(int id, string name, string desc)
        {
            Id = id; Name = name; Description = desc;
        }
    }

    // ── Player ─────────────────────────────────────────────────────────────────
    class Player
    {
        public string       Name    { get; set; }
        public int          HP      { get; set; }
        public int          MaxHP   { get; set; }
        public int          Attack  { get; set; }
        public int          Defense { get; set; }
        public int          Gold    { get; set; }
        public int          Level   { get; set; } = 1;
        public int          XP      { get; set; } = 0;
        public int          XPNext  { get; set; } = 100;
        public List<Item>   Inventory { get; set; } = new();
        public Item         Weapon  { get; set; }
        public Item         Armor   { get; set; }

        public bool IsAlive => HP > 0;

        public Player(string name)
        {
            Name = name; HP = MaxHP = 100; Attack = 15; Defense = 5;
        }

        public void GainXP(int xp)
        {
            XP += xp;
            if (XP >= XPNext) LevelUp();
        }

        void LevelUp()
        {
            Level++;
            XP -= XPNext;
            XPNext = Level * 120;
            MaxHP += 20; HP = MaxHP;
            Attack += 5; Defense += 2;
            UI.Print($"\n⭐ LEVEL UP! You are now level {Level}!", ConsoleColor.Yellow);
            UI.Print($"   HP: {MaxHP} | ATK: {Attack} | DEF: {Defense}", ConsoleColor.Yellow);
        }

        public int AttackPower => Attack + (Weapon?.Value ?? 0);
        public int DefensePower => Defense + (Armor?.Value ?? 0);

        public void Equip(Item item)
        {
            if (item.Type == ItemType.Weapon) { Weapon = item; }
            else if (item.Type == ItemType.Armor) { Armor = item; }
        }
    }

    // ── UI Helper ──────────────────────────────────────────────────────────────
    static class UI
    {
        public static void Print(string msg, ConsoleColor color = ConsoleColor.White)
        {
            Console.ForegroundColor = color;
            Console.WriteLine(msg);
            Console.ResetColor();
        }

        public static void PrintSlow(string msg, ConsoleColor color = ConsoleColor.White, int delay = 20)
        {
            Console.ForegroundColor = color;
            foreach (char c in msg) { Console.Write(c); Thread.Sleep(delay); }
            Console.WriteLine();
            Console.ResetColor();
        }

        public static void Separator(char c = '─', int len = 50)
        {
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine(new string(c, len));
            Console.ResetColor();
        }

        public static void Header(string title)
        {
            Separator('═');
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"  {title}");
            Console.ResetColor();
            Separator('═');
        }

        public static string Prompt(string msg)
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.Write($"\n{msg} > ");
            Console.ResetColor();
            return Console.ReadLine()?.Trim().ToLower() ?? "";
        }
    }

    // ── Game ───────────────────────────────────────────────────────────────────
    class Game
    {
        Player               player;
        List<Room>           rooms   = new();
        int                  currentRoom = 0;
        Random               rng     = new();
        bool                 running = true;

        static readonly Enemy[] EnemyPool = {
            new("Goblin",   EnemyType.Goblin,   30, 8,  2, 15, "👺"),
            new("Skeleton", EnemyType.Skeleton, 40, 10, 3, 20, "💀"),
            new("Orc",      EnemyType.Orc,      60, 14, 5, 35, "👹"),
            new("Dragon",   EnemyType.Dragon,  120, 25, 8, 80, "🐉"),
        };

        static readonly Item[] ItemPool = {
            new("Iron Sword",   ItemType.Weapon, 10, "⚔️"),
            new("Steel Blade",  ItemType.Weapon, 18, "🗡️"),
            new("Leather Armor",ItemType.Armor,  8,  "🛡️"),
            new("Chain Mail",   ItemType.Armor,  15, "🪖"),
            new("Health Potion",ItemType.Potion, 40, "🧪"),
            new("Mega Potion",  ItemType.Potion, 80, "💊"),
            new("Gold Coins",   ItemType.Gold,   50, "💰"),
        };

        void BuildDungeon()
        {
            var roomDefs = new (string name, string desc)[] {
                ("Dungeon Entrance",  "A cold stone entrance. Torches flicker on the walls."),
                ("Dark Corridor",     "A narrow passage. You hear distant growls."),
                ("Treasure Chamber",  "Chests line the walls. But something guards them..."),
                ("Goblin Den",        "Bones litter the floor. A foul smell fills the air."),
                ("Ancient Library",   "Dusty tomes surround a crumbling altar."),
                ("Armory",            "Rusted weapons hang from the walls."),
                ("Throne Room",       "A massive throne sits empty. Or is it?"),
                ("Dragon's Lair",     "Scorched walls and piles of gold. The final challenge."),
            };

            for (int i = 0; i < roomDefs.Length; i++)
            {
                var r = new Room(i, roomDefs[i].name, roomDefs[i].desc);
                if (i > 0 && rng.Next(100) < 70)
                {
                    var e = EnemyPool[Math.Min(i / 2, EnemyPool.Length - 1)];
                    r.Enemy = new Enemy(e.Name, e.Type, e.MaxHP + rng.Next(10),
                                        e.Attack, e.Defense, e.GoldDrop, e.Emoji);
                }
                if (rng.Next(100) < 60)
                    r.Item = ItemPool[rng.Next(ItemPool.Length)];
                rooms.Add(r);
            }

            // Build exits
            for (int i = 0; i < rooms.Count - 1; i++)
            {
                rooms[i].Exits[Direction.North] = i + 1;
                rooms[i + 1].Exits[Direction.South] = i;
            }
            if (rooms.Count > 2) { rooms[0].Exits[Direction.East] = 2; rooms[2].Exits[Direction.West] = 0; }
        }

        void ShowStatus()
        {
            UI.Separator();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.Write($"  {player.Name} ");
            Console.ForegroundColor = ConsoleColor.White;
            Console.Write($"Lv.{player.Level} | ");
            Console.ForegroundColor = ConsoleColor.Red;
            Console.Write($"HP: {player.HP}/{player.MaxHP} | ");
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.Write($"💰 {player.Gold} | ");
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"XP: {player.XP}/{player.XPNext}");
            Console.ResetColor();
            if (player.Weapon != null) Console.WriteLine($"  {player.Weapon}  {player.Armor}");
            UI.Separator();
        }

        void ShowRoom()
        {
            var room = rooms[currentRoom];
            Console.Clear();
            ShowStatus();
            UI.Print($"\n📍 {room.Name}", ConsoleColor.Yellow);
            UI.Print($"   {room.Description}", ConsoleColor.Gray);

            if (room.Enemy != null && room.Enemy.IsAlive)
                UI.Print($"\n{room.Enemy.Emoji} A {room.Enemy.Name} blocks your path! (HP: {room.Enemy.HP}/{room.Enemy.MaxHP})", ConsoleColor.Red);

            if (room.Item != null)
                UI.Print($"\n📦 You see: {room.Item}", ConsoleColor.Green);

            Console.WriteLine("\nExits: " + string.Join(", ", room.Exits.Keys));
        }

        void Combat(Enemy enemy)
        {
            UI.Header($"⚔️  COMBAT: {enemy.Emoji} {enemy.Name}");
            Thread.Sleep(500);

            while (player.IsAlive && enemy.IsAlive)
            {
                // Player turn
                string action = UI.Prompt("[A]ttack | [P]otion | [R]un");
                if (action == "r") { UI.Print("You flee!", ConsoleColor.Yellow); return; }

                if (action == "p")
                {
                    var potion = player.Inventory.Find(i => i.Type == ItemType.Potion);
                    if (potion != null)
                    {
                        player.HP = Math.Min(player.MaxHP, player.HP + potion.Value);
                        player.Inventory.Remove(potion);
                        UI.Print($"🧪 Used {potion.Name}. HP: {player.HP}/{player.MaxHP}", ConsoleColor.Green);
                    }
                    else { UI.Print("No potions!", ConsoleColor.Red); }
                    continue;
                }

                // Attack
                int dmg = player.AttackPower + rng.Next(-3, 6);
                int dealt = enemy.TakeDamage(dmg);
                UI.Print($"⚔️  You hit {enemy.Name} for {dealt} damage! (Enemy HP: {enemy.HP})", ConsoleColor.Cyan);

                if (!enemy.IsAlive)
                {
                    UI.Print($"\n🏆 {enemy.Name} defeated!", ConsoleColor.Yellow);
                    player.Gold += enemy.GoldDrop;
                    player.GainXP(enemy.GoldDrop * 2);
                    UI.Print($"   +{enemy.GoldDrop} gold | +{enemy.GoldDrop * 2} XP", ConsoleColor.Yellow);
                    Thread.Sleep(1000);
                    return;
                }

                // Enemy turn
                int eDmg = Math.Max(1, enemy.Attack - player.DefensePower + rng.Next(-2, 4));
                player.HP -= eDmg;
                UI.Print($"{enemy.Emoji} {enemy.Name} hits you for {eDmg}! (Your HP: {player.HP})", ConsoleColor.Red);
                Thread.Sleep(300);
            }
        }

        void ProcessCommand(string cmd)
        {
            var room = rooms[currentRoom];

            if (cmd is "n" or "north") TryMove(Direction.North);
            else if (cmd is "s" or "south") TryMove(Direction.South);
            else if (cmd is "e" or "east") TryMove(Direction.East);
            else if (cmd is "w" or "west") TryMove(Direction.West);
            else if (cmd is "t" or "take") TakeItem(room);
            else if (cmd is "i" or "inventory") ShowInventory();
            else if (cmd is "l" or "look") ShowRoom();
            else if (cmd is "h" or "help") ShowHelp();
            else if (cmd is "q" or "quit") { running = false; }
            else UI.Print("Unknown command. Type 'help'.", ConsoleColor.DarkGray);
        }

        void TryMove(Direction dir)
        {
            var room = rooms[currentRoom];
            if (room.Enemy != null && room.Enemy.IsAlive)
            { UI.Print("You can't leave — an enemy blocks the way!", ConsoleColor.Red); return; }

            if (room.Exits.TryGetValue(dir, out int next))
            {
                currentRoom = next;
                var nextRoom = rooms[currentRoom];
                if (!nextRoom.Visited)
                {
                    nextRoom.Visited = true;
                    UI.PrintSlow($"\nYou enter {nextRoom.Name}...", ConsoleColor.DarkYellow);
                    if (nextRoom.Enemy != null && nextRoom.Enemy.IsAlive)
                        Combat(nextRoom.Enemy);
                }
                ShowRoom();

                // Win condition
                if (currentRoom == rooms.Count - 1 && (rooms[currentRoom].Enemy == null || !rooms[currentRoom].Enemy.IsAlive))
                {
                    UI.Header("🏆 YOU WIN! The dungeon is conquered!");
                    UI.Print($"Final stats: Level {player.Level} | Gold: {player.Gold}", ConsoleColor.Yellow);
                    running = false;
                }
            }
            else UI.Print("No exit in that direction.", ConsoleColor.DarkGray);
        }

        void TakeItem(Room room)
        {
            if (room.Item == null) { UI.Print("Nothing to take here.", ConsoleColor.DarkGray); return; }
            var item = room.Item;
            if (item.Type == ItemType.Gold)
            { player.Gold += item.Value; UI.Print($"💰 +{item.Value} gold!", ConsoleColor.Yellow); }
            else
            {
                player.Inventory.Add(item);
                if (item.Type == ItemType.Weapon || item.Type == ItemType.Armor) player.Equip(item);
                UI.Print($"✅ Picked up: {item}", ConsoleColor.Green);
            }
            room.Item = null;
        }

        void ShowInventory()
        {
            UI.Header("🎒 INVENTORY");
            if (player.Inventory.Count == 0) { UI.Print("Empty.", ConsoleColor.DarkGray); return; }
            foreach (var item in player.Inventory) UI.Print($"  {item}");
        }

        void ShowHelp()
        {
            UI.Header("📖 COMMANDS");
            string[][] cmds = {
                new[]{"n/s/e/w", "Move North/South/East/West"},
                new[]{"t / take", "Pick up item in room"},
                new[]{"i / inventory", "Show inventory"},
                new[]{"l / look", "Look around"},
                new[]{"h / help", "Show this help"},
                new[]{"q / quit", "Quit game"},
            };
            foreach (var c in cmds)
                UI.Print($"  {c[0],-16} {c[1]}", ConsoleColor.Cyan);
        }

        public void Run()
        {
            Console.Clear();
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            UI.Header("🗡️  DUNGEON EXPLORER");
            UI.PrintSlow("Welcome, brave adventurer...", ConsoleColor.DarkYellow, 30);

            string name = UI.Prompt("Enter your name");
            if (string.IsNullOrWhiteSpace(name)) name = "Hero";
            player = new Player(name);

            BuildDungeon();
            rooms[0].Visited = true;
            ShowRoom();
            ShowHelp();

            while (running && player.IsAlive)
            {
                string cmd = UI.Prompt("Command");
                ProcessCommand(cmd);

                if (!player.IsAlive)
                {
                    UI.Header("💀 GAME OVER");
                    UI.Print($"You fell in the dungeon. Final level: {player.Level}", ConsoleColor.Red);
                }
            }
        }
    }

    class Program
    {
        static void Main(string[] args) => new Game().Run();
    }
}
