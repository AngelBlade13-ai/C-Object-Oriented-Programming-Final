using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

public static class Program
{
    public static void Main()
    {
        try
        {
            Console.Title = "Console RPG";
        }
        catch (IOException)
        {
        }

        var game = new Game();
        game.Run();
    }
}

public class Game
{
    private readonly Random _random = new();
    private readonly BattleSystem _battleSystem;
    private Player? _player;
    private bool _isRunning = true;

    public Game()
    {
        _battleSystem = new BattleSystem(_random);
    }

    public void Run()
    {
        ShowIntro();
        InitializePlayer();

        while (_isRunning)
        {
            while (_isRunning && _player is not null && _player.IsAlive)
            {
                ShowMainMenu();
            }

            if (!_isRunning)
            {
                break;
            }

            if (_player is not null && !_player.IsAlive)
            {
                bool continuePlaying = HandleCharacterDeath();

                if (!continuePlaying)
                {
                    break;
                }
            }
            else
            {
                break;
            }
        }

        Console.WriteLine("Thanks for playing.");
    }

    private void ShowIntro()
    {
        ConsoleHelper.ClearScreen();
        ConsoleUi.WriteTitleBanner();
        ConsoleUi.WriteMutedLine("Build your hero, collect loot, save progress, and survive the boss.");
        Console.WriteLine();
    }

    private void InitializePlayer()
    {
        if (!SaveSystem.SaveExists())
        {
            CreateCharacter();
            AutoSave();
            return;
        }

        while (true)
        {
            ConsoleHelper.ClearScreen();
            ConsoleUi.WriteHeader("Continue Adventure");
            ConsoleUi.WriteMutedLine("A previous save file was found.");
            Console.WriteLine();
            ConsoleUi.WriteMenuOption("1", "Load Saved Game");
            ConsoleUi.WriteMenuOption("2", "Start New Game");
            ConsoleUi.WritePrompt("Choose an option: ");

            switch (ConsoleInput.ReadCommand())
            {
                case "1":
                    if (!TryLoadSavedGame())
                    {
                        Console.WriteLine("The save file could not be loaded. Starting a new game instead.");
                        CreateCharacter();
                    }

                    return;
                case "2":
                    CreateCharacter();
                    AutoSave();
                    return;
                default:
                    Console.WriteLine("Invalid choice. Try again.");
                    break;
            }
        }
    }

    private bool HandleCharacterDeath()
    {
        while (true)
        {
            ConsoleHelper.ClearScreen();
            ConsoleUi.WriteHeader("Game Over", $"{_player?.Name} has fallen.");
            ConsoleUi.WriteMenuOption("1", "Restart with a New Character");

            bool hasSave = SaveSystem.SaveExists();

            if (hasSave)
            {
                ConsoleUi.WriteMenuOption("2", "Load Saved Game");
                ConsoleUi.WriteMenuOption("3", "Exit Game");
            }
            else
            {
                ConsoleUi.WriteMenuOption("2", "Exit Game");
            }

            ConsoleUi.WritePrompt("Choose an option: ");
            string? choice = ConsoleInput.ReadCommand();

            if (choice == "1")
            {
                ShowIntro();
                CreateCharacter();
                AutoSave();
                return true;
            }

            if (hasSave && choice == "2")
            {
                if (TryLoadSavedGame())
                {
                    return true;
                }

                Console.WriteLine("The save file could not be loaded.");
                continue;
            }

            if ((!hasSave && choice == "2") || (hasSave && choice == "3"))
            {
                _isRunning = false;
                return false;
            }

            Console.WriteLine("Invalid choice. Try again.");
        }
    }

    private void CreateCharacter()
    {
        ConsoleHelper.ClearScreen();
        ConsoleUi.WriteHeader("Character Creation");
        Console.Write("Enter your hero's name: ");
        string name = ReadRequiredInput();

        _player = new Player(name, 100, 12, 82, 1);

        Weapon starterWeapon = ItemCatalog.CloneWeapon(ItemCatalog.GetWeaponTemplate("Rusty Sword"));
        Armor starterArmor = ItemCatalog.CloneArmor(ItemCatalog.GetArmorTemplate("Traveler's Coat"));

        _player.AddWeapon(starterWeapon);
        _player.AddArmor(starterArmor);
        _player.AddPotion(ItemCatalog.ClonePotion(ItemCatalog.GetPotionTemplate("Small Potion")));
        _player.AddPotion(ItemCatalog.ClonePotion(ItemCatalog.GetPotionTemplate("Small Potion")));
        _player.EquippedWeapon = starterWeapon;
        _player.EquippedArmor = starterArmor;

        Console.WriteLine();
        ConsoleUi.WriteSuccess($"{_player.Name} enters the world with a {starterWeapon.Name}, {starterArmor.Name}, and 2 potions.");
        Pause();
    }

    private void ShowMainMenu()
    {
        RenderWorldScreen("Main Menu", GameLocation.TownSquare, showHud: true, subtitle: "The square connects the guild hall, market lanes, and the roads beyond town.");
        ConsoleUi.WriteMenuOption("1", "Fight Monsters");
        ConsoleUi.WriteMenuOption("2", "Fight Boss");
        ConsoleUi.WriteMenuOption("3", "View Player Stats");
        ConsoleUi.WriteMenuOption("4", "Inventory and Gear");
        ConsoleUi.WriteMenuOption("5", "Visit Shop");
        ConsoleUi.WriteMenuOption("6", "Rest at Camp");
        ConsoleUi.WriteMenuOption("7", "Quest Journal");
        ConsoleUi.WriteMenuOption("8", "Save Game");
        ConsoleUi.WriteMenuOption("9", "Exit Game");
        ConsoleUi.WriteMenuOption("0", "Help");
        ConsoleUi.WritePrompt("Choose an option: ");

        string? choice = ConsoleInput.ReadCommand();

        if (TryHandleScreenShortcut(choice, allowInventoryShortcut: true, allowMenuReturn: false, out _))
        {
            return;
        }

        switch (choice)
        {
            case "1":
                StartBattle();
                break;
            case "2":
                StartBossBattle();
                break;
            case "3":
                ShowPlayerStats();
                break;
            case "4":
                ShowInventoryMenu();
                break;
            case "5":
                ShowShopMenu();
                break;
            case "6":
                RestAtCamp();
                break;
            case "7":
                ShowQuestJournal();
                break;
            case "8":
                SaveCurrentGame();
                break;
            case "9":
                if (ConfirmAction("Save and exit the game?"))
                {
                    SaveCurrentGame(false);
                    _isRunning = false;
                }

                break;
            case "0":
                ShowHelpScreen();
                break;
            default:
                Console.WriteLine("Invalid choice. Try again.");
                Pause();
                break;
        }
    }

    private void StartBattle()
    {
        if (_player is null)
        {
            return;
        }

        _player.CurrentLocation = WorldFlavorFactory.RollBattleLocation(_random);
        List<string> travelEvents = TravelEventFactory.Apply(_random, _player, false);
        EncounterContext encounter = EncounterFactory.CreateRandom(_random);
        Monster monster = MonsterFactory.CreateRandom(_random, _player.Level, _player.MonstersDefeated, _player.WinStreak, _player.BattleMomentum);
        bool playerWon = _battleSystem.StartBattle(_player, monster, encounter, travelEvents);

        if (playerWon)
        {
            _player.MonstersDefeated++;
            AwardVictoryRewards(monster, encounter);
            AutoSave();
        }
        else if (_player.IsAlive)
        {
            _player.WinStreak = 0;
            _player.BattleMomentum = 0;
        }

        Pause();
    }

    private void StartBossBattle()
    {
        if (_player is null)
        {
            return;
        }

        if (_player.MonstersDefeated < 3)
        {
            Console.WriteLine("Defeat 3 monsters before challenging the boss.");
            Pause();
            return;
        }

        _player.CurrentLocation = GameLocation.BossGate;
        List<string> travelEvents = TravelEventFactory.Apply(_random, _player, true);
        EncounterContext encounter = EncounterFactory.CreateRandom(_random, true);
        BossMonster boss = MonsterFactory.CreateBoss(_random, _player.Level, _player.WinStreak, _player.BattleMomentum);
        bool playerWon = _battleSystem.StartBattle(_player, boss, encounter, travelEvents);

        if (playerWon)
        {
            _player.BossesDefeated++;
            AwardVictoryRewards(boss, encounter);
            AutoSave();
        }
        else if (_player.IsAlive)
        {
            _player.WinStreak = 0;
            _player.BattleMomentum = 0;
        }

        Pause();
    }

    private void AwardVictoryRewards(Monster monster, EncounterContext encounter)
    {
        if (_player is null)
        {
            return;
        }

        int bonusGold = encounter.GoldBonusPercent > 0
            ? (int)Math.Ceiling(monster.GoldReward * (encounter.GoldBonusPercent / 100.0))
            : 0;
        int streakBonus = _player.WinStreak * 3;
        int totalGold = monster.GoldReward + bonusGold + streakBonus;
        _player.Gold += totalGold;
        ConsoleUi.WriteSuccess($"{_player.Name} loots {totalGold} gold.");
        _player.WinStreak++;
        _player.TownReputation += monster is BossMonster ? 4 : 1;
        _player.BattleMomentum = 0;

        if (bonusGold > 0)
        {
            ConsoleUi.WriteMutedLine($"{encounter.Name} grants an extra {bonusGold} gold.");
        }

        if (streakBonus > 0)
        {
            ConsoleUi.WriteMutedLine($"Win streak bonus: +{streakBonus} gold.");
        }

        _player.GainExperience(monster.ExperienceReward);
        RollMonsterDrop(monster);

        List<string> questRewards = QuestJournal.TryGrantCompletedRewards(_player);

        foreach (string rewardMessage in questRewards)
        {
            ConsoleUi.WriteSuccess(rewardMessage);
        }

        ConsoleUi.WriteMutedLine(GetVictoryFlavor(monster));
    }

    private void RollMonsterDrop(Monster monster)
    {
        if (_player is null)
        {
            return;
        }

        List<Item> drops = new();

        if (monster is BossMonster)
        {
            drops.Add(ItemCatalog.CloneAccessory(ItemCatalog.GetAccessoryTemplate("Crown of Valtar")));
            drops.Add(ItemCatalog.ClonePotion(ItemCatalog.GetPotionTemplate("Elixir")));
            drops.Add(WeaponFactory.CreateRandomDrop(_random, _player.Level + 4));
        }
        else
        {
            int lootBonus = monster.LootBonus;

            if (_random.Next(100) < 50 + lootBonus)
            {
                drops.Add(PotionFactory.CreateRandom(_random, _player.Level));
            }

            if (_random.Next(100) < 35 + lootBonus)
            {
                drops.Add(WeaponFactory.CreateRandomDrop(_random, _player.Level));
            }

            if (_random.Next(100) < 33 + lootBonus)
            {
                drops.Add(ArmorFactory.CreateRandomDrop(_random, _player.Level));
            }

            if (_random.Next(100) < 22 + lootBonus)
            {
                drops.Add(AccessoryFactory.CreateRandomDrop(_random, _player.Level));
            }

            if (_random.Next(100) < lootBonus)
            {
                drops.Add(RandomLootFactory.CreateBonusDrop(_random, _player.Level));
            }
        }

        if (drops.Count == 0)
        {
            ConsoleUi.WriteMutedLine($"{monster.Name} did not drop any items.");
            return;
        }

        foreach (Item drop in drops)
        {
            _player.AddItem(drop);
            ConsoleUi.WriteItemDrop(monster.Name, drop);

            if (ItemComparisonFormatter.IsClearUpgrade(drop, _player))
            {
                ConsoleUi.WriteMutedLine($"Suggestion: {drop.Name} looks stronger than your current gear.");
            }
        }
    }

    private void ShowPlayerStats()
    {
        if (_player is null)
        {
            return;
        }

        RenderWorldScreen("Player Stats", GameLocation.GuildHall, showHud: false, subtitle: $"{_player.Name}'s current battle record and build.");
        ConsoleUi.WriteBarLine("HP", _player.Health, _player.MaxHealth, ConsoleColor.Red);
        ConsoleUi.WriteBarLine("XP", _player.Experience, _player.ExperienceToNextLevel, ConsoleColor.Cyan);
        Console.WriteLine();
        ConsoleUi.WriteLabelValue("Level", _player.Level.ToString(), ConsoleColor.Yellow);
        ConsoleUi.WriteLabelValue("Gold", _player.Gold.ToString(), ConsoleColor.Yellow);
        ConsoleUi.WriteLabelValue("Base Attack", _player.BaseAttackPower.ToString(), ConsoleColor.Red);
        ConsoleUi.WriteLabelValue("Total Attack", _player.TotalAttackPower.ToString(), ConsoleColor.Red);
        ConsoleUi.WriteLabelValue("Accuracy", $"{_player.Accuracy}%", ConsoleColor.Green);
        ConsoleUi.WriteLabelValue("Defense", _player.Defense.ToString(), ConsoleColor.Blue);
        ConsoleUi.WriteLabelValue("Potions", _player.Potions.Count.ToString(), ConsoleColor.Magenta);
        ConsoleUi.WriteLabelValue("Monsters Defeated", _player.MonstersDefeated.ToString(), ConsoleColor.DarkYellow);
        ConsoleUi.WriteLabelValue("Bosses Defeated", _player.BossesDefeated.ToString(), ConsoleColor.DarkYellow);
        ConsoleUi.WriteLabelValue("Quests Completed", _player.CompletedQuestIds.Count.ToString(), ConsoleColor.Cyan);
        ConsoleUi.WriteLabelValue("Reputation", _player.TownReputation.ToString(), ConsoleColor.Green);
        ConsoleUi.WriteLabelValue("Win Streak", _player.WinStreak.ToString(), ConsoleColor.Yellow);
        ConsoleUi.WriteStatusLine(_player.StatusText);
        Console.WriteLine();
        ConsoleUi.WriteSection("Equipped Gear");
        ConsoleUi.WriteNamedItem("Weapon", _player.EquippedWeapon);
        ConsoleUi.WriteNamedItem("Armor", _player.EquippedArmor);
        ConsoleUi.WriteNamedItem("Accessory", _player.EquippedAccessory);
        Console.WriteLine();
        ConsoleUi.WriteSection("Battle Abilities");
        ConsoleUi.WriteMutedLine("Power Strike: heavy damage with a short cooldown.");
        ConsoleUi.WriteMutedLine("Focused Aim: boosts the next two attacks.");
        ConsoleUi.WriteMutedLine("Second Wind: restores health and clears status.");
        Pause();
    }

    private void ShowQuestJournal()
    {
        if (_player is null)
        {
            return;
        }

        RenderWorldScreen("Quest Journal", GameLocation.GuildHall, showHud: true, subtitle: "Guild contracts and personal milestones.");

        foreach (QuestSnapshot quest in QuestJournal.BuildSnapshots(_player))
        {
            ConsoleUi.WriteSection(quest.Name);
            ConsoleUi.WriteMutedLine(quest.Description);
            ConsoleUi.WriteLabelValue("Progress", $"{quest.CurrentProgress}/{quest.TargetProgress}", ConsoleColor.Cyan);
            ConsoleUi.WriteLabelValue("Reward", quest.RewardText, ConsoleColor.Yellow);
            ConsoleUi.WriteLabelValue("Status", quest.IsCompleted ? "Completed" : "In Progress", quest.IsCompleted ? ConsoleColor.Green : ConsoleColor.Yellow);
            Console.WriteLine();
        }

        Pause();
    }

    private void RestAtCamp()
    {
        if (_player is null)
        {
            return;
        }

        RenderWorldScreen("Camp", GameLocation.EmberCamp, showHud: true, subtitle: "A quiet place to recover between hunts.");
        Console.WriteLine("      /\\");
        Console.WriteLine("     /  \\");
        Console.WriteLine("    /____\\");
        Console.WriteLine("    |    |");
        Console.WriteLine("   /| /\\ |\\");
        Console.WriteLine("  /_|/  \\|_\\");
        Console.WriteLine();
        ConsoleUi.WriteMutedLine($"{_player.Name} takes a break at camp.");
        _player.RestAtCamp();
        AutoSave();
        Pause();
    }

    private void ShowInventoryMenu()
    {
        if (_player is null)
        {
            return;
        }

        bool inInventoryMenu = true;

        while (inInventoryMenu)
        {
            RenderWorldScreen("Inventory and Gear", GameLocation.TownSquare, showHud: true, subtitle: "Manage equipment, potions, and sale items.");
            ConsoleUi.WriteMenuOption("1", "View Inventory");
            ConsoleUi.WriteMenuOption("2", "Equip Weapon");
            ConsoleUi.WriteMenuOption("3", "Equip Armor");
            ConsoleUi.WriteMenuOption("4", "Equip Accessory");
            ConsoleUi.WriteMenuOption("5", "Use Potion");
            ConsoleUi.WriteMenuOption("6", "Sell Items");
            ConsoleUi.WriteMenuOption("7", "Return to Main Menu");
            ConsoleUi.WritePrompt("Choose an option: ");

            string? choice = ConsoleInput.ReadCommand();

            if (TryHandleScreenShortcut(choice, allowInventoryShortcut: false, allowMenuReturn: true, out bool closeInventory))
            {
                if (closeInventory)
                {
                    inInventoryMenu = false;
                }

                continue;
            }

            switch (choice)
            {
                case "1":
                    ShowInventoryContents();
                    break;
                case "2":
                    EquipWeaponFromInventory();
                    break;
                case "3":
                    EquipArmorFromInventory();
                    break;
                case "4":
                    EquipAccessoryFromInventory();
                    break;
                case "5":
                    UsePotionOutsideBattle();
                    break;
                case "6":
                    SellItemsMenu();
                    break;
                case "7":
                    inInventoryMenu = false;
                    break;
                default:
                    Console.WriteLine("Invalid choice. Try again.");
                    Pause();
                    break;
            }
        }
    }

    private void ShowInventoryContents()
    {
        if (_player is null)
        {
            return;
        }

        RenderWorldScreen("Inventory", GameLocation.TownSquare, showHud: true, subtitle: "Duplicate items are grouped here for faster reading.");
        PrintEquipmentSummary("Weapons", _player.Weapons, _player.EquippedWeapon);
        PrintEquipmentSummary("Armor", _player.Armors, _player.EquippedArmor);
        PrintEquipmentSummary("Accessories", _player.Accessories, _player.EquippedAccessory);
        PrintPotionList(_player.Potions);
        Pause();
    }

    private void EquipWeaponFromInventory()
    {
        if (_player is null)
        {
            return;
        }

        if (_player.Weapons.Count == 0)
        {
            Console.WriteLine("You do not have any weapons.");
            Pause();
            return;
        }

        RenderWorldScreen("Equip Weapon", GameLocation.IronforgeSmithy, showHud: true, subtitle: "Compare each weapon to your current loadout.");

        for (int i = 0; i < _player.Weapons.Count; i++)
        {
            Weapon weapon = _player.Weapons[i];
            string marker = ReferenceEquals(weapon, _player.EquippedWeapon) ? " [Equipped]" : string.Empty;
            ConsoleUi.WriteItemMenuLine(i + 1, weapon, $"{ItemComparisonFormatter.Build(weapon, _player)}{marker}");
        }

        ConsoleUi.WriteMenuOption((_player.Weapons.Count + 1).ToString(), "Cancel");
        ConsoleUi.WritePrompt("Choose a weapon: ");

        if (!int.TryParse(Console.ReadLine(), out int selection) ||
            selection < 1 ||
            selection > _player.Weapons.Count + 1)
        {
            Console.WriteLine("Invalid selection.");
            Pause();
            return;
        }

        if (selection == _player.Weapons.Count + 1)
        {
            return;
        }

        _player.EquippedWeapon = _player.Weapons[selection - 1];
        ConsoleUi.WriteSuccess($"{_player.Name} equipped {_player.EquippedWeapon.DisplayText}.");
        AutoSave();
        Pause();
    }

    private void EquipArmorFromInventory()
    {
        if (_player is null)
        {
            return;
        }

        if (_player.Armors.Count == 0)
        {
            Console.WriteLine("You do not have any armor.");
            Pause();
            return;
        }

        RenderWorldScreen("Equip Armor", GameLocation.IronforgeSmithy, showHud: true, subtitle: "Heavier gear trades mobility for protection.");

        for (int i = 0; i < _player.Armors.Count; i++)
        {
            Armor armor = _player.Armors[i];
            string marker = ReferenceEquals(armor, _player.EquippedArmor) ? " [Equipped]" : string.Empty;
            ConsoleUi.WriteItemMenuLine(i + 1, armor, $"{ItemComparisonFormatter.Build(armor, _player)}{marker}");
        }

        ConsoleUi.WriteMenuOption((_player.Armors.Count + 1).ToString(), "Cancel");
        ConsoleUi.WritePrompt("Choose armor: ");

        if (!int.TryParse(Console.ReadLine(), out int selection) ||
            selection < 1 ||
            selection > _player.Armors.Count + 1)
        {
            Console.WriteLine("Invalid selection.");
            Pause();
            return;
        }

        if (selection == _player.Armors.Count + 1)
        {
            return;
        }

        _player.EquippedArmor = _player.Armors[selection - 1];
        _player.ClampHealthToMax();
        ConsoleUi.WriteSuccess($"{_player.Name} equipped {_player.EquippedArmor.DisplayText}.");
        AutoSave();
        Pause();
    }

    private void EquipAccessoryFromInventory()
    {
        if (_player is null)
        {
            return;
        }

        RenderWorldScreen("Equip Accessory", GameLocation.WhisperMarket, showHud: true, subtitle: "Accessories add utility, not just raw power.");

        for (int i = 0; i < _player.Accessories.Count; i++)
        {
            Accessory accessory = _player.Accessories[i];
            string marker = ReferenceEquals(accessory, _player.EquippedAccessory) ? " [Equipped]" : string.Empty;
            ConsoleUi.WriteItemMenuLine(i + 1, accessory, $"{ItemComparisonFormatter.Build(accessory, _player)}{marker}");
        }

        int unequipOption = _player.Accessories.Count + 1;
        int cancelOption = _player.Accessories.Count + 2;
        ConsoleUi.WriteMenuOption(unequipOption.ToString(), "Unequip Accessory");
        ConsoleUi.WriteMenuOption(cancelOption.ToString(), "Cancel");
        ConsoleUi.WritePrompt("Choose an accessory: ");

        if (!int.TryParse(Console.ReadLine(), out int selection) ||
            selection < 1 ||
            selection > cancelOption)
        {
            Console.WriteLine("Invalid selection.");
            Pause();
            return;
        }

        if (selection == cancelOption)
        {
            return;
        }

        if (selection == unequipOption)
        {
            _player.EquippedAccessory = null;
            _player.ClampHealthToMax();
            ConsoleUi.WriteMutedLine("Accessory removed.");
            AutoSave();
            Pause();
            return;
        }

        if (_player.Accessories.Count == 0)
        {
            Console.WriteLine("You do not have any accessories.");
            Pause();
            return;
        }

        _player.EquippedAccessory = _player.Accessories[selection - 1];
        _player.ClampHealthToMax();
        ConsoleUi.WriteSuccess($"{_player.Name} equipped {_player.EquippedAccessory.DisplayText}.");
        AutoSave();
        Pause();
    }

    private void UsePotionOutsideBattle()
    {
        if (_player is null)
        {
            return;
        }

        RenderWorldScreen("Use Potion", GameLocation.EmberCamp, showHud: true, subtitle: "Choose a potion to recover before the next encounter.");

        if (_player.Potions.Count == 0)
        {
            Console.WriteLine("You do not have any potions.");
            Pause();
            return;
        }

        for (int i = 0; i < _player.Potions.Count; i++)
        {
            ConsoleUi.WriteItemMenuLine(i + 1, _player.Potions[i]);
        }

        ConsoleUi.WriteMenuOption((_player.Potions.Count + 1).ToString(), "Cancel");
        ConsoleUi.WritePrompt("Choose a potion: ");

        if (!int.TryParse(Console.ReadLine(), out int selection) ||
            selection < 1 ||
            selection > _player.Potions.Count + 1)
        {
            Console.WriteLine("Invalid selection.");
            Pause();
            return;
        }

        if (selection == _player.Potions.Count + 1)
        {
            return;
        }

        Potion potion = _player.Potions[selection - 1];
        _player.Potions.RemoveAt(selection - 1);
        int healedAmount = _player.RestoreHealth(potion.HealAmount);
        ConsoleUi.WriteSuccess($"{_player.Name} drinks {potion.Name} and restores {healedAmount} health.");
        AutoSave();
        Pause();
    }

    private void SellItemsMenu()
    {
        if (_player is null)
        {
            return;
        }

        bool selling = true;

        while (selling)
        {
            RenderWorldScreen("Sell Items", GameLocation.WhisperMarket, showHud: true, subtitle: "Merchants buy below market price, so choose carefully.");
            ConsoleUi.WriteLabelValue("Gold", _player.Gold.ToString(), ConsoleColor.Yellow);
            Console.WriteLine();
            ConsoleUi.WriteMenuOption("1", "Sell Weapon");
            ConsoleUi.WriteMenuOption("2", "Sell Armor");
            ConsoleUi.WriteMenuOption("3", "Sell Accessory");
            ConsoleUi.WriteMenuOption("4", "Sell Potion");
            ConsoleUi.WriteMenuOption("5", "Return");
            ConsoleUi.WritePrompt("Choose an option: ");

            string? choice = ConsoleInput.ReadCommand();

            if (TryHandleScreenShortcut(choice, allowInventoryShortcut: false, allowMenuReturn: true, out bool closeSellMenu))
            {
                if (closeSellMenu)
                {
                    selling = false;
                }

                continue;
            }

            switch (choice)
            {
                case "1":
                    SellWeapon();
                    break;
                case "2":
                    SellArmor();
                    break;
                case "3":
                    SellAccessory();
                    break;
                case "4":
                    SellPotion();
                    break;
                case "5":
                    selling = false;
                    break;
                default:
                    Console.WriteLine("Invalid choice. Try again.");
                    Pause();
                    break;
            }
        }
    }

    private void SellWeapon()
    {
        if (_player is null)
        {
            return;
        }

        if (_player.Weapons.Count == 0)
        {
            Console.WriteLine("No weapons available to sell.");
            Pause();
            return;
        }

        RenderWorldScreen("Sell Weapon", GameLocation.WhisperMarket, showHud: true, subtitle: "Marked equipment needs confirmation before sale.");

        for (int i = 0; i < _player.Weapons.Count; i++)
        {
            Weapon weapon = _player.Weapons[i];
            string marker = ReferenceEquals(weapon, _player.EquippedWeapon) ? " [Equipped]" : string.Empty;
            ConsoleUi.WriteItemSaleLine(i + 1, weapon, weapon.SellPrice, marker);
        }

        ConsoleUi.WriteMenuOption((_player.Weapons.Count + 1).ToString(), "Cancel");
        ConsoleUi.WritePrompt("Choose a weapon: ");

        if (!int.TryParse(Console.ReadLine(), out int selection) ||
            selection < 1 ||
            selection > _player.Weapons.Count + 1)
        {
            Console.WriteLine("Invalid selection.");
            Pause();
            return;
        }

        if (selection == _player.Weapons.Count + 1)
        {
            return;
        }

        Weapon weaponToSell = _player.Weapons[selection - 1];

        if (ReferenceEquals(_player.EquippedWeapon, weaponToSell))
        {
            if (!ConfirmAction($"Sell equipped weapon {weaponToSell.Name}?"))
            {
                ConsoleUi.WriteMutedLine("Sale cancelled.");
                Pause();
                return;
            }

            _player.EquippedWeapon = null;
        }

        _player.Gold += weaponToSell.SellPrice;
        _player.Weapons.RemoveAt(selection - 1);
        ConsoleUi.WriteSuccess($"{_player.Name} sold {weaponToSell.Name} for {weaponToSell.SellPrice} gold.");
        AutoSave();
        Pause();
    }

    private void SellArmor()
    {
        if (_player is null)
        {
            return;
        }

        if (_player.Armors.Count == 0)
        {
            Console.WriteLine("No armor available to sell.");
            Pause();
            return;
        }

        RenderWorldScreen("Sell Armor", GameLocation.WhisperMarket, showHud: true, subtitle: "Marked equipment needs confirmation before sale.");

        for (int i = 0; i < _player.Armors.Count; i++)
        {
            Armor armor = _player.Armors[i];
            string marker = ReferenceEquals(armor, _player.EquippedArmor) ? " [Equipped]" : string.Empty;
            ConsoleUi.WriteItemSaleLine(i + 1, armor, armor.SellPrice, marker);
        }

        ConsoleUi.WriteMenuOption((_player.Armors.Count + 1).ToString(), "Cancel");
        ConsoleUi.WritePrompt("Choose armor: ");

        if (!int.TryParse(Console.ReadLine(), out int selection) ||
            selection < 1 ||
            selection > _player.Armors.Count + 1)
        {
            Console.WriteLine("Invalid selection.");
            Pause();
            return;
        }

        if (selection == _player.Armors.Count + 1)
        {
            return;
        }

        Armor armorToSell = _player.Armors[selection - 1];

        if (ReferenceEquals(_player.EquippedArmor, armorToSell))
        {
            if (!ConfirmAction($"Sell equipped armor {armorToSell.Name}?"))
            {
                ConsoleUi.WriteMutedLine("Sale cancelled.");
                Pause();
                return;
            }

            _player.EquippedArmor = null;
        }

        _player.Gold += armorToSell.SellPrice;
        _player.Armors.RemoveAt(selection - 1);
        _player.ClampHealthToMax();
        ConsoleUi.WriteSuccess($"{_player.Name} sold {armorToSell.Name} for {armorToSell.SellPrice} gold.");
        AutoSave();
        Pause();
    }

    private void SellAccessory()
    {
        if (_player is null)
        {
            return;
        }

        if (_player.Accessories.Count == 0)
        {
            Console.WriteLine("No accessories available to sell.");
            Pause();
            return;
        }

        RenderWorldScreen("Sell Accessory", GameLocation.WhisperMarket, showHud: true, subtitle: "Marked equipment needs confirmation before sale.");

        for (int i = 0; i < _player.Accessories.Count; i++)
        {
            Accessory accessory = _player.Accessories[i];
            string marker = ReferenceEquals(accessory, _player.EquippedAccessory) ? " [Equipped]" : string.Empty;
            ConsoleUi.WriteItemSaleLine(i + 1, accessory, accessory.SellPrice, marker);
        }

        ConsoleUi.WriteMenuOption((_player.Accessories.Count + 1).ToString(), "Cancel");
        ConsoleUi.WritePrompt("Choose an accessory: ");

        if (!int.TryParse(Console.ReadLine(), out int selection) ||
            selection < 1 ||
            selection > _player.Accessories.Count + 1)
        {
            Console.WriteLine("Invalid selection.");
            Pause();
            return;
        }

        if (selection == _player.Accessories.Count + 1)
        {
            return;
        }

        Accessory accessoryToSell = _player.Accessories[selection - 1];

        if (ReferenceEquals(_player.EquippedAccessory, accessoryToSell))
        {
            if (!ConfirmAction($"Sell equipped accessory {accessoryToSell.Name}?"))
            {
                ConsoleUi.WriteMutedLine("Sale cancelled.");
                Pause();
                return;
            }

            _player.EquippedAccessory = null;
        }

        _player.Gold += accessoryToSell.SellPrice;
        _player.Accessories.RemoveAt(selection - 1);
        _player.ClampHealthToMax();
        ConsoleUi.WriteSuccess($"{_player.Name} sold {accessoryToSell.Name} for {accessoryToSell.SellPrice} gold.");
        AutoSave();
        Pause();
    }

    private void SellPotion()
    {
        if (_player is null)
        {
            return;
        }

        if (_player.Potions.Count == 0)
        {
            Console.WriteLine("No potions available to sell.");
            Pause();
            return;
        }

        RenderWorldScreen("Sell Potion", GameLocation.WhisperMarket, showHud: true, subtitle: "Potions sell cheaply, so stock only what you need.");

        for (int i = 0; i < _player.Potions.Count; i++)
        {
            Potion potion = _player.Potions[i];
            ConsoleUi.WriteItemSaleLine(i + 1, potion, potion.SellPrice);
        }

        ConsoleUi.WriteMenuOption((_player.Potions.Count + 1).ToString(), "Cancel");
        ConsoleUi.WritePrompt("Choose a potion: ");

        if (!int.TryParse(Console.ReadLine(), out int selection) ||
            selection < 1 ||
            selection > _player.Potions.Count + 1)
        {
            Console.WriteLine("Invalid selection.");
            Pause();
            return;
        }

        if (selection == _player.Potions.Count + 1)
        {
            return;
        }

        Potion potionToSell = _player.Potions[selection - 1];
        _player.Gold += potionToSell.SellPrice;
        _player.Potions.RemoveAt(selection - 1);
        ConsoleUi.WriteSuccess($"{_player.Name} sold {potionToSell.Name} for {potionToSell.SellPrice} gold.");
        AutoSave();
        Pause();
    }

    private void ShowShopMenu()
    {
        if (_player is null)
        {
            return;
        }

        bool inShop = true;

        while (inShop)
        {
            RenderWorldScreen("Shop", GameLocation.WhisperMarket, showHud: true, subtitle: "Browse the market or step into the smithy for heavier gear.");
            ConsoleUi.WriteMenuOption("1", "Buy Weapon");
            ConsoleUi.WriteMenuOption("2", "Buy Armor");
            ConsoleUi.WriteMenuOption("3", "Buy Accessory");
            ConsoleUi.WriteMenuOption("4", "Buy Potion");
            ConsoleUi.WriteMenuOption("5", "Sell Items");
            ConsoleUi.WriteMenuOption("6", "Return to Main Menu");
            ConsoleUi.WritePrompt("Choose an option: ");

            string? choice = ConsoleInput.ReadCommand();

            if (TryHandleScreenShortcut(choice, allowInventoryShortcut: true, allowMenuReturn: true, out bool closeShop))
            {
                if (closeShop)
                {
                    inShop = false;
                }

                continue;
            }

            switch (choice)
            {
                case "1":
                    BuyWeapon();
                    break;
                case "2":
                    BuyArmor();
                    break;
                case "3":
                    BuyAccessory();
                    break;
                case "4":
                    BuyPotion();
                    break;
                case "5":
                    SellItemsMenu();
                    break;
                case "6":
                    inShop = false;
                    break;
                default:
                    Console.WriteLine("Invalid choice. Try again.");
                    Pause();
                    break;
            }
        }
    }

    private void BuyWeapon()
    {
        if (_player is null)
        {
            return;
        }

        RenderWorldScreen("Weapon Shop", GameLocation.IronforgeSmithy, showHud: true, subtitle: "Rowan's forge favors raw attack upgrades.");

        for (int i = 0; i < ItemCatalog.ShopWeapons.Count; i++)
        {
            Weapon weapon = ItemCatalog.ShopWeapons[i];
            ConsoleUi.WriteItemCostLine(i + 1, weapon, weapon.Cost);
            ConsoleUi.WriteMutedLine($"   Compare:{ItemComparisonFormatter.Build(weapon, _player)}");
        }

        ConsoleUi.WriteMenuOption((ItemCatalog.ShopWeapons.Count + 1).ToString(), "Cancel");
        ConsoleUi.WritePrompt("Choose a weapon to buy: ");

        if (!int.TryParse(Console.ReadLine(), out int selection))
        {
            Console.WriteLine("Please enter a valid number.");
            Pause();
            return;
        }

        if (selection == ItemCatalog.ShopWeapons.Count + 1)
        {
            return;
        }

        if (selection < 1 || selection > ItemCatalog.ShopWeapons.Count)
        {
            Console.WriteLine("That weapon does not exist.");
            Pause();
            return;
        }

        Weapon chosenWeapon = ItemCatalog.ShopWeapons[selection - 1];

        if (_player.Gold < chosenWeapon.Cost)
        {
            Console.WriteLine("Not enough gold.");
            Pause();
            return;
        }

        _player.Gold -= chosenWeapon.Cost;
        _player.AddWeapon(ItemCatalog.CloneWeapon(chosenWeapon));
        ConsoleUi.WriteSuccess($"{_player.Name} bought {chosenWeapon.DisplayText}.");
        AutoSave();
        Pause();
    }

    private void BuyArmor()
    {
        if (_player is null)
        {
            return;
        }

        RenderWorldScreen("Armor Shop", GameLocation.IronforgeSmithy, showHud: true, subtitle: "Better armor reduces damage and steadies long fights.");

        for (int i = 0; i < ItemCatalog.ShopArmors.Count; i++)
        {
            Armor armor = ItemCatalog.ShopArmors[i];
            ConsoleUi.WriteItemCostLine(i + 1, armor, armor.Cost);
            ConsoleUi.WriteMutedLine($"   Compare:{ItemComparisonFormatter.Build(armor, _player)}");
        }

        ConsoleUi.WriteMenuOption((ItemCatalog.ShopArmors.Count + 1).ToString(), "Cancel");
        ConsoleUi.WritePrompt("Choose armor to buy: ");

        if (!int.TryParse(Console.ReadLine(), out int selection))
        {
            Console.WriteLine("Please enter a valid number.");
            Pause();
            return;
        }

        if (selection == ItemCatalog.ShopArmors.Count + 1)
        {
            return;
        }

        if (selection < 1 || selection > ItemCatalog.ShopArmors.Count)
        {
            Console.WriteLine("That armor does not exist.");
            Pause();
            return;
        }

        Armor chosenArmor = ItemCatalog.ShopArmors[selection - 1];

        if (_player.Gold < chosenArmor.Cost)
        {
            Console.WriteLine("Not enough gold.");
            Pause();
            return;
        }

        _player.Gold -= chosenArmor.Cost;
        _player.AddArmor(ItemCatalog.CloneArmor(chosenArmor));
        ConsoleUi.WriteSuccess($"{_player.Name} bought {chosenArmor.DisplayText}.");
        AutoSave();
        Pause();
    }

    private void BuyAccessory()
    {
        if (_player is null)
        {
            return;
        }

        RenderWorldScreen("Accessory Shop", GameLocation.WhisperMarket, showHud: true, subtitle: "Accessories change your build more subtly than weapons.");

        for (int i = 0; i < ItemCatalog.ShopAccessories.Count; i++)
        {
            Accessory accessory = ItemCatalog.ShopAccessories[i];
            ConsoleUi.WriteItemCostLine(i + 1, accessory, accessory.Cost);
            ConsoleUi.WriteMutedLine($"   Compare:{ItemComparisonFormatter.Build(accessory, _player)}");
        }

        ConsoleUi.WriteMenuOption((ItemCatalog.ShopAccessories.Count + 1).ToString(), "Cancel");
        ConsoleUi.WritePrompt("Choose an accessory to buy: ");

        if (!int.TryParse(Console.ReadLine(), out int selection))
        {
            Console.WriteLine("Please enter a valid number.");
            Pause();
            return;
        }

        if (selection == ItemCatalog.ShopAccessories.Count + 1)
        {
            return;
        }

        if (selection < 1 || selection > ItemCatalog.ShopAccessories.Count)
        {
            Console.WriteLine("That accessory does not exist.");
            Pause();
            return;
        }

        Accessory chosenAccessory = ItemCatalog.ShopAccessories[selection - 1];

        if (_player.Gold < chosenAccessory.Cost)
        {
            Console.WriteLine("Not enough gold.");
            Pause();
            return;
        }

        _player.Gold -= chosenAccessory.Cost;
        _player.AddAccessory(ItemCatalog.CloneAccessory(chosenAccessory));
        ConsoleUi.WriteSuccess($"{_player.Name} bought {chosenAccessory.DisplayText}.");
        AutoSave();
        Pause();
    }

    private void BuyPotion()
    {
        if (_player is null)
        {
            return;
        }

        RenderWorldScreen("Potion Shop", GameLocation.WhisperMarket, showHud: true, subtitle: "Reliable healing is often better than a lucky gamble.");

        for (int i = 0; i < ItemCatalog.ShopPotions.Count; i++)
        {
            Potion potion = ItemCatalog.ShopPotions[i];
            ConsoleUi.WriteItemCostLine(i + 1, potion, potion.Cost);
        }

        ConsoleUi.WriteMenuOption((ItemCatalog.ShopPotions.Count + 1).ToString(), "Cancel");
        ConsoleUi.WritePrompt("Choose a potion to buy: ");

        if (!int.TryParse(Console.ReadLine(), out int selection))
        {
            Console.WriteLine("Please enter a valid number.");
            Pause();
            return;
        }

        if (selection == ItemCatalog.ShopPotions.Count + 1)
        {
            return;
        }

        if (selection < 1 || selection > ItemCatalog.ShopPotions.Count)
        {
            Console.WriteLine("That potion does not exist.");
            Pause();
            return;
        }

        Potion chosenPotion = ItemCatalog.ShopPotions[selection - 1];

        if (_player.Gold < chosenPotion.Cost)
        {
            Console.WriteLine("Not enough gold.");
            Pause();
            return;
        }

        _player.Gold -= chosenPotion.Cost;
        _player.AddPotion(ItemCatalog.ClonePotion(chosenPotion));
        ConsoleUi.WriteSuccess($"{_player.Name} bought {chosenPotion.DisplayText}.");
        AutoSave();
        Pause();
    }

    private void SaveCurrentGame(bool showMessage = true)
    {
        if (_player is null)
        {
            return;
        }

        if (showMessage && SaveSystem.SaveExists() && !ConfirmAction("Overwrite the existing save file?"))
        {
            ConsoleUi.WriteMutedLine("Save cancelled.");
            Pause();
            return;
        }

        SaveSystem.Save(_player);

        if (showMessage)
        {
            ConsoleUi.WriteSuccess("Game saved.");
            Pause();
        }
    }

    private void AutoSave()
    {
        if (_player is not null && _player.IsAlive)
        {
            SaveSystem.Save(_player);
        }
    }

    private bool TryLoadSavedGame()
    {
        _player = SaveSystem.Load();

        if (_player is null)
        {
            return false;
        }

        Console.WriteLine($"Loaded {_player.Name}, level {_player.Level}.");
        Pause();
        return true;
    }

    private void RenderWorldScreen(string title, GameLocation location, bool showHud = true, string? subtitle = null, bool showShortcuts = true)
    {
        if (_player is not null)
        {
            _player.CurrentLocation = location;
        }

        ConsoleHelper.ClearScreen();
        WorldSnapshot snapshot = WorldFlavorFactory.CreateSnapshot(_random, location);
        ConsoleUi.WriteHeader(title, snapshot.LocationName);
        ConsoleUi.WriteLabelValue("Time", snapshot.TimeOfDay, ConsoleColor.Cyan);
        ConsoleUi.WriteLabelValue("Weather", snapshot.Weather, ConsoleColor.Cyan);
        ConsoleUi.WriteMutedLine(snapshot.AmbientLine);

        if (!string.IsNullOrWhiteSpace(snapshot.NpcLine))
        {
            ConsoleUi.WriteMutedLine(snapshot.NpcLine);
        }

        if (!string.IsNullOrWhiteSpace(subtitle))
        {
            ConsoleUi.WriteMutedLine(subtitle);
        }

        if (showShortcuts)
        {
            ConsoleUi.WriteMutedLine("Shortcuts: I inventory | Q quests | S save | H help | M menu");
        }

        Console.WriteLine();

        if (showHud)
        {
            RenderPlayerSummary();
        }
    }

    private bool TryHandleScreenShortcut(string? input, bool allowInventoryShortcut, bool allowMenuReturn, out bool closeCurrentScreen)
    {
        closeCurrentScreen = false;
        string normalized = input?.Trim().ToLowerInvariant() ?? string.Empty;

        switch (normalized)
        {
            case "i" when allowInventoryShortcut:
                ShowInventoryMenu();
                return true;
            case "q":
                ShowQuestJournal();
                return true;
            case "s":
                SaveCurrentGame();
                return true;
            case "h":
                ShowHelpScreen();
                return true;
            case "m" when allowMenuReturn:
                closeCurrentScreen = true;
                return true;
            case "x":
                if (ConfirmAction("Exit the game now?"))
                {
                    SaveCurrentGame(false);
                    _isRunning = false;
                    closeCurrentScreen = true;
                }

                return true;
            default:
                return false;
        }
    }

    private void ShowHelpScreen()
    {
        RenderWorldScreen("Help", GameLocation.GuildHall, showHud: true, subtitle: "A quick reference for stats, controls, and useful habits.");
        ConsoleUi.WriteSection("Stats");
        ConsoleUi.WriteMutedLine("Attack raises your outgoing damage.");
        ConsoleUi.WriteMutedLine("Defense reduces incoming damage but never below 1.");
        ConsoleUi.WriteMutedLine("Accuracy controls hit chance and escape reliability.");
        ConsoleUi.WriteMutedLine("Burn and poison deal damage at the start of a turn.");
        Console.WriteLine();
        ConsoleUi.WriteSection("Shortcuts");
        ConsoleUi.WriteMutedLine("I opens inventory from most town screens.");
        ConsoleUi.WriteMutedLine("Q opens the quest journal.");
        ConsoleUi.WriteMutedLine("S saves immediately.");
        ConsoleUi.WriteMutedLine("H opens this help screen.");
        ConsoleUi.WriteMutedLine("M returns to the previous menu.");
        Console.WriteLine();
        ConsoleUi.WriteSection("Combat Advice");
        ConsoleUi.WriteMutedLine("Use Focused Aim when accuracy penalties or evasive enemies are a problem.");
        ConsoleUi.WriteMutedLine("Block is best when a boss or elite telegraphs a heavy swing.");
        ConsoleUi.WriteMutedLine("Second Wind clears status and can rescue a bad fight.");
        Pause();
    }

    private static bool ConfirmAction(string prompt)
    {
        ConsoleUi.WritePrompt($"{prompt} [y/n]: ");
        return ConsoleInput.ReadConfirmation();
    }

    private static void PrintEquipmentList<T>(string title, List<T> items, T? equippedItem) where T : Item
    {
        ConsoleUi.WriteSection(title);

        if (items.Count == 0)
        {
            ConsoleUi.WriteMutedLine("None");
            Console.WriteLine();
            return;
        }

        for (int i = 0; i < items.Count; i++)
        {
            string marker = ReferenceEquals(items[i], equippedItem) ? " [Equipped]" : string.Empty;
            ConsoleUi.WriteItemMenuLine(i + 1, items[i], marker);
        }

        Console.WriteLine();
    }

    private static void PrintEquipmentSummary<T>(string title, List<T> items, T? equippedItem) where T : Item
    {
        ConsoleUi.WriteSection(title);

        if (items.Count == 0)
        {
            ConsoleUi.WriteMutedLine("None");
            Console.WriteLine();
            return;
        }

        Dictionary<string, (int Count, bool Equipped)> grouped = new();

        foreach (T item in items)
        {
            string key = item.DisplayText;
            bool isEquipped = ReferenceEquals(item, equippedItem);

            if (!grouped.TryGetValue(key, out (int Count, bool Equipped) entry))
            {
                grouped[key] = (1, isEquipped);
                continue;
            }

            grouped[key] = (entry.Count + 1, entry.Equipped || isEquipped);
        }

        foreach (KeyValuePair<string, (int Count, bool Equipped)> entry in grouped)
        {
            string suffix = entry.Value.Equipped ? $" x{entry.Value.Count} [Equipped]" : $" x{entry.Value.Count}";
            ConsoleUi.WritePotionCountLine(entry.Key, entry.Value.Count);

            if (entry.Value.Equipped)
            {
                ConsoleUi.WriteMutedLine("  One copy is currently equipped.");
            }
        }

        Console.WriteLine();
    }

    private static void PrintPotionList(List<Potion> potions)
    {
        ConsoleUi.WriteSection("Potions");

        if (potions.Count == 0)
        {
            ConsoleUi.WriteMutedLine("None");
            Console.WriteLine();
            return;
        }

        Dictionary<string, int> counts = new();

        foreach (Potion potion in potions)
        {
            if (!counts.ContainsKey(potion.DisplayText))
            {
                counts[potion.DisplayText] = 0;
            }

            counts[potion.DisplayText]++;
        }

        foreach (KeyValuePair<string, int> entry in counts)
        {
            ConsoleUi.WritePotionCountLine(entry.Key, entry.Value);
        }

        Console.WriteLine();
    }

    private void RenderPlayerSummary()
    {
        if (_player is null)
        {
            return;
        }

        QuestDefinition? activeQuest = QuestJournal.GetActiveQuest(_player);
        ConsoleUi.WriteBarLine("HP", _player.Health, _player.MaxHealth, ConsoleColor.Red);
        ConsoleUi.WriteBarLine("XP", _player.Experience, _player.ExperienceToNextLevel, ConsoleColor.Cyan);
        ConsoleUi.WriteCompactStats(_player.Level, _player.Gold, _player.TotalAttackPower, _player.Defense, _player.Accuracy, _player.Potions.Count);
        ConsoleUi.WriteLabelValue("Quests", $"{_player.CompletedQuestIds.Count}/{QuestJournal.Definitions.Count}", ConsoleColor.Cyan);
        ConsoleUi.WriteLabelValue("Location", WorldFlavorFactory.GetLocationName(_player.CurrentLocation), ConsoleColor.White);
        ConsoleUi.WriteLabelValue("Reputation", _player.TownReputation.ToString(), ConsoleColor.Green);
        ConsoleUi.WriteLabelValue("Win Streak", _player.WinStreak.ToString(), ConsoleColor.Yellow);
        ConsoleUi.WriteLabelValue("Active Quest", activeQuest?.Name ?? "All quests complete", ConsoleColor.Cyan);
        ConsoleUi.WriteNamedItem("Weapon", _player.EquippedWeapon);
        ConsoleUi.WriteNamedItem("Armor", _player.EquippedArmor);
        ConsoleUi.WriteNamedItem("Accessory", _player.EquippedAccessory);
        ConsoleUi.WriteDivider();
    }

    private string GetVictoryFlavor(Monster monster)
    {
        if (_player is null)
        {
            return "The battle is over.";
        }

        if (_player.Health >= (_player.MaxHealth * 3 / 4))
        {
            return $"Clean win. {_player.Name} barely looks slowed down after defeating {monster.Name}.";
        }

        if (_player.Health <= Math.Max(15, _player.MaxHealth / 4))
        {
            return $"Barely survived. {_player.Name} staggers away from {monster.Name}'s defeat.";
        }

        if (_player.WinStreak >= 3)
        {
            return $"Momentum builds. {_player.Name} is starting to look unstoppable.";
        }

        return $"{monster.Name} falls, and the road ahead opens a little further.";
    }

    private static string ReadRequiredInput()
    {
        while (true)
        {
            string? input = Console.ReadLine();

            if (!string.IsNullOrWhiteSpace(input))
            {
                return input.Trim();
            }

            Console.Write("Please enter a valid name: ");
        }
    }

    private static void Pause()
    {
        Console.WriteLine();
        Console.WriteLine("Press any key to continue...");
        ConsoleInput.WaitForAnyKey();
    }
}

public class BattleSystem
{
    private readonly Random _random;
    private const int MaxBattleLogEntries = 7;

    public BattleSystem(Random random)
    {
        _random = random;
    }

    public bool StartBattle(Player player, Monster monster, EncounterContext encounter, List<string>? preBattleMessages = null)
    {
        bool playerWon = false;
        bool playerBlocked = false;
        bool isFirstTurn = true;
        BattleState state = new();
        List<BattleLogEntry> battleLog = new();

        TrySetCursorVisibility(false);

        try
        {
            AddBattleLogEntry(battleLog, $"A wild {monster.Name} appears.", ConsoleColor.White);

            if (preBattleMessages is not null)
            {
                foreach (string message in preBattleMessages)
                {
                    AddBattleLogEntry(battleLog, message, ConsoleColor.Cyan);
                }
            }

            AddBattleLogEntry(battleLog, encounter.Description, ConsoleColor.DarkGray);
            AddBattleLogEntry(battleLog, monster.AbilityDescription, ConsoleColor.DarkMagenta);
            AddBattleLogEntry(battleLog, monster.GetOpeningTaunt(_random), ConsoleColor.Magenta);

            while (player.IsAlive && monster.IsAlive)
            {
                if (!isFirstTurn)
                {
                    state.AdvanceTurnCooldowns();
                }

                isFirstTurn = false;

                if (ProcessStatus(player, battleLog))
                {
                    break;
                }

                if (ProcessStatus(monster, battleLog))
                {
                    AddBattleLogEntry(battleLog, $"{monster.Name} collapses from the lingering effect.", ConsoleColor.Green);
                    playerWon = true;
                    break;
                }

                RenderBattleScreen(player, monster, encounter, state, battleLog);
                ConsoleUi.WriteMenuOption("1", "Attack");
                ConsoleUi.WriteMenuOption("2", "Block");
                ConsoleUi.WriteMenuOption("3", "Use Potion");
                ConsoleUi.WriteMenuOption("4", "Use Ability");
                ConsoleUi.WriteMenuOption("5", "Run Away");
                ConsoleUi.WritePrompt("Choose an action: ");

                string? action = ConsoleInput.ReadCommand();
                bool escaped = false;
                bool turnConsumed = true;
                playerBlocked = false;

                switch (action)
                {
                    case "1":
                        PerformPlayerAttack(player, monster, encounter, state, battleLog);
                        break;
                    case "2":
                        playerBlocked = true;
                        AddBattleLogEntry(battleLog, $"{player.Name} braces for the next attack.", ConsoleColor.Yellow);
                        break;
                    case "3":
                        turnConsumed = UsePotionInBattle(player, encounter, state, monster, battleLog);
                        break;
                    case "4":
                        turnConsumed = UseAbility(player, monster, encounter, state, battleLog);
                        break;
                    case "5":
                        escaped = AttemptEscape(player, monster, encounter, state, battleLog);
                        break;
                    default:
                        AddBattleLogEntry(battleLog, "Invalid action. Enter 1-5 to choose a valid combat move.", ConsoleColor.Yellow);
                        turnConsumed = false;
                        break;
                }

                if (escaped)
                {
                    RenderBattleScreen(player, monster, encounter, state, battleLog);
                    return false;
                }

                if (!turnConsumed)
                {
                    continue;
                }

                if (!monster.IsAlive)
                {
                    AddBattleLogEntry(battleLog, $"{monster.Name} has been defeated.", ConsoleColor.Green);
                    playerWon = true;
                    break;
                }

                PerformMonsterTurn(player, monster, playerBlocked, encounter, battleLog);
            }

            RenderBattleScreen(player, monster, encounter, state, battleLog);
            return playerWon;
        }
        finally
        {
            TrySetCursorVisibility(true);
        }
    }

    private void RenderBattleScreen(Player player, Monster monster, EncounterContext encounter, BattleState state, List<BattleLogEntry> battleLog)
    {
        ConsoleHelper.ClearScreen();
        ConsoleUi.WriteHeader("Battlefield", encounter.Name);
        ConsoleUi.WriteMutedLine(encounter.Description);

        if (encounter.GoldBonusPercent > 0)
        {
            ConsoleUi.WriteMutedLine($"+{encounter.GoldBonusPercent}% gold from this battle.");
        }

        Console.WriteLine();
        ConsoleUi.WriteCombatantPanel(
            player.Name,
            player.Health,
            player.MaxHealth,
            player.TotalAttackPower,
            player.Defense,
            GetModifiedAccuracy(player, GetPlayerAccuracyBonus(encounter, state)),
            player.StatusText,
            true);
        ConsoleUi.WriteCombatantPanel(
            monster.Name,
            monster.Health,
            monster.MaxHealth,
            monster.TotalAttackPower,
            monster.Defense,
            GetModifiedAccuracy(monster, encounter.MonsterAccuracyBonus),
            monster.StatusText,
            false);
        ConsoleUi.WriteNamedItem("Enemy Weapon", monster.EquippedWeapon);
        ConsoleUi.WriteNamedItem("Enemy Armor", monster.EquippedArmor);
        Console.WriteLine();
        Console.WriteLine(monster.AsciiArt);
        Console.WriteLine();
        ConsoleUi.WriteSection("Abilities");
        ConsoleUi.WriteMutedLine($"Power Strike CD: {FormatCooldown(state.PowerStrikeCooldown)}");
        ConsoleUi.WriteMutedLine($"Focused Aim CD: {FormatCooldown(state.FocusCooldown)} | Buff Charges: {state.FocusChargesRemaining}");
        ConsoleUi.WriteMutedLine($"Second Wind CD: {FormatCooldown(state.SecondWindCooldown)}");
        if (player.MonstersDefeated < 2)
        {
            ConsoleUi.WriteMutedLine("Tip: Focused Aim helps against fog, evasive enemies, and bad streaks.");
        }
        Console.WriteLine();
        ConsoleUi.WriteSection("Recent Events");

        foreach (BattleLogEntry entry in battleLog)
        {
            ConsoleUi.WriteLineWithColor(entry.Text, entry.Color);
        }

        Console.WriteLine();
    }

    private bool ProcessStatus(Character character, List<BattleLogEntry> battleLog)
    {
        if (character.ActiveStatus == StatusEffectType.None)
        {
            return false;
        }

        int damage = character.ProcessStatusEffectTurn(out string message);
        AddBattleLogEntry(battleLog, message, ConsoleColor.DarkMagenta);
        return damage > 0 && !character.IsAlive;
    }

    private void PerformPlayerAttack(Player player, Monster monster, EncounterContext encounter, BattleState state, List<BattleLogEntry> battleLog)
    {
        int accuracyBonus = GetPlayerAccuracyBonus(encounter, state);
        int critBonus = GetPlayerCritBonus(encounter, state);
        ConsumeFocusCharge(state, battleLog);

        if (!RollHit(player, accuracyBonus))
        {
            AddBattleLogEntry(battleLog, $"{player.Name} attacks, but misses.", ConsoleColor.Yellow);
            return;
        }

        int damage = player.RollAttackDamage(_random);

        if (player.CheckForCrit(_random, critBonus))
        {
            damage *= 2;
            AddBattleLogEntry(battleLog, "Critical hit!", ConsoleColor.Magenta);
        }

        int finalDamage = monster.TakeDamage(damage);
        AddBattleLogEntry(battleLog, $"{player.Name} hits {monster.Name} for {finalDamage} damage.", ConsoleColor.Red);
        TryAddLowHealthRemark(monster, battleLog);

        string? statusMessage = player.TryInflictStatusOnHit(monster, _random);

        if (!string.IsNullOrWhiteSpace(statusMessage))
        {
            AddBattleLogEntry(battleLog, statusMessage, ConsoleColor.DarkMagenta);
        }
    }

    private void PerformMonsterTurn(Player player, Monster monster, bool playerBlocked, EncounterContext encounter, List<BattleLogEntry> battleLog)
    {
        if (!player.IsAlive || !monster.IsAlive)
        {
            return;
        }

        foreach (string abilityMessage in monster.UseSpecialAbility(_random))
        {
            AddBattleLogEntry(battleLog, abilityMessage, ConsoleColor.Magenta);
        }

        if (!RollHit(monster, encounter.MonsterAccuracyBonus))
        {
            AddBattleLogEntry(battleLog, $"{monster.Name} attacks, but misses.", ConsoleColor.Yellow);
            return;
        }

        int damage = monster.RollAttackDamage(_random);

        if (playerBlocked)
        {
            damage = Math.Max(1, damage / 2);
            AddBattleLogEntry(battleLog, $"{player.Name}'s block reduces the incoming damage.", ConsoleColor.Yellow);
        }

        int finalDamage = player.TakeDamage(damage);
        AddBattleLogEntry(battleLog, $"{monster.Name} attacks {player.Name} for {finalDamage} damage.", ConsoleColor.Red);

        string? statusMessage = monster.TryInflictStatusOnHit(player, _random);

        if (!string.IsNullOrWhiteSpace(statusMessage))
        {
            AddBattleLogEntry(battleLog, statusMessage, ConsoleColor.DarkMagenta);
        }
    }

    private bool UsePotionInBattle(Player player, EncounterContext encounter, BattleState state, Monster monster, List<BattleLogEntry> battleLog)
    {
        if (player.Potions.Count == 0)
        {
            AddBattleLogEntry(battleLog, "No potions available.", ConsoleColor.Yellow);
            return false;
        }

        RenderBattleScreen(player, monster, encounter, state, battleLog);
        ConsoleUi.WriteSection("Choose a Potion");

        for (int i = 0; i < player.Potions.Count; i++)
        {
            ConsoleUi.WriteItemMenuLine(i + 1, player.Potions[i]);
        }

        ConsoleUi.WriteMenuOption((player.Potions.Count + 1).ToString(), "Cancel");
        ConsoleUi.WritePrompt("Selection: ");

        if (!int.TryParse(Console.ReadLine(), out int selection) ||
            selection < 1 ||
            selection > player.Potions.Count + 1)
        {
            AddBattleLogEntry(battleLog, "Invalid potion selection.", ConsoleColor.Yellow);
            return false;
        }

        if (selection == player.Potions.Count + 1)
        {
            AddBattleLogEntry(battleLog, "Potion use cancelled.", ConsoleColor.DarkGray);
            return false;
        }

        Potion potion = player.Potions[selection - 1];
        player.Potions.RemoveAt(selection - 1);
        int healedAmount = player.RestoreHealth(potion.HealAmount + encounter.PotionBonusHealing);
        AddBattleLogEntry(battleLog, $"{player.Name} drinks {potion.Name} and restores {healedAmount} health.", ConsoleColor.Green);
        return true;
    }

    private bool UseAbility(Player player, Monster monster, EncounterContext encounter, BattleState state, List<BattleLogEntry> battleLog)
    {
        RenderBattleScreen(player, monster, encounter, state, battleLog);
        ConsoleUi.WriteSection("Choose an Ability");
        ConsoleUi.WriteMenuOption("1", $"Power Strike ({FormatCooldown(state.PowerStrikeCooldown)})");
        ConsoleUi.WriteMenuOption("2", $"Focused Aim ({FormatCooldown(state.FocusCooldown)})");
        ConsoleUi.WriteMenuOption("3", $"Second Wind ({FormatCooldown(state.SecondWindCooldown)})");
        ConsoleUi.WriteMenuOption("4", "Cancel");
        ConsoleUi.WritePrompt("Selection: ");

        switch (ConsoleInput.ReadCommand())
        {
            case "1":
                return UsePowerStrike(player, monster, encounter, state, battleLog);
            case "2":
                return UseFocusedAim(state, battleLog);
            case "3":
                return UseSecondWind(player, state, battleLog);
            case "4":
                AddBattleLogEntry(battleLog, "Ability use cancelled.", ConsoleColor.DarkGray);
                return false;
            default:
                AddBattleLogEntry(battleLog, "Invalid ability selection.", ConsoleColor.Yellow);
                return false;
        }
    }

    private bool UsePowerStrike(Player player, Monster monster, EncounterContext encounter, BattleState state, List<BattleLogEntry> battleLog)
    {
        if (state.PowerStrikeCooldown > 0)
        {
            AddBattleLogEntry(battleLog, "Power Strike is still on cooldown.", ConsoleColor.Yellow);
            return false;
        }

        int accuracyBonus = GetPlayerAccuracyBonus(encounter, state) - 5;
        int critBonus = GetPlayerCritBonus(encounter, state) + 10;
        state.PowerStrikeCooldown = 3;
        ConsumeFocusCharge(state, battleLog);

        if (!RollHit(player, accuracyBonus))
        {
            AddBattleLogEntry(battleLog, $"{player.Name}'s Power Strike misses.", ConsoleColor.Yellow);
            return true;
        }

        int damage = (int)Math.Ceiling(player.RollAttackDamage(_random) * 1.5);

        if (player.CheckForCrit(_random, critBonus))
        {
            damage *= 2;
            AddBattleLogEntry(battleLog, "Power Strike lands as a critical hit!", ConsoleColor.Magenta);
        }

        int finalDamage = monster.TakeDamage(damage);
        AddBattleLogEntry(battleLog, $"{player.Name} slams {monster.Name} for {finalDamage} damage.", ConsoleColor.Red);
        TryAddLowHealthRemark(monster, battleLog);

        string? statusMessage = player.TryInflictStatusOnHit(monster, _random);

        if (!string.IsNullOrWhiteSpace(statusMessage))
        {
            AddBattleLogEntry(battleLog, statusMessage, ConsoleColor.DarkMagenta);
        }

        return true;
    }

    private bool UseFocusedAim(BattleState state, List<BattleLogEntry> battleLog)
    {
        if (state.FocusCooldown > 0)
        {
            AddBattleLogEntry(battleLog, "Focused Aim is still on cooldown.", ConsoleColor.Yellow);
            return false;
        }

        state.FocusCooldown = 4;
        state.FocusChargesRemaining = 2;
        AddBattleLogEntry(battleLog, "Focused Aim sharpens your next two attacks.", ConsoleColor.Cyan);
        return true;
    }

    private bool UseSecondWind(Player player, BattleState state, List<BattleLogEntry> battleLog)
    {
        if (state.SecondWindCooldown > 0)
        {
            AddBattleLogEntry(battleLog, "Second Wind is still on cooldown.", ConsoleColor.Yellow);
            return false;
        }

        state.SecondWindCooldown = 5;
        int healedAmount = player.RestoreHealth(28 + (player.Level * 4));
        bool hadStatus = player.ActiveStatus != StatusEffectType.None;
        player.ClearStatusEffect();
        AddBattleLogEntry(battleLog, $"{player.Name} uses Second Wind and restores {healedAmount} health.", ConsoleColor.Green);

        if (hadStatus)
        {
            AddBattleLogEntry(battleLog, $"{player.Name} shakes off all status effects.", ConsoleColor.Cyan);
        }

        return true;
    }

    private bool AttemptEscape(Player player, Monster monster, EncounterContext encounter, BattleState state, List<BattleLogEntry> battleLog)
    {
        int escapeRoll = _random.Next(100);
        int playerAccuracy = GetModifiedAccuracy(player, GetPlayerAccuracyBonus(encounter, state));
        int monsterAccuracy = GetModifiedAccuracy(monster, encounter.MonsterAccuracyBonus);
        int escapeChance = Math.Min(75, 45 + (playerAccuracy - monsterAccuracy) / 2);

        if (escapeRoll < escapeChance)
        {
            AddBattleLogEntry(battleLog, $"{player.Name} successfully escapes from {monster.Name}.", ConsoleColor.Green);
            return true;
        }

        AddBattleLogEntry(battleLog, $"{player.Name} failed to escape.", ConsoleColor.Yellow);
        return false;
    }

    private bool RollHit(Character character, int accuracyBonus)
    {
        return _random.Next(100) < GetModifiedAccuracy(character, accuracyBonus);
    }

    private static int GetModifiedAccuracy(Character character, int accuracyBonus)
    {
        return Math.Clamp(character.Accuracy + accuracyBonus, 35, 99);
    }

    private static int GetPlayerAccuracyBonus(EncounterContext encounter, BattleState state)
    {
        return encounter.PlayerAccuracyBonus + (state.FocusChargesRemaining > 0 ? 12 : 0);
    }

    private static int GetPlayerCritBonus(EncounterContext encounter, BattleState state)
    {
        return encounter.PlayerCritBonus + (state.FocusChargesRemaining > 0 ? 15 : 0);
    }

    private static void ConsumeFocusCharge(BattleState state, List<BattleLogEntry> battleLog)
    {
        if (state.FocusChargesRemaining <= 0)
        {
            return;
        }

        state.FocusChargesRemaining--;

        if (state.FocusChargesRemaining == 0)
        {
            AddBattleLogEntry(battleLog, "Focused Aim fades.", ConsoleColor.DarkGray);
        }
    }

    private static string FormatCooldown(int cooldown)
    {
        return cooldown <= 0 ? "Ready" : $"{cooldown} turn(s)";
    }

    private static void AddBattleLogEntry(List<BattleLogEntry> battleLog, string text, ConsoleColor color)
    {
        if (battleLog.Count == MaxBattleLogEntries)
        {
            battleLog.RemoveAt(0);
        }

        battleLog.Add(new BattleLogEntry(text, color));
    }

    private static void TryAddLowHealthRemark(Monster monster, List<BattleLogEntry> battleLog)
    {
        string? remark = monster.TryGetLowHealthRemark();

        if (!string.IsNullOrWhiteSpace(remark))
        {
            AddBattleLogEntry(battleLog, remark, ConsoleColor.DarkYellow);
        }
    }

    private static void TrySetCursorVisibility(bool visible)
    {
        try
        {
            Console.CursorVisible = visible;
        }
        catch
        {
        }
    }

    private sealed class BattleState
    {
        public int PowerStrikeCooldown { get; set; }
        public int FocusCooldown { get; set; }
        public int SecondWindCooldown { get; set; }
        public int FocusChargesRemaining { get; set; }

        public void AdvanceTurnCooldowns()
        {
            if (PowerStrikeCooldown > 0)
            {
                PowerStrikeCooldown--;
            }

            if (FocusCooldown > 0)
            {
                FocusCooldown--;
            }

            if (SecondWindCooldown > 0)
            {
                SecondWindCooldown--;
            }
        }
    }

    private sealed class BattleLogEntry
    {
        public BattleLogEntry(string text, ConsoleColor color)
        {
            Text = text;
            Color = color;
        }

        public string Text { get; }
        public ConsoleColor Color { get; }
    }
}

public abstract class Character
{
    protected Character(string name, int maxHealth, int baseAttackPower, int accuracy, int baseDefense)
    {
        Name = name;
        BaseMaxHealth = maxHealth;
        Health = maxHealth;
        BaseAttackPower = baseAttackPower;
        BaseAccuracy = accuracy;
        BaseDefense = baseDefense;
    }

    public string Name { get; }
    public int Health { get; protected set; }
    public int BaseMaxHealth { get; protected set; }
    public virtual int MaxHealth => BaseMaxHealth + (EquippedAccessory?.HealthBonus ?? 0);
    public int BaseAttackPower { get; protected set; }
    public int BaseAccuracy { get; protected set; }
    public int Accuracy => Math.Clamp(BaseAccuracy + (EquippedAccessory?.AccuracyBonus ?? 0), 40, 97);
    public int BaseDefense { get; protected set; }
    public Weapon? EquippedWeapon { get; set; }
    public Armor? EquippedArmor { get; set; }
    public Accessory? EquippedAccessory { get; set; }
    public bool IsAlive => Health > 0;
    public int TotalAttackPower => BaseAttackPower + (EquippedWeapon?.AttackBonus ?? 0) + (EquippedAccessory?.AttackBonus ?? 0);
    public int Defense => BaseDefense + (EquippedArmor?.DefenseBonus ?? 0) + (EquippedAccessory?.DefenseBonus ?? 0);
    public StatusEffectType ActiveStatus { get; private set; }
    public int StatusTurnsRemaining { get; private set; }
    public string StatusText => ActiveStatus == StatusEffectType.None ? "None" : $"{ActiveStatus} ({StatusTurnsRemaining})";

    public virtual int RollAttackDamage(Random random)
    {
        int minimumDamage = Math.Max(1, TotalAttackPower - 3);
        int maximumDamage = TotalAttackPower + 4;
        return random.Next(minimumDamage, maximumDamage);
    }

    public bool AttackHits(Random random)
    {
        return random.Next(100) < Accuracy;
    }

    public int TakeDamage(int damage)
    {
        int mitigatedDamage = Math.Max(1, damage - Defense);
        Health = Math.Max(0, Health - mitigatedDamage);
        return mitigatedDamage;
    }

    public int RestoreHealth(int amount)
    {
        int previousHealth = Health;
        Health = Math.Min(MaxHealth, Health + amount);
        return Health - previousHealth;
    }

    public void ClampHealthToMax()
    {
        Health = Math.Min(Health, MaxHealth);
    }

    public void ClearStatusEffect()
    {
        ActiveStatus = StatusEffectType.None;
        StatusTurnsRemaining = 0;
    }

    public bool ApplyStatusEffect(StatusEffectType status, int turns)
    {
        if (status == StatusEffectType.None || turns <= 0)
        {
            return false;
        }

        if (ActiveStatus == status && StatusTurnsRemaining >= turns)
        {
            return false;
        }

        ActiveStatus = status;
        StatusTurnsRemaining = turns;
        return true;
    }

    public int ProcessStatusEffectTurn(out string message)
    {
        if (ActiveStatus == StatusEffectType.None)
        {
            message = string.Empty;
            return 0;
        }

        int damage = ActiveStatus switch
        {
            StatusEffectType.Burn => 5,
            StatusEffectType.Poison => 4,
            _ => 0
        };

        Health = Math.Max(0, Health - damage);
        StatusTurnsRemaining--;
        message = $"{Name} suffers {damage} damage from {ActiveStatus.ToString().ToLowerInvariant()}.";

        if (StatusTurnsRemaining <= 0)
        {
            message += $" {Name} recovers from the effect.";
            ClearStatusEffect();
        }

        return damage;
    }
}

public class Player : Character
{
    public Player(string name, int maxHealth, int baseAttackPower, int accuracy, int baseDefense)
        : base(name, maxHealth, baseAttackPower, accuracy, baseDefense)
    {
        Gold = 30;
        Level = 1;
        Weapons = new List<Weapon>();
        Armors = new List<Armor>();
        Accessories = new List<Accessory>();
        Potions = new List<Potion>();
        CompletedQuestIds = new HashSet<string>(StringComparer.Ordinal);
    }

    public int Gold { get; set; }
    public int Level { get; private set; }
    public int Experience { get; private set; }
    public int ExperienceToNextLevel => Level * 40;
    public int MonstersDefeated { get; set; }
    public int BossesDefeated { get; set; }
    public int WinStreak { get; set; }
    public int TownReputation { get; set; }
    public int BattleMomentum { get; set; }
    public GameLocation CurrentLocation { get; set; } = GameLocation.TownSquare;
    public List<Weapon> Weapons { get; }
    public List<Armor> Armors { get; }
    public List<Accessory> Accessories { get; }
    public List<Potion> Potions { get; }
    public HashSet<string> CompletedQuestIds { get; }

    public void AddItem(Item item)
    {
        switch (item)
        {
            case Weapon weapon:
                AddWeapon(weapon);
                break;
            case Armor armor:
                AddArmor(armor);
                break;
            case Accessory accessory:
                AddAccessory(accessory);
                break;
            case Potion potion:
                AddPotion(potion);
                break;
        }
    }

    public void AddWeapon(Weapon weapon)
    {
        Weapons.Add(weapon);
    }

    public void AddArmor(Armor armor)
    {
        Armors.Add(armor);
    }

    public void AddAccessory(Accessory accessory)
    {
        Accessories.Add(accessory);
    }

    public void AddPotion(Potion potion)
    {
        Potions.Add(potion);
    }

    public void GainExperience(int amount)
    {
        Experience += amount;
        Console.WriteLine($"{Name} gains {amount} XP.");

        while (Experience >= ExperienceToNextLevel)
        {
            Experience -= ExperienceToNextLevel;
            LevelUp();
        }
    }

    public bool CheckForCrit(Random random, int critBonus = 0)
    {
        return random.Next(100) < Math.Clamp(25 + critBonus, 5, 60);
    }

    public string? TryInflictStatusOnHit(Character target, Random random)
    {
        if (EquippedAccessory is null || EquippedAccessory.StatusEffect == StatusEffectType.None)
        {
            return null;
        }

        if (random.Next(100) < EquippedAccessory.StatusChance &&
            target.ApplyStatusEffect(EquippedAccessory.StatusEffect, EquippedAccessory.StatusTurns))
        {
            return $"{target.Name} is afflicted with {EquippedAccessory.StatusEffect.ToString().ToLowerInvariant()} by {Name}'s accessory.";
        }

        return null;
    }

    public void RestAtCamp()
    {
        int healedAmount = RestoreHealth(30);
        TownReputation += 1;

        if (healedAmount == 0)
        {
            Console.WriteLine($"{Name} is already at full health.");
        }
        else
        {
            Console.WriteLine($"{Name} recovers {healedAmount} health at camp.");
        }

        if (ActiveStatus != StatusEffectType.None)
        {
            ClearStatusEffect();
            Console.WriteLine($"{Name} also recovers from all status effects.");
        }
    }

    public PlayerSaveData ToSaveData()
    {
        return new PlayerSaveData
        {
            Name = Name,
            Health = Health,
            BaseMaxHealth = BaseMaxHealth,
            BaseAttackPower = BaseAttackPower,
            BaseAccuracy = BaseAccuracy,
            BaseDefense = BaseDefense,
            Gold = Gold,
            Level = Level,
            Experience = Experience,
            MonstersDefeated = MonstersDefeated,
            BossesDefeated = BossesDefeated,
            WinStreak = WinStreak,
            TownReputation = TownReputation,
            BattleMomentum = BattleMomentum,
            CurrentLocation = CurrentLocation,
            ActiveStatus = ActiveStatus,
            StatusTurnsRemaining = StatusTurnsRemaining,
            CompletedQuestIds = new List<string>(CompletedQuestIds),
            Weapons = ConvertWeapons(Weapons),
            Armors = ConvertArmors(Armors),
            Accessories = ConvertAccessories(Accessories),
            Potions = ConvertPotions(Potions),
            EquippedWeaponIndex = GetEquippedIndex(Weapons, EquippedWeapon),
            EquippedArmorIndex = GetEquippedIndex(Armors, EquippedArmor),
            EquippedAccessoryIndex = GetEquippedIndex(Accessories, EquippedAccessory)
        };
    }

    public static Player FromSaveData(PlayerSaveData data)
    {
        var player = new Player(data.Name, data.BaseMaxHealth, data.BaseAttackPower, data.BaseAccuracy, data.BaseDefense)
        {
            Gold = data.Gold,
            MonstersDefeated = data.MonstersDefeated,
            BossesDefeated = data.BossesDefeated,
            WinStreak = Math.Max(0, data.WinStreak),
            TownReputation = Math.Max(0, data.TownReputation),
            BattleMomentum = Math.Max(0, data.BattleMomentum),
            CurrentLocation = Enum.IsDefined(typeof(GameLocation), data.CurrentLocation) ? data.CurrentLocation : GameLocation.TownSquare
        };

        player.Level = Math.Max(1, data.Level);
        player.Experience = Math.Max(0, data.Experience);
        player.Health = Math.Clamp(data.Health, 0, data.BaseMaxHealth + 500);

        foreach (WeaponSaveData weapon in data.Weapons ?? new List<WeaponSaveData>())
        {
            player.AddWeapon(weapon.ToWeapon());
        }

        foreach (ArmorSaveData armor in data.Armors ?? new List<ArmorSaveData>())
        {
            player.AddArmor(armor.ToArmor());
        }

        foreach (AccessorySaveData accessory in data.Accessories ?? new List<AccessorySaveData>())
        {
            player.AddAccessory(accessory.ToAccessory());
        }

        foreach (PotionSaveData potion in data.Potions ?? new List<PotionSaveData>())
        {
            player.AddPotion(potion.ToPotion());
        }

        player.EquippedWeapon = GetSavedItem(player.Weapons, data.EquippedWeaponIndex);
        player.EquippedArmor = GetSavedItem(player.Armors, data.EquippedArmorIndex);
        player.EquippedAccessory = GetSavedItem(player.Accessories, data.EquippedAccessoryIndex);

        if (data.ActiveStatus != StatusEffectType.None)
        {
            player.ApplyStatusEffect(data.ActiveStatus, data.StatusTurnsRemaining);
        }

        foreach (string questId in data.CompletedQuestIds ?? new List<string>())
        {
            player.CompletedQuestIds.Add(questId);
        }

        player.ClampHealthToMax();
        return player;
    }

    private void LevelUp()
    {
        Level++;
        BaseMaxHealth += 12;
        BaseAttackPower += 2;
        BaseAccuracy += 2;
        BaseDefense += 1;
        Health = MaxHealth;

        Console.WriteLine($"{Name} reached level {Level}.");
        Console.WriteLine($"{Name}'s stats increased and health was fully restored.");
    }

    private static int GetEquippedIndex<T>(List<T> items, T? equippedItem) where T : class
    {
        if (equippedItem is null)
        {
            return -1;
        }

        for (int i = 0; i < items.Count; i++)
        {
            if (ReferenceEquals(items[i], equippedItem))
            {
                return i;
            }
        }

        return -1;
    }

    private static T? GetSavedItem<T>(List<T> items, int index) where T : class
    {
        if (index < 0 || index >= items.Count)
        {
            return null;
        }

        return items[index];
    }

    private static List<WeaponSaveData> ConvertWeapons(List<Weapon> items)
    {
        List<WeaponSaveData> result = new();

        foreach (Weapon item in items)
        {
            result.Add(WeaponSaveData.FromWeapon(item));
        }

        return result;
    }

    private static List<ArmorSaveData> ConvertArmors(List<Armor> items)
    {
        List<ArmorSaveData> result = new();

        foreach (Armor item in items)
        {
            result.Add(ArmorSaveData.FromArmor(item));
        }

        return result;
    }

    private static List<AccessorySaveData> ConvertAccessories(List<Accessory> items)
    {
        List<AccessorySaveData> result = new();

        foreach (Accessory item in items)
        {
            result.Add(AccessorySaveData.FromAccessory(item));
        }

        return result;
    }

    private static List<PotionSaveData> ConvertPotions(List<Potion> items)
    {
        List<PotionSaveData> result = new();

        foreach (Potion item in items)
        {
            result.Add(PotionSaveData.FromPotion(item));
        }

        return result;
    }
}

public class Monster : Character
{
    private int _nextAttackBonus;
    private bool _lowHealthRemarkTriggered;

    public Monster(
        string name,
        int maxHealth,
        int baseAttackPower,
        int accuracy,
        int baseDefense,
        string monsterType,
        string asciiArt,
        string abilityDescription,
        MonsterAbility ability,
        int goldReward,
        int experienceReward,
        int lootBonus = 0)
        : base(name, maxHealth, baseAttackPower, accuracy, baseDefense)
    {
        MonsterType = monsterType;
        AsciiArt = asciiArt;
        AbilityDescription = abilityDescription;
        Ability = ability;
        GoldReward = goldReward;
        ExperienceReward = experienceReward;
        LootBonus = lootBonus;
    }

    public string MonsterType { get; }
    public string AsciiArt { get; }
    public string AbilityDescription { get; }
    public MonsterAbility Ability { get; }
    public int GoldReward { get; }
    public int ExperienceReward { get; }
    public int LootBonus { get; }

    public override int RollAttackDamage(Random random)
    {
        int totalPower = TotalAttackPower + _nextAttackBonus;
        _nextAttackBonus = 0;

        int minimumDamage = Math.Max(1, totalPower - 3);
        int maximumDamage = totalPower + 4;
        return random.Next(minimumDamage, maximumDamage);
    }

    public virtual List<string> UseSpecialAbility(Random random)
    {
        List<string> messages = new();

        switch (Ability)
        {
            case MonsterAbility.BerserkStrike:
                if (random.Next(100) < 30)
                {
                    _nextAttackBonus = Math.Max(_nextAttackBonus, 2);
                    messages.Add($"{Name} becomes enraged and grows stronger.");
                }

                break;
            case MonsterAbility.Regenerate:
                if (random.Next(100) < 35 && Health < MaxHealth)
                {
                    int healing = random.Next(4, 9);
                    Health = Math.Min(MaxHealth, Health + healing);
                    messages.Add($"{Name} regenerates {healing} health.");
                }

                break;
            case MonsterAbility.FireBreath:
                if (random.Next(100) < 25)
                {
                    _nextAttackBonus = Math.Max(_nextAttackBonus, 3);
                    messages.Add($"{Name} prepares a devastating burst of fire.");
                }

                break;
            case MonsterAbility.Shadowstep:
                if (random.Next(100) < 30)
                {
                    _nextAttackBonus = Math.Max(_nextAttackBonus, 3);
                    messages.Add($"{Name} vanishes into the gloom and reappears with a lethal angle.");
                }

                break;
            case MonsterAbility.VenomSpit:
                if (random.Next(100) < 35)
                {
                    _nextAttackBonus = Math.Max(_nextAttackBonus, 2);
                    messages.Add($"{Name} spits venom and lines up a nastier strike.");
                }

                break;
            case MonsterAbility.BossRage:
                break;
        }

        return messages;
    }

    public virtual string? TryInflictStatusOnHit(Character target, Random random)
    {
        switch (Ability)
        {
            case MonsterAbility.BerserkStrike:
                if (random.Next(100) < 15 && target.ApplyStatusEffect(StatusEffectType.Poison, 3))
                {
                    return $"{target.Name} is poisoned by {Name}'s filthy strike.";
                }

                break;
            case MonsterAbility.FireBreath:
                if (random.Next(100) < 30 && target.ApplyStatusEffect(StatusEffectType.Burn, 3))
                {
                    return $"{target.Name} is burned by {Name}'s flames.";
                }

                break;
            case MonsterAbility.VenomSpit:
                if (random.Next(100) < 28 && target.ApplyStatusEffect(StatusEffectType.Poison, 3))
                {
                    return $"{target.Name} is poisoned by {Name}'s venom.";
                }

                break;
            case MonsterAbility.BossRage:
                if (random.Next(100) < 35 && target.ApplyStatusEffect(StatusEffectType.Burn, 3))
                {
                    return $"{target.Name} is engulfed in dark fire.";
                }

                break;
        }

        return null;
    }

    protected void SetNextAttackBonus(int attackBonus)
    {
        _nextAttackBonus = Math.Max(_nextAttackBonus, attackBonus);
    }

    public string GetOpeningTaunt(Random random)
    {
        return MonsterType switch
        {
            "Goblin" => random.Next(2) == 0 ? $"{Name} grins and circles for an easy hit." : $"{Name} chatters wildly and lunges forward.",
            "Troll" => $"{Name} pounds its chest and dares you to stand your ground.",
            "Dragon" => $"{Name} lowers its head as heat builds behind its teeth.",
            "Undead" => $"{Name} raises its blade in a silent duelist's salute.",
            "Slime" => $"{Name} ripples across the ground, testing the distance.",
            "Construct" => $"{Name} rumbles to life and locks onto your position.",
            "Boss" => $"{Name} steps forward like this battle was already decided.",
            _ => $"{Name} sizes you up."
        };
    }

    public string? TryGetLowHealthRemark()
    {
        if (_lowHealthRemarkTriggered || !IsAlive || Health > MaxHealth / 2)
        {
            return null;
        }

        _lowHealthRemarkTriggered = true;

        return MonsterType switch
        {
            "Goblin" => $"{Name} stumbles back and starts fighting sloppily.",
            "Troll" => $"{Name} roars in pain and swings even harder.",
            "Dragon" => $"{Name}'s wings flare as desperation takes over.",
            "Undead" => $"{Name}'s stance breaks for the first time.",
            "Slime" => $"{Name} quivers and leaks venom across the floor.",
            "Construct" => $"{Name}'s stone frame cracks under the pressure.",
            "Boss" => $"{Name} realizes the fight is slipping away.",
            _ => $"{Name} looks shaken."
        };
    }
}

public class BossMonster : Monster
{
    private bool _rageTriggered;

    public BossMonster(
        string name,
        int maxHealth,
        int baseAttackPower,
        int accuracy,
        int baseDefense,
        string monsterType,
        string asciiArt,
        string abilityDescription,
        MonsterAbility ability,
        int goldReward,
        int experienceReward,
        int lootBonus = 35)
        : base(
            name,
            maxHealth,
            baseAttackPower,
            accuracy,
            baseDefense,
            monsterType,
            asciiArt,
            abilityDescription,
            ability,
            goldReward,
            experienceReward,
            lootBonus)
    {
    }

    public override List<string> UseSpecialAbility(Random random)
    {
        List<string> messages = new();

        if (!_rageTriggered && Health <= MaxHealth / 2)
        {
            _rageTriggered = true;
            switch (Ability)
            {
                case MonsterAbility.BossRage:
                    BaseAttackPower += 4;
                    BaseAccuracy += 8;
                    messages.Add($"{Name} enters a furious second phase.");
                    break;
                case MonsterAbility.FireBreath:
                    BaseAttackPower += 3;
                    BaseAccuracy += 6;
                    messages.Add($"{Name} floods the arena with blistering dragonfire.");
                    break;
                case MonsterAbility.Regenerate:
                    BaseDefense += 2;
                    messages.Add($"{Name}'s stone shell hardens as the battle drags on.");
                    break;
            }
        }

        switch (Ability)
        {
            case MonsterAbility.BossRage:
                if (random.Next(100) < 35)
                {
                    SetNextAttackBonus(5);
                    messages.Add($"{Name} raises its blade for a crushing attack.");
                }

                break;
            case MonsterAbility.FireBreath:
                if (random.Next(100) < 40)
                {
                    SetNextAttackBonus(6);
                    messages.Add($"{Name} draws in a furnace-hot breath.");
                }

                break;
            case MonsterAbility.Regenerate:
                if (random.Next(100) < 30 && Health < MaxHealth)
                {
                    int healing = random.Next(8, 15);
                    Health = Math.Min(MaxHealth, Health + healing);
                    messages.Add($"{Name} regenerates {healing} health.");
                }
                else if (random.Next(100) < 25)
                {
                    SetNextAttackBonus(4);
                    messages.Add($"{Name} gathers force for a quake-crushing slam.");
                }

                break;
        }

        return messages;
    }
}

public enum MonsterAbility
{
    BerserkStrike,
    Regenerate,
    FireBreath,
    Shadowstep,
    VenomSpit,
    BossRage
}

public enum StatusEffectType
{
    None,
    Burn,
    Poison
}

public enum ItemRarity
{
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary,
    Mythic
}

public abstract class Item
{
    protected Item(string name, int cost, ItemRarity rarity)
    {
        Name = name;
        Cost = cost;
        Rarity = rarity;
    }

    public string Name { get; }
    public int Cost { get; }
    public ItemRarity Rarity { get; }
    public int SellPrice => (int)Math.Floor(Cost * 0.45);
    public abstract string DisplayText { get; }

    protected string FormatLabel(string detail)
    {
        return $"[{Rarity}] {Name} {detail}";
    }
}

public class Weapon : Item
{
    public Weapon(string name, int attackBonus, int cost, ItemRarity rarity)
        : base(name, cost, rarity)
    {
        AttackBonus = attackBonus;
    }

    public int AttackBonus { get; }
    public override string DisplayText => FormatLabel($"(+{AttackBonus} ATK)");
}

public class Armor : Item
{
    public Armor(string name, int defenseBonus, int cost, ItemRarity rarity)
        : base(name, cost, rarity)
    {
        DefenseBonus = defenseBonus;
    }

    public int DefenseBonus { get; }
    public override string DisplayText => FormatLabel($"(+{DefenseBonus} DEF)");
}

public class Accessory : Item
{
    public Accessory(
        string name,
        int attackBonus,
        int defenseBonus,
        int accuracyBonus,
        int healthBonus,
        int cost,
        ItemRarity rarity,
        StatusEffectType statusEffect = StatusEffectType.None,
        int statusChance = 0,
        int statusTurns = 0)
        : base(name, cost, rarity)
    {
        AttackBonus = attackBonus;
        DefenseBonus = defenseBonus;
        AccuracyBonus = accuracyBonus;
        HealthBonus = healthBonus;
        StatusEffect = statusEffect;
        StatusChance = statusChance;
        StatusTurns = statusTurns;
    }

    public int AttackBonus { get; }
    public int DefenseBonus { get; }
    public int AccuracyBonus { get; }
    public int HealthBonus { get; }
    public StatusEffectType StatusEffect { get; }
    public int StatusChance { get; }
    public int StatusTurns { get; }

    public override string DisplayText
    {
        get
        {
            List<string> bonuses = new();

            if (AttackBonus != 0)
            {
                bonuses.Add($"+{AttackBonus} ATK");
            }

            if (DefenseBonus != 0)
            {
                bonuses.Add($"+{DefenseBonus} DEF");
            }

            if (AccuracyBonus != 0)
            {
                bonuses.Add($"+{AccuracyBonus}% ACC");
            }

            if (HealthBonus != 0)
            {
                bonuses.Add($"+{HealthBonus} HP");
            }

            if (StatusEffect != StatusEffectType.None)
            {
                bonuses.Add($"{StatusEffect} {StatusChance}%");
            }

            return bonuses.Count == 0 ? FormatLabel(string.Empty).TrimEnd() : FormatLabel($"({string.Join(", ", bonuses)})");
        }
    }
}

public class Potion : Item
{
    public Potion(string name, int healAmount, int cost, ItemRarity rarity)
        : base(name, cost, rarity)
    {
        HealAmount = healAmount;
    }

    public int HealAmount { get; }
    public override string DisplayText => FormatLabel($"(Heals {HealAmount})");
}

public static class ConsoleUi
{
    public static void WriteTitleBanner()
    {
        WriteLineColor("  ____                      _        ____  ____   ____ ", ConsoleColor.Cyan);
        WriteLineColor(" / ___|___  _ __  ___  ___ | | ___  |  _ \\|  _ \\ / ___|", ConsoleColor.Cyan);
        WriteLineColor("| |   / _ \\| '_ \\/ __|/ _ \\| |/ _ \\ | |_) | |_) | |  _ ", ConsoleColor.Cyan);
        WriteLineColor("| |__| (_) | | | \\__ \\ (_) | |  __/ |  _ <|  __/| |_| |", ConsoleColor.Cyan);
        WriteLineColor(" \\____\\___/|_| |_|___/\\___/|_|\\___| |_| \\_\\_|    \\____|", ConsoleColor.Cyan);
        WriteLineColor("=======================================================", ConsoleColor.DarkCyan);
    }

    public static void WriteHeader(string title, string? subtitle = null)
    {
        WriteLineColor(title.ToUpperInvariant(), ConsoleColor.White);
        WriteLineColor(new string('=', Math.Max(18, title.Length + 4)), ConsoleColor.DarkGray);

        if (!string.IsNullOrWhiteSpace(subtitle))
        {
            WriteMutedLine(subtitle);
        }

        Console.WriteLine();
    }

    public static void WriteSection(string title)
    {
        WriteLineColor(title, ConsoleColor.Yellow);
    }

    public static void WriteDivider()
    {
        WriteLineColor(new string('-', 56), ConsoleColor.DarkGray);
    }

    public static void WriteMenuOption(string key, string label)
    {
        WriteColor($"[{key}] ", ConsoleColor.Yellow);
        Console.WriteLine(label);
    }

    public static void WritePrompt(string text)
    {
        WriteColor(text, ConsoleColor.Green);
    }

    public static void WriteBarLine(string label, int current, int maximum, ConsoleColor color)
    {
        string bar = BuildBar(current, maximum, 22);
        WriteColor($"{label,-5}", ConsoleColor.White);
        Console.Write(" ");
        WriteColor(bar, color);
        Console.Write(" ");
        WriteLineColor($"{current}/{maximum}", ConsoleColor.White);
    }

    public static void WriteCombatantPanel(string name, int health, int maxHealth, int attack, int defense, int accuracy, string status, bool isPlayer)
    {
        ConsoleColor nameColor = isPlayer ? ConsoleColor.Green : ConsoleColor.Red;
        WriteLineColor(name, nameColor);
        WriteBarLine("HP", health, maxHealth, isPlayer ? ConsoleColor.Green : ConsoleColor.Red);
        WriteLabelValue("Attack", attack.ToString(), ConsoleColor.Red);
        WriteLabelValue("Defense", defense.ToString(), ConsoleColor.Blue);
        WriteLabelValue("Accuracy", $"{accuracy}%", ConsoleColor.Green);
        WriteStatusLine(status);
        Console.WriteLine();
    }

    public static void WriteCompactStats(int level, int gold, int attack, int defense, int accuracy, int potions)
    {
        WriteLabelValue("Level", level.ToString(), ConsoleColor.Yellow);
        WriteLabelValue("Gold", gold.ToString(), ConsoleColor.Yellow);
        WriteLabelValue("Attack", attack.ToString(), ConsoleColor.Red);
        WriteLabelValue("Defense", defense.ToString(), ConsoleColor.Blue);
        WriteLabelValue("Accuracy", $"{accuracy}%", ConsoleColor.Green);
        WriteLabelValue("Potions", potions.ToString(), ConsoleColor.Magenta);
        Console.WriteLine();
    }

    public static void WriteLabelValue(string label, string value, ConsoleColor valueColor)
    {
        WriteColor($"{label}: ", ConsoleColor.Gray);
        WriteLineColor(value, valueColor);
    }

    public static void WriteNamedItem(string label, Item? item)
    {
        WriteColor($"{label}: ", ConsoleColor.Gray);

        if (item is null)
        {
            WriteLineColor("None", ConsoleColor.DarkGray);
            return;
        }

        WriteItemText(item);
        Console.WriteLine();
    }

    public static void WriteItemMenuLine(int index, Item item, string suffix = "")
    {
        WriteColor($"{index}. ", ConsoleColor.Yellow);
        WriteItemText(item);

        if (!string.IsNullOrWhiteSpace(suffix))
        {
            WriteColor(suffix, ConsoleColor.DarkGray);
        }

        Console.WriteLine();
    }

    public static void WriteItemCostLine(int index, Item item, int cost)
    {
        WriteColor($"{index}. ", ConsoleColor.Yellow);
        WriteItemText(item);
        WriteColor(" - Cost: ", ConsoleColor.Gray);
        WriteLineColor($"{cost} gold", ConsoleColor.Yellow);
    }

    public static void WriteItemSaleLine(int index, Item item, int sellPrice, string suffix = "")
    {
        WriteColor($"{index}. ", ConsoleColor.Yellow);
        WriteItemText(item);
        WriteColor(" - Sell for ", ConsoleColor.Gray);
        WriteColor($"{sellPrice} gold", ConsoleColor.DarkYellow);

        if (!string.IsNullOrWhiteSpace(suffix))
        {
            WriteColor(suffix, ConsoleColor.DarkGray);
        }

        Console.WriteLine();
    }

    public static void WritePotionCountLine(string displayText, int count)
    {
        ItemRarity rarity = TryExtractRarity(displayText, out ItemRarity parsed) ? parsed : ItemRarity.Common;
        WriteColor("- ", ConsoleColor.DarkGray);
        WriteColor(displayText, GetRarityColor(rarity));
        WriteLineColor($" x{count}", ConsoleColor.Magenta);
    }

    public static void WriteItemDrop(string sourceName, Item item)
    {
        WriteColor($"{sourceName} dropped ", ConsoleColor.DarkGray);
        WriteItemText(item);
        Console.WriteLine();
    }

    public static void WriteStatusLine(string status)
    {
        WriteColor("Status: ", ConsoleColor.Gray);
        WriteLineColor(status, GetStatusColor(status));
    }

    public static void WriteMutedLine(string text)
    {
        WriteLineColor(text, ConsoleColor.DarkGray);
    }

    public static void WriteSuccess(string text)
    {
        WriteLineColor(text, ConsoleColor.Green);
    }

    public static void WriteWarning(string text)
    {
        WriteLineColor(text, ConsoleColor.Yellow);
    }

    public static void WriteCritical(string text)
    {
        WriteLineColor(text, ConsoleColor.Magenta);
    }

    public static void WriteDamage(string text)
    {
        WriteLineColor(text, ConsoleColor.Red);
    }

    public static void WriteHealing(string text)
    {
        WriteLineColor(text, ConsoleColor.Green);
    }

    public static void WriteStatusMessage(string text)
    {
        WriteLineColor(text, ConsoleColor.DarkMagenta);
    }

    public static void WriteLineWithColor(string text, ConsoleColor color)
    {
        WriteLineColor(text, color);
    }

    private static void WriteItemText(Item item)
    {
        WriteColor($"[{item.Rarity}] ", GetRarityColor(item.Rarity));
        Console.Write(item.Name);
        Console.Write(" ");

        string detail = item switch
        {
            Weapon weapon => $"(+{weapon.AttackBonus} ATK)",
            Armor armor => $"(+{armor.DefenseBonus} DEF)",
            Accessory accessory => BuildAccessoryDetail(accessory),
            Potion potion => $"(Heals {potion.HealAmount})",
            _ => string.Empty
        };

        WriteColor(detail, ConsoleColor.Gray);
    }

    private static string BuildAccessoryDetail(Accessory accessory)
    {
        List<string> bonuses = new();

        if (accessory.AttackBonus != 0)
        {
            bonuses.Add($"+{accessory.AttackBonus} ATK");
        }

        if (accessory.DefenseBonus != 0)
        {
            bonuses.Add($"+{accessory.DefenseBonus} DEF");
        }

        if (accessory.AccuracyBonus != 0)
        {
            bonuses.Add($"+{accessory.AccuracyBonus}% ACC");
        }

        if (accessory.HealthBonus != 0)
        {
            bonuses.Add($"+{accessory.HealthBonus} HP");
        }

        if (accessory.StatusEffect != StatusEffectType.None)
        {
            bonuses.Add($"{accessory.StatusEffect} {accessory.StatusChance}%");
        }

        return $"({string.Join(", ", bonuses)})";
    }

    private static string BuildBar(int current, int maximum, int width)
    {
        if (maximum <= 0)
        {
            maximum = 1;
        }

        double ratio = Math.Clamp((double)current / maximum, 0, 1);
        int filled = (int)Math.Round(ratio * width);
        return "[" + new string('#', filled) + new string('-', width - filled) + "]";
    }

    private static bool TryExtractRarity(string displayText, out ItemRarity rarity)
    {
        foreach (ItemRarity candidate in Enum.GetValues<ItemRarity>())
        {
            if (displayText.StartsWith($"[{candidate}] ", StringComparison.Ordinal))
            {
                rarity = candidate;
                return true;
            }
        }

        rarity = ItemRarity.Common;
        return false;
    }

    private static ConsoleColor GetRarityColor(ItemRarity rarity)
    {
        return rarity switch
        {
            ItemRarity.Common => ConsoleColor.Gray,
            ItemRarity.Uncommon => ConsoleColor.Green,
            ItemRarity.Rare => ConsoleColor.Cyan,
            ItemRarity.Epic => ConsoleColor.Magenta,
            ItemRarity.Legendary => ConsoleColor.Yellow,
            ItemRarity.Mythic => ConsoleColor.Red,
            _ => ConsoleColor.White
        };
    }

    private static ConsoleColor GetStatusColor(string status)
    {
        if (status.Contains("Burn", StringComparison.OrdinalIgnoreCase))
        {
            return ConsoleColor.Red;
        }

        if (status.Contains("Poison", StringComparison.OrdinalIgnoreCase))
        {
            return ConsoleColor.Magenta;
        }

        return status == "None" ? ConsoleColor.DarkGray : ConsoleColor.White;
    }

    private static void WriteLineColor(string text, ConsoleColor color)
    {
        WriteColor(text, color);
        Console.WriteLine();
    }

    private static void WriteColor(string text, ConsoleColor color)
    {
        if (Console.IsOutputRedirected)
        {
            Console.Write(text);
            return;
        }

        ConsoleColor previous = Console.ForegroundColor;
        Console.ForegroundColor = color;
        Console.Write(text);
        Console.ForegroundColor = previous;
    }
}

public static class ConsoleHelper
{
    public static void ClearScreen()
    {
        try
        {
            Console.Clear();
        }
        catch (IOException)
        {
        }
    }
}

public static class ConsoleInput
{
    public static string ReadCommand()
    {
        if (Console.IsInputRedirected)
        {
            return (Console.ReadLine() ?? string.Empty).Trim();
        }

        ConsoleKeyInfo key = Console.ReadKey(true);

        if (key.Key == ConsoleKey.Enter)
        {
            Console.WriteLine();
            return string.Empty;
        }

        string text = key.KeyChar == '\0'
            ? key.Key.ToString()
            : key.KeyChar.ToString();

        Console.WriteLine(text);
        return text.Trim();
    }

    public static bool ReadConfirmation()
    {
        while (true)
        {
            string input = ReadCommand();

            if (string.Equals(input, "y", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (string.Equals(input, "n", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            ConsoleUi.WriteWarning("Press Y or N.");
        }
    }

    public static void WaitForAnyKey()
    {
        if (Console.IsInputRedirected)
        {
            Console.ReadLine();
            return;
        }

        Console.ReadKey(true);
    }
}

public static class SaveSystem
{
    private static readonly string SaveFilePath = Path.Combine(Environment.CurrentDirectory, "savegame.json");

    public static bool SaveExists()
    {
        return File.Exists(SaveFilePath);
    }

    public static void Save(Player player)
    {
        GameSaveData data = new() { Player = player.ToSaveData() };
        string json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(SaveFilePath, json);
    }

    public static Player? Load()
    {
        try
        {
            string json = File.ReadAllText(SaveFilePath);
            GameSaveData? data = JsonSerializer.Deserialize<GameSaveData>(json);

            if (data?.Player is null)
            {
                return null;
            }

            return Player.FromSaveData(data.Player);
        }
        catch
        {
            return null;
        }
    }
}

public enum GameLocation
{
    TownSquare,
    IronforgeSmithy,
    WhisperMarket,
    EmberCamp,
    RuinedPath,
    ShadowCaverns,
    BossGate,
    GuildHall
}

public class WorldSnapshot
{
    public WorldSnapshot(string locationName, string timeOfDay, string weather, string ambientLine, string npcLine)
    {
        LocationName = locationName;
        TimeOfDay = timeOfDay;
        Weather = weather;
        AmbientLine = ambientLine;
        NpcLine = npcLine;
    }

    public string LocationName { get; }
    public string TimeOfDay { get; }
    public string Weather { get; }
    public string AmbientLine { get; }
    public string NpcLine { get; }
}

public static class WorldFlavorFactory
{
    public static WorldSnapshot CreateSnapshot(Random random, GameLocation location)
    {
        string timeOfDay = Pick(random, "Dawn", "Morning", "Afternoon", "Dusk", "Midnight");
        string weather = Pick(random, "Clear", "Windy", "Drizzling", "Cold", "Stormwatch");
        string ambientLine = location switch
        {
            GameLocation.TownSquare => Pick(random,
                "Vendors call across the square while travelers trade rumors near the fountain.",
                "A bell rings in the distance as locals move between stalls and stone alleys.",
                "Town guards patrol lazily while banners snap above the market road."),
            GameLocation.IronforgeSmithy => Pick(random,
                "The forge crackles while hammered steel throws sparks into the air.",
                "Fresh metalwork cools on the racks as the smith inspects every edge.",
                "The whole workshop smells of oil, smoke, and sharpened iron."),
            GameLocation.WhisperMarket => Pick(random,
                "Dealers bargain in hushed voices while curios change hands under canvas awnings.",
                "Coins clink from every direction as shoppers search for lucky finds.",
                "A cluster of merchants argues over prices loud enough for half the district to hear."),
            GameLocation.EmberCamp => Pick(random,
                "The campfire pops softly while bedrolls and supply packs rest near the tent.",
                "Warm light spills over the clearing, making the road back to town feel far away.",
                "The camp is quiet except for wind moving through the trees beyond the fire."),
            GameLocation.RuinedPath => Pick(random,
                "Broken stones and abandoned carts line the road beyond the city walls.",
                "The path is littered with claw marks, boot prints, and old splinters.",
                "A distant howl echoes through the ruins as dust drifts across the trail."),
            GameLocation.ShadowCaverns => Pick(random,
                "Moist cavern walls reflect stray torchlight deeper into the dark.",
                "The caverns breathe with a low echo as loose stones shift underfoot.",
                "Something skitters in the black while stale air hangs heavy in the tunnels."),
            GameLocation.BossGate => Pick(random,
                "The sealed gate towers ahead, carved with scars from older wars.",
                "Cold wind moves through the battlements as the final approach falls silent.",
                "Even the air near the gate feels tense, as if the whole fortress is awake."),
            GameLocation.GuildHall => Pick(random,
                "Pinned contracts and old trophies fill the guild hall walls with history.",
                "Adventurers trade stories over maps and marked-up monster reports.",
                "The guild clerk keeps stamping papers while hunters compare wounds and winnings."),
            _ => "The world waits for the next move."
        };
        string npcLine = location switch
        {
            GameLocation.TownSquare => Pick(random,
                "Town Crier: \"Monsters have been bold lately. Keep your blade ready.\"",
                "Worried Merchant: \"If you bring the roads under control, the town remembers it.\""),
            GameLocation.IronforgeSmithy => Pick(random,
                "Blacksmith Rowan: \"A good weapon should feel like an answer, not a question.\"",
                "Apprentice: \"If your armor sings when struck, it was made right.\""),
            GameLocation.WhisperMarket => Pick(random,
                "Trader Selka: \"Luck buys the first relic. Sense keeps the second.\"",
                "Peddler: \"Fine goods cost gold. Great goods cost patience.\""),
            GameLocation.EmberCamp => Pick(random,
                "Scout Mira: \"Rest now. Tired fighters make expensive mistakes.\"",
                "Old Ranger: \"Listen to the night long enough and it tells you what hunts nearby.\""),
            GameLocation.GuildHall => Pick(random,
                "Guildmaster Orin: \"Finish your contracts and this city will know your name.\"",
                "Clerk Tessa: \"Every completed job makes the next offer a little more serious.\""),
            _ => string.Empty
        };

        return new WorldSnapshot(GetLocationName(location), timeOfDay, weather, ambientLine, npcLine);
    }

    public static GameLocation RollBattleLocation(Random random)
    {
        return random.Next(2) == 0 ? GameLocation.RuinedPath : GameLocation.ShadowCaverns;
    }

    public static string GetLocationName(GameLocation location)
    {
        return location switch
        {
            GameLocation.TownSquare => "Town Square",
            GameLocation.IronforgeSmithy => "Ironforge Smithy",
            GameLocation.WhisperMarket => "Whisper Market",
            GameLocation.EmberCamp => "Ember Camp",
            GameLocation.RuinedPath => "Ruined Path",
            GameLocation.ShadowCaverns => "Shadow Caverns",
            GameLocation.BossGate => "Boss Gate",
            GameLocation.GuildHall => "Guild Hall",
            _ => "Unknown"
        };
    }

    private static string Pick(Random random, params string[] options)
    {
        return options[random.Next(options.Length)];
    }
}

public static class TravelEventFactory
{
    public static List<string> Apply(Random random, Player player, bool isBossBattle)
    {
        List<string> messages = new();

        if (random.Next(100) >= (isBossBattle ? 40 : 55))
        {
            return messages;
        }

        switch (random.Next(isBossBattle ? 3 : 5))
        {
            case 0:
                int healing = player.RestoreHealth(10 + random.Next(6, 13));
                if (healing > 0)
                {
                    messages.Add($"[Event] A roadside healer patches you up for {healing} health before the fight.");
                }

                break;
            case 1:
                Potion potion = PotionFactory.CreateRandom(random, player.Level);
                player.AddPotion(potion);
                messages.Add($"[Event] A scavenged satchel yields a {potion.Name}.");
                break;
            case 2:
                int gold = random.Next(10, 24) + player.Level;
                player.Gold += gold;
                messages.Add($"[Event] You recover {gold} gold from a broken caravan chest.");
                break;
            case 3:
                player.TownReputation += 1;
                messages.Add("[Event] A rescued traveler spreads word of your help. Reputation rises.");
                break;
            default:
                messages.Add("[Event] Fresh monster tracks put you on edge. The next fight feels more dangerous.");
                player.BattleMomentum += 1;
                break;
        }

        return messages;
    }
}

public static class ItemComparisonFormatter
{
    public static string Build(Item item, Player player)
    {
        return item switch
        {
            Weapon weapon => BuildWeaponComparison(weapon, player.EquippedWeapon),
            Armor armor => BuildArmorComparison(armor, player.EquippedArmor),
            Accessory accessory => BuildAccessoryComparison(accessory, player.EquippedAccessory),
            Potion potion => $" [Heals {potion.HealAmount}]",
            _ => string.Empty
        };
    }

    public static bool IsClearUpgrade(Item item, Player player)
    {
        return item switch
        {
            Weapon weapon => player.EquippedWeapon is null || weapon.AttackBonus > player.EquippedWeapon.AttackBonus,
            Armor armor => player.EquippedArmor is null || armor.DefenseBonus > player.EquippedArmor.DefenseBonus,
            Accessory accessory => ScoreAccessory(accessory) > ScoreAccessory(player.EquippedAccessory),
            _ => false
        };
    }

    private static string BuildWeaponComparison(Weapon candidate, Weapon? equipped)
    {
        int delta = candidate.AttackBonus - (equipped?.AttackBonus ?? 0);
        return FormatDelta("ATK", delta);
    }

    private static string BuildArmorComparison(Armor candidate, Armor? equipped)
    {
        int delta = candidate.DefenseBonus - (equipped?.DefenseBonus ?? 0);
        return FormatDelta("DEF", delta);
    }

    private static string BuildAccessoryComparison(Accessory candidate, Accessory? equipped)
    {
        List<string> deltas = new();
        AppendDelta(deltas, "ATK", candidate.AttackBonus - (equipped?.AttackBonus ?? 0));
        AppendDelta(deltas, "DEF", candidate.DefenseBonus - (equipped?.DefenseBonus ?? 0));
        AppendDelta(deltas, "ACC", candidate.AccuracyBonus - (equipped?.AccuracyBonus ?? 0), "%");
        AppendDelta(deltas, "HP", candidate.HealthBonus - (equipped?.HealthBonus ?? 0));

        if (candidate.StatusEffect != StatusEffectType.None && equipped?.StatusEffect != candidate.StatusEffect)
        {
            deltas.Add(candidate.StatusEffect.ToString());
        }

        return deltas.Count == 0 ? " [No major change]" : $" [{string.Join(", ", deltas)}]";
    }

    private static string FormatDelta(string label, int delta, string suffix = "")
    {
        return delta switch
        {
            > 0 => $" [+{delta}{suffix} {label}]",
            < 0 => $" [{delta}{suffix} {label}]",
            _ => $" [Same {label}]"
        };
    }

    private static void AppendDelta(List<string> deltas, string label, int delta, string suffix = "")
    {
        if (delta == 0)
        {
            return;
        }

        string number = delta > 0 ? $"+{delta}" : delta.ToString();
        deltas.Add($"{number}{suffix} {label}");
    }

    private static int ScoreAccessory(Accessory? accessory)
    {
        if (accessory is null)
        {
            return 0;
        }

        int statusScore = accessory.StatusEffect == StatusEffectType.None ? 0 : accessory.StatusChance + (accessory.StatusTurns * 2);
        return (accessory.AttackBonus * 4) +
               (accessory.DefenseBonus * 3) +
               (accessory.AccuracyBonus * 2) +
               accessory.HealthBonus +
               statusScore;
    }
}

public class QuestDefinition
{
    public QuestDefinition(
        string id,
        string name,
        string description,
        int targetProgress,
        Func<Player, int> progressEvaluator,
        int goldReward,
        Item? itemReward = null)
    {
        Id = id;
        Name = name;
        Description = description;
        TargetProgress = targetProgress;
        ProgressEvaluator = progressEvaluator;
        GoldReward = goldReward;
        ItemReward = itemReward;
    }

    public string Id { get; }
    public string Name { get; }
    public string Description { get; }
    public int TargetProgress { get; }
    public Func<Player, int> ProgressEvaluator { get; }
    public int GoldReward { get; }
    public Item? ItemReward { get; }
}

public class QuestSnapshot
{
    public QuestSnapshot(string name, string description, int currentProgress, int targetProgress, string rewardText, bool isCompleted)
    {
        Name = name;
        Description = description;
        CurrentProgress = currentProgress;
        TargetProgress = targetProgress;
        RewardText = rewardText;
        IsCompleted = isCompleted;
    }

    public string Name { get; }
    public string Description { get; }
    public int CurrentProgress { get; }
    public int TargetProgress { get; }
    public string RewardText { get; }
    public bool IsCompleted { get; }
}

public static class QuestJournal
{
    public static readonly List<QuestDefinition> Definitions = new()
    {
        new QuestDefinition(
            "first-blood",
            "First Blood",
            "Defeat 3 monsters to prove you can survive outside town.",
            3,
            player => player.MonstersDefeated,
            35,
            ItemCatalog.ClonePotion(ItemCatalog.GetPotionTemplate("Greater Potion"))),
        new QuestDefinition(
            "field-veteran",
            "Field Veteran",
            "Defeat 10 monsters and build a reputation as a hunter.",
            10,
            player => player.MonstersDefeated,
            80,
            ItemCatalog.CloneWeapon(ItemCatalog.GetWeaponTemplate("Rune Cleaver"))),
        new QuestDefinition(
            "crownbreaker",
            "Crownbreaker",
            "Defeat a boss and return with proof of your victory.",
            1,
            player => player.BossesDefeated,
            120,
            ItemCatalog.CloneAccessory(ItemCatalog.GetAccessoryTemplate("Dragon Eye"))),
        new QuestDefinition(
            "ascension",
            "Ascension",
            "Reach level 5 and become one of the realm's strongest fighters.",
            5,
            player => player.Level,
            150,
            ItemCatalog.CloneArmor(ItemCatalog.GetArmorTemplate("Celestial Ward")))
    };

    public static List<QuestSnapshot> BuildSnapshots(Player player)
    {
        List<QuestSnapshot> snapshots = new();

        foreach (QuestDefinition definition in Definitions)
        {
            int progress = Math.Min(definition.TargetProgress, definition.ProgressEvaluator(player));
            snapshots.Add(new QuestSnapshot(
                definition.Name,
                definition.Description,
                progress,
                definition.TargetProgress,
                BuildRewardText(definition),
                player.CompletedQuestIds.Contains(definition.Id)));
        }

        return snapshots;
    }

    public static QuestDefinition? GetActiveQuest(Player player)
    {
        foreach (QuestDefinition definition in Definitions)
        {
            if (!player.CompletedQuestIds.Contains(definition.Id))
            {
                return definition;
            }
        }

        return null;
    }

    public static List<string> TryGrantCompletedRewards(Player player)
    {
        List<string> messages = new();

        foreach (QuestDefinition definition in Definitions)
        {
            if (player.CompletedQuestIds.Contains(definition.Id))
            {
                continue;
            }

            if (definition.ProgressEvaluator(player) < definition.TargetProgress)
            {
                continue;
            }

            player.CompletedQuestIds.Add(definition.Id);
            player.Gold += definition.GoldReward;
            player.TownReputation += 2;
            messages.Add($"Quest complete: {definition.Name}. Reward: {definition.GoldReward} gold.");

            if (definition.ItemReward is not null)
            {
                Item reward = CloneRewardItem(definition.ItemReward);
                player.AddItem(reward);
                messages.Add($"Quest reward received: {reward.DisplayText}");
            }
        }

        return messages;
    }

    private static Item CloneRewardItem(Item item)
    {
        return item switch
        {
            Weapon weapon => ItemCatalog.CloneWeapon(weapon),
            Armor armor => ItemCatalog.CloneArmor(armor),
            Accessory accessory => ItemCatalog.CloneAccessory(accessory),
            Potion potion => ItemCatalog.ClonePotion(potion),
            _ => throw new InvalidOperationException("Unsupported quest reward item.")
        };
    }

    private static string BuildRewardText(QuestDefinition definition)
    {
        if (definition.ItemReward is null)
        {
            return $"{definition.GoldReward} gold";
        }

        return $"{definition.GoldReward} gold + {definition.ItemReward.DisplayText}";
    }
}

public static class ItemCatalog
{
    public static readonly List<Weapon> ShopWeapons = new()
    {
        new Weapon("Rusty Sword", 2, 0, ItemRarity.Common),
        new Weapon("Iron Sword", 4, 20, ItemRarity.Common),
        new Weapon("Hunter Spear", 6, 35, ItemRarity.Uncommon),
        new Weapon("Battle Axe", 8, 50, ItemRarity.Uncommon),
        new Weapon("Crystal Blade", 10, 75, ItemRarity.Rare),
        new Weapon("Moonsteel Saber", 12, 105, ItemRarity.Rare),
        new Weapon("Thunder Pike", 14, 135, ItemRarity.Epic),
        new Weapon("Bloodfang Halberd", 16, 165, ItemRarity.Epic),
        new Weapon("Sunfire Greatblade", 18, 220, ItemRarity.Legendary),
        new Weapon("Stormreaver", 20, 280, ItemRarity.Legendary)
    };

    public static readonly List<Armor> ShopArmors = new()
    {
        new Armor("Traveler's Coat", 1, 5, ItemRarity.Common),
        new Armor("Leather Vest", 2, 15, ItemRarity.Common),
        new Armor("Chain Mail", 4, 30, ItemRarity.Uncommon),
        new Armor("Steel Plate", 6, 50, ItemRarity.Rare),
        new Armor("Guardian Armor", 8, 80, ItemRarity.Rare),
        new Armor("Scale Bastion", 10, 115, ItemRarity.Epic),
        new Armor("Titan Mail", 12, 160, ItemRarity.Epic),
        new Armor("Celestial Ward", 14, 220, ItemRarity.Legendary),
        new Armor("Aegis Shell", 16, 290, ItemRarity.Legendary)
    };

    public static readonly List<Accessory> ShopAccessories = new()
    {
        new Accessory("Lucky Charm", 0, 0, 6, 0, 30, ItemRarity.Common),
        new Accessory("Warrior Emblem", 3, 0, 0, 0, 35, ItemRarity.Uncommon),
        new Accessory("Iron Ring", 0, 2, 0, 0, 30, ItemRarity.Common),
        new Accessory("Vital Pendant", 0, 0, 0, 15, 40, ItemRarity.Uncommon),
        new Accessory("Scout Sigil", 1, 0, 8, 0, 70, ItemRarity.Rare),
        new Accessory("Bastion Seal", 0, 4, 0, 10, 90, ItemRarity.Rare),
        new Accessory("Phoenix Charm", 4, 0, 4, 12, 130, ItemRarity.Epic, StatusEffectType.Burn, 22, 3),
        new Accessory("Venom Fang", 2, 0, 0, 0, 125, ItemRarity.Epic, StatusEffectType.Poison, 25, 3),
        new Accessory("Dragon Eye", 5, 2, 10, 20, 210, ItemRarity.Legendary),
        new Accessory("Crown of Valtar", 7, 4, 12, 25, 320, ItemRarity.Mythic, StatusEffectType.Burn, 35, 3)
    };

    public static readonly List<Potion> ShopPotions = new()
    {
        new Potion("Small Potion", 15, 10, ItemRarity.Common),
        new Potion("Greater Potion", 30, 18, ItemRarity.Uncommon),
        new Potion("Elixir", 50, 30, ItemRarity.Rare),
        new Potion("Grand Elixir", 75, 50, ItemRarity.Epic),
        new Potion("Mythic Draught", 110, 85, ItemRarity.Legendary)
    };

    public static Weapon GetWeaponTemplate(string name)
    {
        return FindWeapon(name, ShopWeapons, DropWeapons);
    }

    public static Armor GetArmorTemplate(string name)
    {
        return FindArmor(name, ShopArmors, DropArmors);
    }

    public static Accessory GetAccessoryTemplate(string name)
    {
        return FindAccessory(name, ShopAccessories, DropAccessories);
    }

    public static Potion GetPotionTemplate(string name)
    {
        return FindPotion(name, ShopPotions);
    }

    public static Weapon CloneWeapon(Weapon template)
    {
        return new Weapon(template.Name, template.AttackBonus, template.Cost, template.Rarity);
    }

    public static Armor CloneArmor(Armor template)
    {
        return new Armor(template.Name, template.DefenseBonus, template.Cost, template.Rarity);
    }

    public static Accessory CloneAccessory(Accessory template)
    {
        return new Accessory(
            template.Name,
            template.AttackBonus,
            template.DefenseBonus,
            template.AccuracyBonus,
            template.HealthBonus,
            template.Cost,
            template.Rarity,
            template.StatusEffect,
            template.StatusChance,
            template.StatusTurns);
    }

    public static Potion ClonePotion(Potion template)
    {
        return new Potion(template.Name, template.HealAmount, template.Cost, template.Rarity);
    }

    public static readonly List<Weapon> DropWeapons = new()
    {
        new Weapon("Oak Staff", 3, 16, ItemRarity.Common),
        new Weapon("Steel Dagger", 4, 22, ItemRarity.Common),
        new Weapon("Knight Sword", 6, 38, ItemRarity.Uncommon),
        new Weapon("War Hammer", 7, 45, ItemRarity.Uncommon),
        new Weapon("Thunder Pike", 14, 135, ItemRarity.Epic),
        new Weapon("Rune Cleaver", 11, 82, ItemRarity.Rare),
        new Weapon("Starforged Blade", 22, 360, ItemRarity.Mythic),
        new Weapon("Oblivion Scythe", 24, 420, ItemRarity.Mythic),
        new Weapon("Comet Lance", 18, 210, ItemRarity.Legendary),
        new Weapon("Skybreaker Axe", 20, 260, ItemRarity.Legendary),
        new Weapon("Nightglass Rapier", 13, 120, ItemRarity.Epic),
        new Weapon("Frostbite Glaive", 15, 155, ItemRarity.Epic)
    };

    public static readonly List<Armor> DropArmors = new()
    {
        new Armor("Padded Jerkin", 2, 18, ItemRarity.Common),
        new Armor("Scout Armor", 3, 26, ItemRarity.Common),
        new Armor("Scale Mail", 5, 48, ItemRarity.Uncommon),
        new Armor("Knight Armor", 6, 58, ItemRarity.Uncommon),
        new Armor("Basilisk Hide", 8, 95, ItemRarity.Rare),
        new Armor("Runed Bulwark", 10, 125, ItemRarity.Epic),
        new Armor("Titan Bulwark", 14, 260, ItemRarity.Legendary),
        new Armor("Astral Aegis", 17, 390, ItemRarity.Mythic),
        new Armor("Worldplate", 19, 450, ItemRarity.Mythic),
        new Armor("Flameguard Vestments", 12, 170, ItemRarity.Epic),
        new Armor("Griffon Mail", 9, 110, ItemRarity.Rare)
    };

    public static readonly List<Accessory> DropAccessories = new()
    {
        new Accessory("Scout Charm", 0, 0, 5, 0, 28, ItemRarity.Common),
        new Accessory("Bronze Crest", 2, 0, 0, 0, 32, ItemRarity.Common),
        new Accessory("Guard Talisman", 0, 2, 0, 0, 30, ItemRarity.Common),
        new Accessory("Moon Pendant", 0, 0, 0, 12, 36, ItemRarity.Uncommon),
        new Accessory("Viper Tooth", 2, 0, 0, 0, 98, ItemRarity.Rare, StatusEffectType.Poison, 20, 3),
        new Accessory("Ember Idol", 3, 0, 4, 0, 120, ItemRarity.Epic, StatusEffectType.Burn, 20, 3),
        new Accessory("Titan Loop", 4, 4, 0, 18, 150, ItemRarity.Epic),
        new Accessory("Sovereign Sigil", 8, 5, 12, 30, 340, ItemRarity.Mythic),
        new Accessory("Void Star", 10, 3, 15, 35, 420, ItemRarity.Mythic, StatusEffectType.Burn, 32, 3),
        new Accessory("Fortune Prism", 3, 2, 10, 10, 185, ItemRarity.Legendary)
    };

    private static Weapon FindWeapon(string name, List<Weapon> firstPool, List<Weapon> secondPool)
    {
        foreach (Weapon weapon in firstPool)
        {
            if (weapon.Name == name)
            {
                return weapon;
            }
        }

        foreach (Weapon weapon in secondPool)
        {
            if (weapon.Name == name)
            {
                return weapon;
            }
        }

        throw new InvalidOperationException($"Weapon template '{name}' was not found.");
    }

    private static Armor FindArmor(string name, List<Armor> firstPool, List<Armor> secondPool)
    {
        foreach (Armor armor in firstPool)
        {
            if (armor.Name == name)
            {
                return armor;
            }
        }

        foreach (Armor armor in secondPool)
        {
            if (armor.Name == name)
            {
                return armor;
            }
        }

        throw new InvalidOperationException($"Armor template '{name}' was not found.");
    }

    private static Accessory FindAccessory(string name, List<Accessory> firstPool, List<Accessory> secondPool)
    {
        foreach (Accessory accessory in firstPool)
        {
            if (accessory.Name == name)
            {
                return accessory;
            }
        }

        foreach (Accessory accessory in secondPool)
        {
            if (accessory.Name == name)
            {
                return accessory;
            }
        }

        throw new InvalidOperationException($"Accessory template '{name}' was not found.");
    }

    private static Potion FindPotion(string name, List<Potion> pool)
    {
        foreach (Potion potion in pool)
        {
            if (potion.Name == name)
            {
                return potion;
            }
        }

        throw new InvalidOperationException($"Potion template '{name}' was not found.");
    }
}

public static class WeaponFactory
{
    public static Weapon CreateRandomDrop(Random random, int progression)
    {
        ItemRarity rarity = RarityRoller.Roll(random, progression);
        return PickWeaponByRarity(random, rarity);
    }

    private static Weapon PickWeaponByRarity(Random random, ItemRarity preferredRarity)
    {
        List<Weapon> matching = new();

        foreach (Weapon weapon in ItemCatalog.DropWeapons)
        {
            if (weapon.Rarity == preferredRarity)
            {
                matching.Add(weapon);
            }
        }

        if (matching.Count == 0)
        {
            foreach (Weapon weapon in ItemCatalog.DropWeapons)
            {
                if ((int)weapon.Rarity < (int)preferredRarity)
                {
                    matching.Add(weapon);
                }
            }
        }

        Weapon selected = matching[random.Next(matching.Count)];
        return ItemCatalog.CloneWeapon(selected);
    }
}

public static class ArmorFactory
{
    public static Armor CreateRandomDrop(Random random, int progression)
    {
        ItemRarity rarity = RarityRoller.Roll(random, progression);
        return PickArmorByRarity(random, rarity);
    }

    public static Armor CreateRandomForMonster(Random random, int progression)
    {
        List<Armor> options = new()
        {
            new Armor("Bone Plates", 1 + (progression / 5), 0, ItemRarity.Common),
            new Armor("Hide Wraps", 2 + (progression / 5), 0, ItemRarity.Common),
            new Armor("Spiked Shell", 3 + (progression / 4), 0, ItemRarity.Uncommon)
        };

        Armor selected = options[random.Next(options.Count)];
        return ItemCatalog.CloneArmor(selected);
    }

    private static Armor PickArmorByRarity(Random random, ItemRarity preferredRarity)
    {
        List<Armor> matching = new();

        foreach (Armor armor in ItemCatalog.DropArmors)
        {
            if (armor.Rarity == preferredRarity)
            {
                matching.Add(armor);
            }
        }

        if (matching.Count == 0)
        {
            foreach (Armor armor in ItemCatalog.DropArmors)
            {
                if ((int)armor.Rarity < (int)preferredRarity)
                {
                    matching.Add(armor);
                }
            }
        }

        Armor selected = matching[random.Next(matching.Count)];
        return ItemCatalog.CloneArmor(selected);
    }
}

public static class AccessoryFactory
{
    public static Accessory CreateRandomDrop(Random random, int progression)
    {
        ItemRarity rarity = RarityRoller.Roll(random, progression);
        return PickAccessoryByRarity(random, rarity);
    }

    private static Accessory PickAccessoryByRarity(Random random, ItemRarity preferredRarity)
    {
        List<Accessory> matching = new();

        foreach (Accessory accessory in ItemCatalog.DropAccessories)
        {
            if (accessory.Rarity == preferredRarity)
            {
                matching.Add(accessory);
            }
        }

        if (matching.Count == 0)
        {
            foreach (Accessory accessory in ItemCatalog.DropAccessories)
            {
                if ((int)accessory.Rarity < (int)preferredRarity)
                {
                    matching.Add(accessory);
                }
            }
        }

        Accessory selected = matching[random.Next(matching.Count)];
        return ItemCatalog.CloneAccessory(selected);
    }
}

public static class PotionFactory
{
    public static Potion CreateRandom(Random random, int progression)
    {
        int roll = random.Next(100) + Math.Min(20, progression * 2);
        Potion selected = roll switch
        {
            >= 110 => ItemCatalog.GetPotionTemplate("Mythic Draught"),
            >= 90 => ItemCatalog.GetPotionTemplate("Grand Elixir"),
            >= 65 => ItemCatalog.GetPotionTemplate("Elixir"),
            >= 35 => ItemCatalog.GetPotionTemplate("Greater Potion"),
            _ => ItemCatalog.GetPotionTemplate("Small Potion")
        };

        return ItemCatalog.ClonePotion(selected);
    }
}

public static class RarityRoller
{
    public static ItemRarity Roll(Random random, int progression)
    {
        int roll = random.Next(100) + Math.Min(30, progression * 2);

        if (roll >= 125)
        {
            return ItemRarity.Mythic;
        }

        if (roll >= 105)
        {
            return ItemRarity.Legendary;
        }

        if (roll >= 80)
        {
            return ItemRarity.Epic;
        }

        if (roll >= 55)
        {
            return ItemRarity.Rare;
        }

        if (roll >= 30)
        {
            return ItemRarity.Uncommon;
        }

        return ItemRarity.Common;
    }
}

public class EncounterContext
{
    public EncounterContext(
        string name,
        string description,
        int playerAccuracyBonus = 0,
        int monsterAccuracyBonus = 0,
        int playerCritBonus = 0,
        int goldBonusPercent = 0,
        int potionBonusHealing = 0)
    {
        Name = name;
        Description = description;
        PlayerAccuracyBonus = playerAccuracyBonus;
        MonsterAccuracyBonus = monsterAccuracyBonus;
        PlayerCritBonus = playerCritBonus;
        GoldBonusPercent = goldBonusPercent;
        PotionBonusHealing = potionBonusHealing;
    }

    public string Name { get; }
    public string Description { get; }
    public int PlayerAccuracyBonus { get; }
    public int MonsterAccuracyBonus { get; }
    public int PlayerCritBonus { get; }
    public int GoldBonusPercent { get; }
    public int PotionBonusHealing { get; }
}

public static class EncounterFactory
{
    public static EncounterContext CreateRandom(Random random, bool isBossBattle = false)
    {
        List<EncounterContext> contexts = new()
        {
            new EncounterContext("Clear Skies", "A calm battlefield. No side gains an advantage."),
            new EncounterContext("Thick Fog", "Visibility is poor. Both sides are less accurate.", -8, -8),
            new EncounterContext("Sacred Shrine", "A faint blessing strengthens your resolve.", 4, 0, 8, 0, 10),
            new EncounterContext("Treasure Winds", "Fortune favors the victor in this encounter.", 0, 0, 0, 35),
            new EncounterContext("Blood Moon", "The night stirs your aggression.", 0, 4, 10),
            new EncounterContext("Echoing Ruins", "Monster footing falters in the shattered terrain.", 6, -6)
        };

        if (isBossBattle)
        {
            contexts.Add(new EncounterContext("Royal Vault", "Valtar guards a richer hoard than usual.", 0, 0, 5, 50));
            contexts.Add(new EncounterContext("Cursed Hall", "Dark smoke throws both combatants off balance.", -6, -4, 5));
        }

        return contexts[random.Next(contexts.Count)];
    }
}

public static class RandomLootFactory
{
    public static Item CreateBonusDrop(Random random, int progression)
    {
        int roll = random.Next(4);
        return roll switch
        {
            0 => WeaponFactory.CreateRandomDrop(random, progression + 1),
            1 => ArmorFactory.CreateRandomDrop(random, progression + 1),
            2 => AccessoryFactory.CreateRandomDrop(random, progression + 1),
            _ => PotionFactory.CreateRandom(random, progression + 2)
        };
    }
}

public class MonsterAffix
{
    public MonsterAffix(
        string prefix,
        string description,
        int healthBonus = 0,
        int attackBonus = 0,
        int accuracyBonus = 0,
        int defenseBonus = 0,
        int goldBonus = 0,
        int experienceBonus = 0,
        int lootBonus = 0)
    {
        Prefix = prefix;
        Description = description;
        HealthBonus = healthBonus;
        AttackBonus = attackBonus;
        AccuracyBonus = accuracyBonus;
        DefenseBonus = defenseBonus;
        GoldBonus = goldBonus;
        ExperienceBonus = experienceBonus;
        LootBonus = lootBonus;
    }

    public string Prefix { get; }
    public string Description { get; }
    public int HealthBonus { get; }
    public int AttackBonus { get; }
    public int AccuracyBonus { get; }
    public int DefenseBonus { get; }
    public int GoldBonus { get; }
    public int ExperienceBonus { get; }
    public int LootBonus { get; }
}

public static class MonsterAffixFactory
{
    public static MonsterAffix CreateRandom(Random random, int progression)
    {
        List<MonsterAffix> affixes = new()
        {
            new MonsterAffix(string.Empty, string.Empty),
            new MonsterAffix("Savage", "Its strikes hit harder than usual.", attackBonus: 2 + (progression / 3), goldBonus: 4, experienceBonus: 5),
            new MonsterAffix("Nimble", "It moves unpredictably and lands more precise attacks.", accuracyBonus: 8, goldBonus: 3, experienceBonus: 4),
            new MonsterAffix("Ironhide", "Its hide shrugs off weaker blows.", healthBonus: 8 + (progression * 2), defenseBonus: 2 + (progression / 4), goldBonus: 5, lootBonus: 4),
            new MonsterAffix("Glimmering", "It carries richer loot than most enemies.", goldBonus: 12 + progression, experienceBonus: 8, lootBonus: 18),
            new MonsterAffix("Elder", "Age and battle have made it far deadlier.", healthBonus: 14 + (progression * 3), attackBonus: 3 + (progression / 2), accuracyBonus: 6, defenseBonus: 2, goldBonus: 10, experienceBonus: 12, lootBonus: 8)
        };

        int roll = random.Next(100) + Math.Min(20, progression * 2);

        if (roll >= 95)
        {
            return affixes[5];
        }

        if (roll >= 75)
        {
            return affixes[random.Next(1, 5)];
        }

        if (roll >= 45)
        {
            return affixes[random.Next(1, 4)];
        }

        return affixes[0];
    }
}

public static class MonsterFactory
{
    public static Monster CreateRandom(Random random, int playerLevel, int monstersDefeated, int winStreak = 0, int bonusDanger = 0)
    {
        int progression = Math.Max(0, playerLevel - 1) + (monstersDefeated / 3) + (winStreak / 2) + bonusDanger;
        int choice = random.Next(6);

        string baseName;
        int health;
        int attack;
        int accuracy;
        int defense;
        string monsterType;
        string asciiArt;
        string description;
        MonsterAbility ability;
        int goldReward;
        int experienceReward;

        switch (choice)
        {
            case 0:
                baseName = "Goblin Raider";
                health = random.Next(45, 61) + (progression * 4);
                attack = random.Next(7, 11) + progression;
                accuracy = 70 + Math.Min(10, progression);
                defense = 1 + (progression / 2);
                monsterType = "Goblin";
                asciiArt = "  ,      ,\n /(.-\"\"-.)\\\\\n |\\  \\/  /|\n | \\ / =/ |\n  \\(o_o)/";
                description = "Goblins swing wildly, miss more often, and sometimes poison their target.";
                ability = MonsterAbility.BerserkStrike;
                goldReward = 12 + (progression * 3);
                experienceReward = 18 + (progression * 6);
                break;
            case 1:
                baseName = "Cave Troll";
                health = random.Next(70, 91) + (progression * 6);
                attack = random.Next(9, 14) + progression;
                accuracy = 82 + Math.Min(8, progression);
                defense = 3 + progression;
                monsterType = "Troll";
                asciiArt = "   .-\"\"-.\n  / .--. \\\n / /    \\ \\\n | |    | |\n |_|____|_|\n /\\______/\\\\";
                description = "Trolls regenerate and rely on thick armor to absorb hits.";
                ability = MonsterAbility.Regenerate;
                goldReward = 18 + (progression * 4);
                experienceReward = 24 + (progression * 7);
                break;
            case 2:
                baseName = "Young Dragon";
                health = random.Next(80, 111) + (progression * 7);
                attack = random.Next(11, 16) + (progression * 2);
                accuracy = 78 + Math.Min(10, progression);
                defense = 2 + progression;
                monsterType = "Dragon";
                asciiArt = "               / \\  //\\\\\n      |\\___/|      /   \\//  \\\\\n      /0  0  \\__  /    //  | \\ \\\n     /     /  \\/_/    //   |  \\  \\\n     \\_^_\\'/   \\/_   //    |   \\   \\\n     //_^_/     \\/_ //     |    \\    \\\n  ( //) |        \\///      |     \\     \\\n( / /) _|_ /   )  //       |      \\     _\\";
                description = "Dragons can ignite their target with burning breath.";
                ability = MonsterAbility.FireBreath;
                goldReward = 24 + (progression * 5);
                experienceReward = 30 + (progression * 8);
                break;
            case 3:
                baseName = "Skeleton Duelist";
                health = random.Next(58, 77) + (progression * 5);
                attack = random.Next(10, 14) + progression;
                accuracy = 88 + Math.Min(8, progression);
                defense = 2 + (progression / 2);
                monsterType = "Undead";
                asciiArt = "   .-.\n  (o.o)\n   |=|\n  __|__\n //.=|=.\\\\\n// .=|=. \\\\\n\\\\ .=|=. //\n \\\\(_=_)//\n  (:| |:)\n   || ||\n   () ()\n   || ||\n   || ||";
                description = "Skeleton duelists strike with speed and exploit careless openings.";
                ability = MonsterAbility.Shadowstep;
                goldReward = 20 + (progression * 4);
                experienceReward = 26 + (progression * 7);
                break;
            case 4:
                baseName = "Venom Slime";
                health = random.Next(62, 86) + (progression * 6);
                attack = random.Next(8, 12) + progression;
                accuracy = 76 + Math.Min(10, progression);
                defense = 4 + progression;
                monsterType = "Slime";
                asciiArt = "    ______\n .-\"      \"-.\n/  .-''-.    \\\n| /  oo  \\   |\n| |      |   |\n| \\  --  /   |\n \\ '.____.' /\n  '-.____.-'";
                description = "Venom slimes absorb punishment well and coat the field in poison.";
                ability = MonsterAbility.VenomSpit;
                goldReward = 22 + (progression * 4);
                experienceReward = 28 + (progression * 8);
                break;
            default:
                baseName = "Warden Golem";
                health = random.Next(95, 126) + (progression * 8);
                attack = random.Next(10, 15) + progression;
                accuracy = 72 + Math.Min(8, progression);
                defense = 5 + progression;
                monsterType = "Construct";
                asciiArt = "      ____\n   .-\" +\"\"+-.\n  /  _     _\\\\\n |  (o)   (o) |\n |     /\\\\    |\n |    |  |    |\n |____|__|____|\n   /  /  \\\\  \\\n  /__/    \\\\__\\\\";
                description = "Golems endure longer than other monsters and can rebuild themselves mid-fight.";
                ability = MonsterAbility.Regenerate;
                goldReward = 28 + (progression * 5);
                experienceReward = 34 + (progression * 8);
                break;
        }

        MonsterAffix affix = MonsterAffixFactory.CreateRandom(random, progression);
        string finalName = affix.Prefix.Length == 0 ? baseName : $"{affix.Prefix} {baseName}";
        int finalHealth = health + affix.HealthBonus;
        int finalAttack = attack + affix.AttackBonus;
        int finalAccuracy = accuracy + affix.AccuracyBonus;
        int finalDefense = defense + affix.DefenseBonus;
        int finalGold = goldReward + affix.GoldBonus;
        int finalExperience = experienceReward + affix.ExperienceBonus;
        int finalLootBonus = affix.LootBonus;
        string finalDescription = affix.Description.Length == 0 ? description : $"{description} {affix.Description}";

        Monster monster = new Monster(
            finalName,
            finalHealth,
            finalAttack,
            finalAccuracy,
            finalDefense,
            monsterType,
            asciiArt,
            finalDescription,
            ability,
            finalGold,
            finalExperience,
            finalLootBonus);
        monster.EquippedWeapon = WeaponFactory.CreateRandomDrop(random, progression + 1);
        monster.EquippedArmor = ArmorFactory.CreateRandomForMonster(random, progression);
        return monster;
    }

    public static BossMonster CreateBoss(Random random, int playerLevel, int winStreak = 0, int bonusDanger = 0)
    {
        int scale = Math.Max(0, playerLevel - 1) + (winStreak / 2) + bonusDanger;
        int choice = random.Next(3);
        BossMonster boss;

        switch (choice)
        {
            case 0:
                boss = new BossMonster(
                    "Dread Knight Valtar",
                    160 + (scale * 15),
                    18 + (scale * 2),
                    86 + Math.Min(6, scale),
                    5 + (scale / 2),
                    "Boss",
                    "           |>>>                    |>>>\n           |                        |\n       _  _|_  _                _  _|_  _\n      |;|_|;|_|;|              |;|_|;|_|;|\n      \\\\.    .  /              \\\\.    .  /\n       \\\\:  .  /                \\\\:  .  /\n        ||:   |                  ||:   |\n        ||:.  |                  ||:.  |\n        ||:  .|                  ||:  .|\n        ||:   |                  ||:   |\n        ||: , |                  ||: , |\n        ||:   |\n        ||: . |\n       __||_   |__",
                    "Valtar wears heavy armor, strikes accurately, and grows deadlier when wounded.",
                    MonsterAbility.BossRage,
                    100 + (scale * 15),
                    120 + (scale * 20));
                boss.EquippedWeapon = ItemCatalog.CloneWeapon(ItemCatalog.GetWeaponTemplate("Stormreaver"));
                boss.EquippedArmor = ItemCatalog.CloneArmor(ItemCatalog.GetArmorTemplate("Aegis Shell"));
                break;
            case 1:
                boss = new BossMonster(
                    "Abyss Dragon Nyra",
                    150 + (scale * 14),
                    20 + (scale * 2),
                    82 + Math.Min(7, scale),
                    4 + (scale / 2),
                    "Boss",
                    "                 / \\  //\\\\\n        |\\___/|      /   \\//  \\\\\n        / o o  \\__  /    //  | \\ \\\n       /     /  \\/_/    //   |  \\  \\\n       \\_^_\\'/   \\/_   //    |   \\   \\\n       /   /      \\/_ //     |    \\    \\\n      /___/         \\///      |     \\     \\\n      \\__/          //        |      \\_____/ ",
                    "Nyra overwhelms the arena with fire and becomes even more dangerous in phase two.",
                    MonsterAbility.FireBreath,
                    110 + (scale * 16),
                    130 + (scale * 20));
                boss.EquippedWeapon = ItemCatalog.CloneWeapon(ItemCatalog.GetWeaponTemplate("Sunfire Greatblade"));
                boss.EquippedArmor = ItemCatalog.CloneArmor(ItemCatalog.GetArmorTemplate("Scale Bastion"));
                break;
            default:
                boss = new BossMonster(
                    "Titan Warden Kharos",
                    185 + (scale * 18),
                    16 + (scale * 2),
                    78 + Math.Min(5, scale),
                    7 + (scale / 2),
                    "Boss",
                    "        __________\n      .' ____  __ '.\n     /  / __ \\/ /\\  \\\n    |  | |  |  /  | |\n    |  | |__| |   | |\n    |  |  __  |   | |\n    |  | |  | |   | |\n    |  | |  | |   | |\n    |  |_|  |_|   | |\n     \\          _/ /\n      '.___..__.-'",
                    "Kharos is slower, tougher, and capable of restoring itself before delivering crushing blows.",
                    MonsterAbility.Regenerate,
                    125 + (scale * 18),
                    140 + (scale * 22));
                boss.EquippedWeapon = ItemCatalog.CloneWeapon(ItemCatalog.GetWeaponTemplate("Bloodfang Halberd"));
                boss.EquippedArmor = ItemCatalog.CloneArmor(ItemCatalog.GetArmorTemplate("Titan Mail"));
                break;
        }

        return boss;
    }
}

public class GameSaveData
{
    public PlayerSaveData? Player { get; set; }
}

public class PlayerSaveData
{
    public string Name { get; set; } = string.Empty;
    public int Health { get; set; }
    public int BaseMaxHealth { get; set; }
    public int BaseAttackPower { get; set; }
    public int BaseAccuracy { get; set; }
    public int BaseDefense { get; set; }
    public int Gold { get; set; }
    public int Level { get; set; }
    public int Experience { get; set; }
    public int MonstersDefeated { get; set; }
    public int BossesDefeated { get; set; }
    public int WinStreak { get; set; }
    public int TownReputation { get; set; }
    public int BattleMomentum { get; set; }
    public GameLocation CurrentLocation { get; set; }
    public StatusEffectType ActiveStatus { get; set; }
    public int StatusTurnsRemaining { get; set; }
    public int EquippedWeaponIndex { get; set; }
    public int EquippedArmorIndex { get; set; }
    public int EquippedAccessoryIndex { get; set; }
    public List<string> CompletedQuestIds { get; set; } = new();
    public List<WeaponSaveData> Weapons { get; set; } = new();
    public List<ArmorSaveData> Armors { get; set; } = new();
    public List<AccessorySaveData> Accessories { get; set; } = new();
    public List<PotionSaveData> Potions { get; set; } = new();
}

public class WeaponSaveData
{
    public string Name { get; set; } = string.Empty;
    public int AttackBonus { get; set; }
    public int Cost { get; set; }
    public ItemRarity Rarity { get; set; }

    public static WeaponSaveData FromWeapon(Weapon weapon)
    {
        return new WeaponSaveData
        {
            Name = weapon.Name,
            AttackBonus = weapon.AttackBonus,
            Cost = weapon.Cost,
            Rarity = weapon.Rarity
        };
    }

    public Weapon ToWeapon()
    {
        return new Weapon(Name, AttackBonus, Cost, Rarity);
    }
}

public class ArmorSaveData
{
    public string Name { get; set; } = string.Empty;
    public int DefenseBonus { get; set; }
    public int Cost { get; set; }
    public ItemRarity Rarity { get; set; }

    public static ArmorSaveData FromArmor(Armor armor)
    {
        return new ArmorSaveData
        {
            Name = armor.Name,
            DefenseBonus = armor.DefenseBonus,
            Cost = armor.Cost,
            Rarity = armor.Rarity
        };
    }

    public Armor ToArmor()
    {
        return new Armor(Name, DefenseBonus, Cost, Rarity);
    }
}

public class AccessorySaveData
{
    public string Name { get; set; } = string.Empty;
    public int AttackBonus { get; set; }
    public int DefenseBonus { get; set; }
    public int AccuracyBonus { get; set; }
    public int HealthBonus { get; set; }
    public int Cost { get; set; }
    public ItemRarity Rarity { get; set; }
    public StatusEffectType StatusEffect { get; set; }
    public int StatusChance { get; set; }
    public int StatusTurns { get; set; }

    public static AccessorySaveData FromAccessory(Accessory accessory)
    {
        return new AccessorySaveData
        {
            Name = accessory.Name,
            AttackBonus = accessory.AttackBonus,
            DefenseBonus = accessory.DefenseBonus,
            AccuracyBonus = accessory.AccuracyBonus,
            HealthBonus = accessory.HealthBonus,
            Cost = accessory.Cost,
            Rarity = accessory.Rarity,
            StatusEffect = accessory.StatusEffect,
            StatusChance = accessory.StatusChance,
            StatusTurns = accessory.StatusTurns
        };
    }

    public Accessory ToAccessory()
    {
        return new Accessory(Name, AttackBonus, DefenseBonus, AccuracyBonus, HealthBonus, Cost, Rarity, StatusEffect, StatusChance, StatusTurns);
    }
}

public class PotionSaveData
{
    public string Name { get; set; } = string.Empty;
    public int HealAmount { get; set; }
    public int Cost { get; set; }
    public ItemRarity Rarity { get; set; }

    public static PotionSaveData FromPotion(Potion potion)
    {
        return new PotionSaveData
        {
            Name = potion.Name,
            HealAmount = potion.HealAmount,
            Cost = potion.Cost,
            Rarity = potion.Rarity
        };
    }

    public Potion ToPotion()
    {
        return new Potion(Name, HealAmount, Cost, Rarity);
    }
}
