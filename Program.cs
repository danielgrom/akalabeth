using System;
using System.Collections.Generic;
using System.Linq;

namespace Akalabeth
{
    class Program
    {
        // Game constants
        private const int MAP_SIZE = 21;
        private const int DUNGEON_SIZE = 11;
        private const int MAX_MONSTERS = 10;
        
        // Game state
        private static Random random;
        private static int luckyNumber;
        private static int level = 0;
        private static int playLevel = 1;
        
        // Player state
        private static string playerName = "";
        private static string playerType = ""; // "F" for Fighter, "M" for Mage
        private static int[] playerStats = new int[6]; // HP, Strength, Dexterity, Stamina, Wisdom, Gold
        private static float[] weapons = new float[6]; // Food, Rapier, Axe, Shield, Bow, Amulet
        private static int experience = 0;
        private static int questTask = 0;
        private static int stolenItemType = -1; // Track what the thief stole
        
        // Map data
        private static int[,] terrain = new int[MAP_SIZE, MAP_SIZE];
        private static int[,] dungeon = new int[DUNGEON_SIZE, DUNGEON_SIZE];
        
        // Position data
        private static int terrainX, terrainY;
        private static int playerX = 1, playerY = 1;
        private static int directionX = 1, directionY = 0;
        private static int inDungeon = 0; // 0 = outside, >0 = dungeon level
        
        // Monster data
        private static Monster[] monsters = new Monster[MAX_MONSTERS + 1];
        
        // UI strings
        private static string[] statNames = {
            "Hit Points", "Strength", "Dexterity", "Stamina", "Wisdom", "Gold"
        };
        
        private static string[] weaponNames = {
            "Food", "Rapier", "Axe", "Shield", "Bow and Arrows", "Magic Amulet"
        };
        
        private static string[] monsterNames = {
            "", "Skeleton", "Thief", "Giant Rat", "Orc", "Viper",
            "Carrion Crawler", "Gremlin", "Mimic", "Daemon", "Balrog"
        };
        
        // Pause mode
        private static bool pauseMode = false;
        
        static void Main(string[] args)
        {
            Console.WriteLine("WELCOME TO AKALABETH, WORLD OF DOOM!");
            Initialize();
            GameLoop();
        }
        
        static void Initialize()
        {
            // Get lucky number and level
            Console.Write("Type thy lucky number: ");
            if (!int.TryParse(Console.ReadLine(), out luckyNumber))
                luckyNumber = 0;
            
            do
            {
                Console.Write("Level of play (1-10): ");
                if (!int.TryParse(Console.ReadLine(), out playLevel))
                    playLevel = 1;
            } while (playLevel < 1 || playLevel > 10);
            
            // Initialize random with lucky number
            random = new Random(Math.Abs(luckyNumber));
            
            // Initialize monsters array
            for (int i = 0; i <= MAX_MONSTERS; i++)
            {
                monsters[i] = new Monster();
            }
            
            // Generate terrain
            GenerateTerrain();
            
            // Set initial position
            terrainX = random.Next(1, 20);
            terrainY = random.Next(1, 20);
            
            // Generate player stats
            GeneratePlayerStats();
        }
        
        static void GenerateTerrain()
        {
            Console.WriteLine("(PLEASE WAIT)");
            
            // Set borders
            for (int i = 0; i < MAP_SIZE; i++)
            {
                terrain[i, 0] = 1;
                terrain[0, i] = 1;
                terrain[i, MAP_SIZE - 1] = 1;
                terrain[MAP_SIZE - 1, i] = 1;
            }
            
            // Generate interior
            for (int x = 1; x < MAP_SIZE - 1; x++)
            {
                for (int y = 1; y < MAP_SIZE - 1; y++)
                {
                    double val = Math.Pow(random.NextDouble(), 5) * 4.5;
                    terrain[x, y] = (int)val;
                    
                    if (terrain[x, y] == 3 && random.NextDouble() > 0.5)
                        terrain[x, y] = 0;
                }
            }
            
            // Place castle and dungeon entrance
            int rx = random.Next(1, 20);
            int ry = random.Next(1, 20);
            terrain[rx, ry] = 5; // Castle
            
            int dx = random.Next(1, 20);
            int dy = random.Next(1, 20);
            terrain[dx, dy] = 3; // Dungeon entrance
        }
        
        static void GeneratePlayerStats()
        {
            bool accepted = false;
            
            while (!accepted)
            {
                Console.Clear();
                Console.WriteLine();
                
                for (int i = 0; i < 6; i++)
                {
                    playerStats[i] = (int)(Math.Sqrt(random.NextDouble()) * 21 + 4);
                }
                
                for (int i = 0; i < 6; i++)
                {
                    Console.WriteLine($"{statNames[i],-20} {playerStats[i]}");
                }
                
                Console.WriteLine();
                Console.Write("Shalt thou play with these qualities? (Y/N): ");
                string response = Console.ReadLine()?.ToUpper();
                accepted = (response == "Y");
            }
            
            // Choose class
            while (playerType != "F" && playerType != "M")
            {
                Console.WriteLine();
                Console.Write("And shalt thou be a Fighter or a Mage? (F/M): ");
                playerType = Console.ReadLine()?.ToUpper();
            }
            
            // Give starting food
            weapons[0] = 100 + random.Next(0, 51); // Start with 100-150 food
        }
        
        static void GameLoop()
        {
            bool running = true;
            
            while (running)
            {
                DisplayMap();
                DisplayStatus();
                ProcessCommand();
                
                // Check death
                if (playerStats[0] <= 0)
                {
                    GameOver();
                    return;
                }
            }
        }
        
        static void DisplayMap()
        {
            Console.Clear();
            
            if (inDungeon == 0)
            {
                // Display overworld map
                Console.WriteLine("=== OVERWORLD MAP ===");
                Console.WriteLine();
                
                // Show 7x7 area around player
                for (int y = Math.Max(0, terrainY - 3); y <= Math.Min(MAP_SIZE - 1, terrainY + 3); y++)
                {
                    for (int x = Math.Max(0, terrainX - 3); x <= Math.Min(MAP_SIZE - 1, terrainX + 3); x++)
                    {
                        if (x == terrainX && y == terrainY)
                        {
                            Console.Write("@ "); // Player
                        }
                        else
                        {
                            switch (terrain[x, y])
                            {
                                case 0: Console.Write(". "); break; // Grass
                                case 1: Console.Write("^ "); break; // Mountains
                                case 2: Console.Write("# "); break; // Brush
                                case 3: Console.Write("D "); break; // Dungeon
                                case 4: Console.Write("X "); break; // Special
                                case 5: Console.Write("C "); break; // Castle
                                default: Console.Write("? "); break;
                            }
                        }
                    }
                    Console.WriteLine();
                }
            }
            else
            {
                // Display dungeon map
                Console.WriteLine($"=== DUNGEON LEVEL {inDungeon} ===");
                Console.WriteLine($"Facing: {GetDirectionName()}");
                Console.WriteLine();
                
                // Show 7x7 area around player
                for (int y = Math.Max(0, playerY - 3); y <= Math.Min(DUNGEON_SIZE - 1, playerY + 3); y++)
                {
                    for (int x = Math.Max(0, playerX - 3); x <= Math.Min(DUNGEON_SIZE - 1, playerX + 3); x++)
                    {
                        if (x == playerX && y == playerY)
                        {
                            Console.Write("@ "); // Player
                        }
                        else
                        {
                            int tile = dungeon[x, y];
                            int monsterNum = tile / 10;
                            int tileType = tile % 10;
                            
                            // Only show monster if it's in the dungeon AND still active
                            if (monsterNum > 0 && monsterNum <= MAX_MONSTERS && monsters[monsterNum].Active)
                            {
                                Console.Write("M "); // Monster
                            }
                            else
                            {
                                switch (tileType)
                                {
                                    case 0: Console.Write(". "); break; // Floor
                                    case 1: Console.Write("# "); break; // Wall
                                    case 2: Console.Write("T "); break; // Trap
                                    case 3: Console.Write("= "); break; // Brick
                                    case 4: Console.Write("+ "); break; // Door
                                    case 5: Console.Write("$ "); break; // Treasure
                                    case 7: Console.Write("v "); break; // Ladder down
                                    case 8: Console.Write("^ "); break; // Ladder up
                                    case 9: Console.Write("M "); break; // Monster
                                    default: Console.Write("? "); break;
                                }
                            }
                        }
                    }
                    Console.WriteLine();
                }
            }
            Console.WriteLine();
        }
        
        static string GetDirectionName()
        {
            if (directionX == 0 && directionY == -1) return "North";
            if (directionX == 1 && directionY == 0) return "East";
            if (directionX == 0 && directionY == 1) return "South";
            if (directionX == -1 && directionY == 0) return "West";
            return "Unknown";
        }
        
        static void DisplayStatus()
        {
            Console.WriteLine($"Food: {weapons[0]:F1}  HP: {playerStats[0]}  Gold: {playerStats[5]}");
            
            if (inDungeon == 0)
            {
                Console.WriteLine("\nCommands: N=North S=South E=East W=West X=Enter A=Attack Z=Stats Q=Quit");
            }
            else
            {
                Console.WriteLine("\nCommands: I=Forward K=Back L=Right J=Left X=Stairs A=Attack Z=Stats Q=Quit");
            }
        }
        
        static void ProcessCommand()
        {
            Console.Write("\nCommand? ");
            ConsoleKeyInfo key = Console.ReadKey();
            Console.WriteLine();
            
            char command = char.ToUpper(key.KeyChar);
            
            switch (command)
            {
                case 'N': // North
                case 'I': // Forward (in dungeon)
                    MoveForward();
                    break;
                case 'S': // South
                case 'K': // Turn around
                    MoveBackward();
                    break;
                case 'E': // East
                case 'L': // Turn right
                    TurnRight();
                    break;
                case 'W': // West
                case 'J': // Turn left
                    TurnLeft();
                    break;
                case 'A': // Attack
                    Attack();
                    break;
                case 'X': // Enter/Exit
                    EnterExit();
                    break;
                case 'P': // Pass/Wait
                    Pass();
                    break;
                case 'Z': // Stats
                    ShowStats();
                    break;
                case 'Q': // Quit
                    Console.WriteLine("Farewell!");
                    Environment.Exit(0);
                    break;
                default:
                    Console.WriteLine("Huh?");
                    break;
            }
        }
        
        static void MoveForward()
        {
            if (inDungeon == 0)
            {
                Console.WriteLine("North");
                if (terrain[terrainX, terrainY - 1] != 1)
                {
                    terrainY--;
                }
                else
                {
                    Console.WriteLine("You can't pass the mountains");
                }
            }
            else
            {
                Console.WriteLine("Forward");
                int newX = playerX + directionX;
                int newY = playerY + directionY;
                
                if (dungeon[newX, newY] != 1 && dungeon[newX, newY] < 10)
                {
                    playerX = newX;
                    playerY = newY;
                    CheckDungeonTile();
                }
            }
            
            DecrementFood();
            ProcessMonsterTurn();
        }
        
        static void MoveBackward()
        {
            if (inDungeon == 0)
            {
                Console.WriteLine("South");
                if (terrain[terrainX, terrainY + 1] != 1)
                {
                    terrainY++;
                }
                else
                {
                    Console.WriteLine("You can't pass the mountains");
                }
            }
            else
            {
                Console.WriteLine("Turn around");
                directionX = -directionX;
                directionY = -directionY;
            }
            
            DecrementFood();
            ProcessMonsterTurn();
        }
        
        static void TurnRight()
        {
            if (inDungeon == 0)
            {
                Console.WriteLine("East");
                if (terrain[terrainX + 1, terrainY] != 1)
                {
                    terrainX++;
                }
                else
                {
                    Console.WriteLine("You can't pass the mountains");
                }
            }
            else
            {
                Console.WriteLine("Turn right");
                if (directionX != 0)
                {
                    directionY = directionX;
                    directionX = 0;
                }
                else
                {
                    directionX = -directionY;
                    directionY = 0;
                }
            }
            
            DecrementFood();
            ProcessMonsterTurn();
        }
        
        static void TurnLeft()
        {
            if (inDungeon == 0)
            {
                Console.WriteLine("West");
                if (terrain[terrainX - 1, terrainY] != 1)
                {
                    terrainX--;
                }
                else
                {
                    Console.WriteLine("You can't pass the mountains");
                }
            }
            else
            {
                Console.WriteLine("Turn left");
                if (directionX != 0)
                {
                    directionY = -directionX;
                    directionX = 0;
                }
                else
                {
                    directionX = directionY;
                    directionY = 0;
                }
            }
            
            DecrementFood();
        }
        
        static void Attack()
        {
            Console.WriteLine("Attack");
            Console.Write("Which weapon (R/A/S/B/M/H for Hands)? ");
            char weapon = char.ToUpper(Console.ReadKey().KeyChar);
            Console.WriteLine();
            
            int damage = 0;
            
            switch (weapon)
            {
                case 'R': // Rapier
                    if (weapons[1] < 1)
                    {
                        Console.WriteLine("Not owned");
                        return;
                    }
                    if (playerType == "M")
                    {
                        Console.WriteLine("Mages can't use rapiers!");
                        return;
                    }
                    damage = 10;
                    Console.WriteLine("Rapier");
                    break;
                case 'A': // Axe
                    if (weapons[2] < 1)
                    {
                        Console.WriteLine("Not owned");
                        return;
                    }
                    damage = 5;
                    Console.WriteLine("Axe");
                    break;
                case 'S': // Shield
                    if (weapons[3] < 1)
                    {
                        Console.WriteLine("Not owned");
                        return;
                    }
                    damage = 1;
                    Console.WriteLine("Shield");
                    break;
                case 'B': // Bow
                    if (weapons[4] < 1)
                    {
                        Console.WriteLine("Not owned");
                        return;
                    }
                    if (playerType == "M")
                    {
                        Console.WriteLine("Mages can't use bows!");
                        return;
                    }
                    damage = 4;
                    Console.WriteLine("Bow");
                    break;
                case 'M': // Magic Amulet
                    UseMagicAmulet();
                    return;
                case 'H': // Hands
                    Console.WriteLine("Bare hands");
                    damage = 1;
                    break;
                default:
                    Console.WriteLine("Bare hands");
                    damage = 1;
                    break;
            }
            
            // Perform attack
            PerformAttack(damage);
            ProcessMonsterTurn();
            
            // Pause to read combat messages
            Console.WriteLine("\nPress any key to continue...");
            Console.ReadKey();
        }
        
        static void PerformAttack(int baseDamage)
        {
            // Find monster in front of player
            int monsterIndex = GetMonsterInFront();
            
            if (monsterIndex == 0)
            {
                Console.WriteLine("Nothing to attack!");
                return;
            }
            
            Console.WriteLine($"Attacking {monsterNames[monsterIndex]}...");
            
            // Check hit (dexterity helps hit)
            if (playerStats[2] - random.NextDouble() * 25 < monsterIndex + inDungeon)
            {
                Console.WriteLine("You missed!");
                return;
            }
            
            // Calculate damage (strength bonus + weapon damage)
            int damage = Math.Max(1, (int)(random.NextDouble() * baseDamage + playerStats[1] / 5));
            Console.WriteLine($"Hit! You deal {damage} damage!");
            
            monsters[monsterIndex].HitPoints -= damage;
            Console.WriteLine($"{monsterNames[monsterIndex]}'s hit points = {monsters[monsterIndex].HitPoints}");
            
            if (monsters[monsterIndex].HitPoints < 1)
            {
                Console.WriteLine($"Thou hast killed a {monsterNames[monsterIndex]}");
                int goldReward = monsterIndex + inDungeon;
                Console.WriteLine($"Thou shalt receive {goldReward} pieces of eight");
                playerStats[5] += goldReward;
                
                // Thief returns a stolen item
                if (monsterIndex == 2 && stolenItemType >= 0)
                {
                    weapons[stolenItemType]++;
                    Console.WriteLine($"The thief dropped your {weaponNames[stolenItemType]}!");
                    stolenItemType = -1; // Reset stolen item
                }
                
                // Remove monster from map
                monsters[monsterIndex].Active = false;
                int mx = monsters[monsterIndex].X;
                int my = monsters[monsterIndex].Y;
                if (inDungeon > 0 && mx >= 0 && mx < DUNGEON_SIZE && my >= 0 && my < DUNGEON_SIZE)
                {
                    // Clear monster from dungeon tile (keep only the terrain type)
                    dungeon[mx, my] = dungeon[mx, my] % 10;
                }
                
                experience += monsterIndex * inDungeon / 2;
                
                if (monsterIndex == questTask)
                {
                    questTask = -questTask;
                }
            }
        }
        
        static int GetMonsterInFront()
        {
            int checkX = playerX + directionX;
            int checkY = playerY + directionY;
            
            for (int i = 1; i <= MAX_MONSTERS; i++)
            {
                if (monsters[i].Active && monsters[i].X == checkX && monsters[i].Y == checkY)
                {
                    return i;
                }
            }
            
            return 0;
        }
        
        static void UseMagicAmulet()
        {
            if (weapons[5] < 1)
            {
                Console.WriteLine("None owned");
                return;
            }
            
            Console.WriteLine("Magic Amulet");
            Console.WriteLine("1-Ladder Up  2-Ladder Down");
            Console.WriteLine("3-Kill       4-Random");
            Console.Write("Choice: ");
            
            int choice = 0;
            if (playerType == "F")
            {
                choice = random.Next(1, 5);
            }
            else
            {
                if (!int.TryParse(Console.ReadLine(), out choice) || choice < 1 || choice > 4)
                    return;
            }
            
            if (random.NextDouble() > 0.75)
            {
                Console.WriteLine("Last charge on this amulet!");
                weapons[5]--;
            }
            
            switch (choice)
            {
                case 1:
                    Console.WriteLine("Ladder up");
                    dungeon[playerX, playerY] = 8;
                    break;
                case 2:
                    Console.WriteLine("Ladder down");
                    dungeon[playerX, playerY] = 7;
                    break;
                case 3:
                    Console.WriteLine("Magic attack");
                    PerformAttack(10 + inDungeon);
                    break;
                case 4:
                    RandomMagicEffect();
                    break;
            }
        }
        
        static void RandomMagicEffect()
        {
            int effect = random.Next(1, 4);
            
            switch (effect)
            {
                case 1:
                    Console.WriteLine("You have been turned into a toad!");
                    for (int i = 1; i < 5; i++)
                        playerStats[i] = 3;
                    break;
                case 2:
                    Console.WriteLine("You have been turned into a lizard man!");
                    for (int i = 0; i < 5; i++)
                        playerStats[i] = (int)(playerStats[i] * 2.5);
                    break;
                case 3:
                    Console.WriteLine("Backfire!");
                    playerStats[0] /= 2;
                    break;
            }
        }
        
        static void EnterExit()
        {
            int currentTile = terrain[terrainX, terrainY];
            
            if (inDungeon == 0)
            {
                if (currentTile == 3)
                {
                    Console.WriteLine("Entering dungeon...");
                    inDungeon = 1;
                    GenerateDungeon();
                    playerX = 1;
                    playerY = 1;
                    directionX = 1;
                    directionY = 0;
                }
                else if (currentTile == 5)
                {
                    VisitCastle();
                }
                else
                {
                    Console.WriteLine("Nothing to enter here");
                }
            }
            else
            {
                int dungeonTile = dungeon[playerX, playerY];
                
                if (dungeonTile == 7)
                {
                    Console.WriteLine($"Going down to level {inDungeon + 1}");
                    inDungeon++;
                    GenerateDungeon();
                }
                else if (dungeonTile == 8)
                {
                    if (inDungeon == 1)
                    {
                        Console.WriteLine("Leaving dungeon");
                        inDungeon = 0;
                        Console.WriteLine($"Thou hast gained {experience} hit points");
                        playerStats[0] += experience;
                        experience = 0;
                    }
                    else
                    {
                        Console.WriteLine($"Going up to level {inDungeon - 1}");
                        inDungeon--;
                        GenerateDungeon();
                    }
                }
            }
        }
        
        static void GenerateDungeon()
        {
            // Clear dungeon
            for (int x = 0; x < DUNGEON_SIZE; x++)
            {
                for (int y = 0; y < DUNGEON_SIZE; y++)
                {
                    dungeon[x, y] = 0;
                }
            }
            
            // Set borders
            for (int i = 0; i < DUNGEON_SIZE; i++)
            {
                dungeon[i, 0] = 1;
                dungeon[0, i] = 1;
                dungeon[i, DUNGEON_SIZE - 1] = 1;
                dungeon[DUNGEON_SIZE - 1, i] = 1;
            }
            
            // Create grid of walls
            for (int x = 2; x < 9; x += 2)
            {
                for (int y = 1; y < 10; y++)
                {
                    dungeon[x, y] = 1;
                    dungeon[y, x] = 1;
                }
            }
            
            // Add random elements
            for (int x = 2; x < 9; x += 2)
            {
                for (int y = 1; y < 10; y += 2)
                {
                    if (random.NextDouble() > 0.95) dungeon[x, y] = 2; // Trap
                    if (random.NextDouble() > 0.95) dungeon[y, x] = 2;
                    if (random.NextDouble() > 0.6) dungeon[y, x] = 3; // Brick
                    if (random.NextDouble() > 0.6) dungeon[x, y] = 3;
                    if (random.NextDouble() > 0.6) dungeon[x, y] = 4; // Secret door
                    if (random.NextDouble() > 0.6) dungeon[y, x] = 4;
                    if (random.NextDouble() > 0.97) dungeon[y, x] = 9; // Monster
                    if (random.NextDouble() > 0.97) dungeon[x, y] = 9;
                    if (random.NextDouble() > 0.94) dungeon[x, y] = 5; // Treasure
                    if (random.NextDouble() > 0.94) dungeon[y, x] = 5;
                }
            }
            
            // Clear starting position
            dungeon[2, 1] = 0;
            
            // Add ladders
            if (inDungeon % 2 == 0)
            {
                dungeon[7, 3] = 7; // Down
                dungeon[3, 7] = 8; // Up
            }
            else
            {
                dungeon[7, 3] = 8; // Up
                dungeon[3, 7] = 7; // Down
            }
            
            if (inDungeon == 1)
            {
                dungeon[1, 1] = 8;
                dungeon[7, 3] = 0;
            }
            
            // Spawn monsters
            SpawnMonsters();
        }
        
        static void SpawnMonsters()
        {
            for (int i = 1; i <= MAX_MONSTERS; i++)
            {
                monsters[i].Active = false;
                monsters[i].HitPoints = i * 2 + inDungeon * 2 * playLevel;
                
                if (i - 2 <= inDungeon && random.NextDouble() <= 0.4)
                {
                    int mx, my;
                    do
                    {
                        mx = random.Next(1, 10);
                        my = random.Next(1, 10);
                    } while (dungeon[mx, my] != 0 || (mx == playerX && my == playerY));
                    
                    monsters[i].X = mx;
                    monsters[i].Y = my;
                    monsters[i].Active = true;
                }
            }
        }
        
        static void CheckDungeonTile()
        {
            int tile = dungeon[playerX, playerY];
            
            if (tile == 2)
            {
                Console.WriteLine("Aaarrrggghhh!!! A trap!");
                int trapDamage = (int)(random.NextDouble() * inDungeon + 3);
                playerStats[0] -= trapDamage;
                Console.WriteLine($"Falling to level {inDungeon + 1}");
                inDungeon++;
                GenerateDungeon();
            }
            else if (tile == 5)
            {
                Console.WriteLine("Gold!!!!!");
                int gold = (int)(random.NextDouble() * 5 * inDungeon + inDungeon);
                Console.WriteLine($"{gold} pieces of eight");
                playerStats[5] += gold;
                
                // Also get a random weapon
                int weaponType = random.Next(0, 6);
                Console.WriteLine($"And a {weaponNames[weaponType]}");
                weapons[weaponType]++;
                
                dungeon[playerX, playerY] = 0;
            }
        }
        
        static void Pass()
        {
            Console.WriteLine("Pass");
            DecrementFood();
            ProcessMonsterTurn();
        }
        
        static void DecrementFood()
        {
            float foodLoss;
            if (inDungeon > 0)
            {
                foodLoss = 0.1f; // Lose less food in dungeon
            }
            else
            {
                foodLoss = 1.0f; // Lose 1 food outside
            }
            
            weapons[0] -= foodLoss;
            
            if (weapons[0] <= 0) // Check if out of food
            {
                playerStats[0] = 0;
                Console.WriteLine("\nYou have starved!!!!!");
                Console.WriteLine("Press any key to continue...");
                Console.ReadKey();
            }
        }
        
        static void ProcessMonsterTurn()
        {
            if (inDungeon == 0) return; // Monsters only in dungeons
            
            for (int i = 1; i <= MAX_MONSTERS; i++)
            {
                if (!monsters[i].Active) continue;
                
                // Calculate distance to player
                int dx = playerX - monsters[i].X;
                int dy = playerY - monsters[i].Y;
                double distance = Math.Sqrt(dx * dx + dy * dy);
                
                // If adjacent, attack player
                if (distance <= 1.5)
                {
                    MonsterAttack(i);
                }
                else if (distance < 5) // Move towards player if close enough
                {
                    MoveMonster(i);
                }
            }
        }
        
        static void MonsterAttack(int monsterIndex)
        {
            Console.WriteLine($"\nYou are being attacked by a {monsterNames[monsterIndex]}!");
            
            // Special monster behaviors
            if (monsterIndex == 2) // Thief
            {
                if (stolenItemType == -1 && random.NextDouble() >= 0.5)
                {
                    int weaponType = random.Next(0, 6);
                    if (weapons[weaponType] > 0)
                    {
                        Console.WriteLine($"A thief stole a {weaponNames[weaponType]}!");
                        weapons[weaponType]--;
                        stolenItemType = weaponType; // Remember what was stolen
                        return;
                    }
                }
            }
            else if (monsterIndex == 7) // Gremlin
            {
                if (random.NextDouble() >= 0.5)
                {
                    weapons[0] = weapons[0] / 2;
                    Console.WriteLine("A gremlin stole some food!");
                    return;
                }
            }
            
            // Normal attack
            int hitChance = (int)(random.NextDouble() * 20 - (weapons[3] > 0 ? 1 : 0) - playerStats[3] + monsterIndex + inDungeon);
            
            if (hitChance < 0)
            {
                Console.WriteLine("Missed!");
            }
            else
            {
                int damage = (int)(random.NextDouble() * monsterIndex + inDungeon);
                Console.WriteLine($"Hit! You take {damage} damage!");
                playerStats[0] -= damage;
                
                if (playerStats[0] <= 0)
                {
                    Console.WriteLine("You have been slain!");
                }
            }
            
            // Always pause to see monster attack message
            Console.WriteLine("Press any key to continue...");
            Console.ReadKey();
        }
        
        static void MoveMonster(int monsterIndex)
        {
            // Simple pathfinding towards player
            int dx = Math.Sign(playerX - monsters[monsterIndex].X);
            int dy = Math.Sign(playerY - monsters[monsterIndex].Y);
            
            // Try to move towards player
            int newX = monsters[monsterIndex].X;
            int newY = monsters[monsterIndex].Y;
            
            // Prefer moving in direction with larger distance
            if (Math.Abs(playerX - monsters[monsterIndex].X) > Math.Abs(playerY - monsters[monsterIndex].Y))
            {
                newX += dx;
            }
            else
            {
                newY += dy;
            }
            
            // Check if new position is valid
            if (newX >= 0 && newX < DUNGEON_SIZE && newY >= 0 && newY < DUNGEON_SIZE)
            {
                int tile = dungeon[newX, newY] % 10;
                
                // Can move if it's floor, door, or ladder
                if (tile == 0 || tile == 4 || tile == 7 || tile == 8)
                {
                    // Clear old position
                    dungeon[monsters[monsterIndex].X, monsters[monsterIndex].Y] = 
                        dungeon[monsters[monsterIndex].X, monsters[monsterIndex].Y] % 10;
                    
                    // Move monster
                    monsters[monsterIndex].X = newX;
                    monsters[monsterIndex].Y = newY;
                    
                    // Update dungeon tile
                    dungeon[newX, newY] = monsterIndex * 10 + (dungeon[newX, newY] % 10);
                }
            }
        }
        
        static void ShowStats()
        {
            Console.Clear();
            Console.WriteLine("\n     STATS              WEAPONS");
            Console.WriteLine();
            
            for (int i = 0; i < 6; i++)
            {
                Console.WriteLine($"{statNames[i],-20} {playerStats[i],-10} {weaponNames[i]}: {weapons[i]}");
            }
            
            Console.WriteLine("\nPress any key to continue...");
            Console.ReadKey();
        }
        
        static void VisitCastle()
        {
            if (playerName == "")
            {
                Console.Clear();
                Console.WriteLine("\n     WELCOME PEASANT INTO THE HALLS OF");
                Console.WriteLine("THE MIGHTY LORD BRITISH. HEREIN THOU MAY");
                Console.WriteLine("CHOOSE TO DARE BATTLE WITH THE EVIL");
                Console.WriteLine("CREATURES OF THE DEPTHS, FOR GREAT REWARD!");
                Console.WriteLine();
                
                Console.Write("What is thy name peasant? ");
                playerName = Console.ReadLine();
                
                Console.Write("Doest thou wish for grand adventure? (Y/N) ");
                string response = Console.ReadLine()?.ToUpper();
                
                if (response != "Y")
                {
                    Console.WriteLine("\nThen leave and begone!");
                    playerName = "";
                    Console.WriteLine("\nPress space to continue...");
                    Console.ReadKey();
                    return;
                }
                
                Console.WriteLine("\nGood! Thou shalt try to become a knight!!!");
                questTask = (int)(playerStats[4] / 3);
                Console.WriteLine($"\nThy first task is to go into the dungeons");
                Console.WriteLine($"and to return only after killing a(n) {monsterNames[questTask]}");
                Console.WriteLine("\n     GO NOW UPON THIS QUEST, AND MAY");
                Console.WriteLine("LADY LUCK BE FAIR UNTO YOU.....");
                Console.WriteLine(".....ALSO I, BRITISH, HAVE INCREASED");
                Console.WriteLine("EACH OF THY ATTRIBUTES BY ONE!");
                
                for (int i = 0; i < 6; i++)
                    playerStats[i]++;
                
                Console.WriteLine("\nPress space to continue...");
                Console.ReadKey();
            }
            else
            {
                if (questTask > 0)
                {
                    Console.WriteLine($"\n{playerName} why hast thou returned?");
                    Console.WriteLine($"Thou must kill a(n) {monsterNames[questTask]}");
                    Console.WriteLine("Go now and complete thy quest!");
                    Console.WriteLine("\nPress space to continue...");
                    Console.ReadKey();
                }
                else
                {
                    Console.WriteLine($"\nAahh!!.....{playerName}");
                    Console.WriteLine("Thou hast accomplished thy quest!");
                    
                    if (Math.Abs(questTask) == 10)
                    {
                        playerName = "Lord " + playerName;
                        Console.WriteLine($"\n         {playerName},");
                        Console.WriteLine("       THOU HAST PROVED THYSELF WORTHY");
                        Console.WriteLine("OF KNIGHTHOOD, CONTINUE PLAY IF THOU");
                        Console.WriteLine("DOTH WISH, BUT THOU HAST ACCOMPLISHED");
                        Console.WriteLine("THE MAIN OBJECTIVE OF THIS GAME...");
                        
                        if (playLevel < 10)
                        {
                            Console.WriteLine($"\n   NOW MAYBE THOU ART FOOLHEARTY");
                            Console.WriteLine($"ENOUGH TO TRY DIFFICULTY LEVEL {playLevel + 1}");
                        }
                    }
                    else
                    {
                        Console.WriteLine("Unfortunately, this is not enough to become a knight.");
                        questTask = Math.Abs(questTask) + 1;
                        Console.WriteLine($"\nNow thou must kill a(n) {monsterNames[questTask]}");
                    }
                    
                    Console.WriteLine("\nPress space to continue...");
                    Console.ReadKey();
                }
            }
            
            // Visit shop
            VisitShop();
        }
        
        static void VisitShop()
        {
            Console.Clear();
            Console.WriteLine("WELCOME TO THE ADVENTURE SHOP");
            Console.WriteLine();
            Console.WriteLine("ITEM              PRICE    DAMAGE");
            Console.WriteLine("Food              1/10     N/A");
            Console.WriteLine("Rapier            8        1-10");
            Console.WriteLine("Axe               5        1-5");
            Console.WriteLine("Shield            6        1");
            Console.WriteLine("Bow and Arrows    3        1-4");
            Console.WriteLine("Magic Amulet      15       ?????");
            Console.WriteLine();
            
            bool shopping = true;
            
            while (shopping)
            {
                Console.WriteLine($"\nGold: {playerStats[5]}");
                Console.Write("Which item shalt thou buy (F/R/A/S/B/M or Q to quit)? ");
                char item = char.ToUpper(Console.ReadKey().KeyChar);
                Console.WriteLine();
                
                if (item == 'Q')
                {
                    Console.WriteLine("Bye");
                    shopping = false;
                    continue;
                }
                
                int index = -1;
                int price = 0;
                
                switch (item)
                {
                    case 'F': index = 0; price = 1; break;
                    case 'R': index = 1; price = 8; break;
                    case 'A': index = 2; price = 5; break;
                    case 'S': index = 3; price = 6; break;
                    case 'B': index = 4; price = 3; break;
                    case 'M': index = 5; price = 15; break;
                    default:
                        Console.WriteLine("I'm sorry we don't have that.");
                        continue;
                }
                
                if ((item == 'R' || item == 'B') && playerType == "M")
                {
                    Console.WriteLine("I'm sorry mages can't use that!");
                    continue;
                }
                
                if (playerStats[5] < price)
                {
                    Console.WriteLine("M'lord thou can not afford that item.");
                    continue;
                }
                
                if (index == 0)
                    weapons[index] += 10;
                else
                    weapons[index]++;
                
                playerStats[5] -= price;
                Console.WriteLine($"Purchased {weaponNames[index]}!");
            }
        }
        
        static void GameOver()
        {
            Console.Clear();
            Console.WriteLine();
            Console.WriteLine("        WE MOURN THE PASSING OF");
            
            string name = string.IsNullOrEmpty(playerName) ? "THE PEASANT" : playerName;
            Console.WriteLine($"            {name}");
            Console.WriteLine("       AND HIS COMPUTER");
            Console.WriteLine();
            Console.WriteLine("  TO INVOKE A MIRACLE OF RESURRECTION");
            Console.WriteLine("             <HIT ESC KEY>");
            
            ConsoleKeyInfo key;
            do
            {
                key = Console.ReadKey(true);
                if (key.Key == ConsoleKey.Escape)
                {
                    // Reset game state
                    inDungeon = 0;
                    playerX = 1;
                    playerY = 1;
                    directionX = 1;
                    directionY = 0;
                    experience = 0;
                    stolenItemType = -1;
                    
                    // Clear all monsters
                    for (int i = 0; i <= MAX_MONSTERS; i++)
                    {
                        monsters[i].Active = false;
                    }
                    
                    Main(null);
                    return;
                }
            } while (true);
        }
    }
    
    class Monster
    {
        public bool Active { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public int HitPoints { get; set; }
    }
}
