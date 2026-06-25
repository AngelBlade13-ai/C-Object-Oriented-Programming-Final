# Console RPG Adventure

A console-based RPG written in C# with object-oriented design, randomized combat, inventory management, loot progression, shops, saving/loading, and a boss fight.

## Overview

This project is built around a `Game` class that controls the full gameplay loop. When the game starts, it shows the title screen, checks for a save file, and lets the player either load their progress or start a new character. From there, the player moves through a main menu where they can fight monsters, challenge the boss, manage inventory, shop for better gear, rest, save, or exit.

The game uses inheritance and composition heavily:

- `Character` is the base class for combatants.
- `Player` extends `Character` with inventory, leveling, potions, saves, and progression.
- `Monster` extends `Character` with monster abilities, drops, and combat behavior.
- `BossMonster` extends `Monster` with a second combat phase and stronger rewards.
- `Weapon`, `Armor`, `Accessory`, and `Potion` are item types the player can collect and use.

## Core Features

- Character creation with player naming
- Save and load system using `savegame.json`
- Death recovery flow with restart or load-from-save
- Main menu loop
- Turn-based combat
- Persistent battle screen that redraws instead of flooding the console
- Block, potion use, abilities, escape attempts, crits, and miss chance
- Status effects like poison and burn
- Inventory and equipment system
- Equipment comparison hints in gear and shop menus
- Grouped inventory summaries for faster reading
- Shops and item selling at reduced prices
- XP, leveling, and stat growth
- Randomized loot and rarity-based gear progression
- Quest journal with reward milestones
- Expanded monster roster and multiple possible bosses
- Persistent town HUD with location, reputation, streak, and active quest
- Help screen and keyboard shortcuts for common menus
- Location flavor, NPC dialogue, and travel events between fights
- Streak-based danger and reward scaling
- Boss unlock and boss fight

## UX and World Improvements

Even though the project stays fully console-based, the game now has a much stronger sense of place and a more readable interface.

### Persistent HUD

Most town and management screens now keep a visible HUD with:

- HP and XP bars
- level and gold
- current gear
- current location
- reputation
- win streak
- active quest

That means the player no longer has to keep bouncing between separate screens just to remember their current state.

### Locations and NPC flavor

The world is now framed through locations instead of one generic menu. Examples include:

- `Town Square`
- `Whisper Market`
- `Ironforge Smithy`
- `Guild Hall`
- `Ember Camp`
- `Ruined Path`
- `Shadow Caverns`
- `Boss Gate`

Each location can show rotating ambient text, weather, time-of-day flavor, and short NPC lines. This does not change the game into a full map-based RPG, but it makes the console flow feel much more alive.

### Shortcuts and readability

Most town screens support quick commands like:

- `I` for inventory
- `Q` for quests
- `S` for save
- `H` for help
- `M` to return to the previous menu

The help screen also explains what stats and status effects actually do, which makes the game easier to learn for someone seeing it for the first time.

### Smarter feedback

- Shops and equipment menus now show comparison hints against currently equipped gear.
- Selling equipped gear requires confirmation.
- Manual saving confirms before overwriting the current save.
- Loot drops can recommend stronger gear when a clear upgrade appears.
- Inventory summaries group duplicate items instead of listing everything separately.

## Expanded Randomness

Randomness is a major part of how the game stays replayable.

### 1. Encounter randomness

Each battle can roll a random encounter context. These encounter modifiers can change things like:

- player accuracy
- monster accuracy
- critical hit chance
- potion effectiveness
- bonus gold rewards

Examples include:

- `Thick Fog`: both sides lose accuracy
- `Sacred Shrine`: player gets better crit and potion value
- `Treasure Winds`: winning yields extra gold
- `Blood Moon`: combat becomes more dangerous and aggressive

### 2. Monster randomness

Monsters are randomized in multiple layers:

- monster type
- health range
- attack range
- accuracy
- defense
- weapon
- armor

On top of that, monsters can roll affixes such as:

- `Savage`
- `Nimble`
- `Ironhide`
- `Glimmering`
- `Elder`

These affixes change stats and rewards, so the same base monster can feel very different from one encounter to the next.

The base roster now includes more enemy families as well:

- `Goblin Raider`
- `Cave Troll`
- `Young Dragon`
- `Skeleton Duelist`
- `Venom Slime`
- `Warden Golem`

### 3. Loot randomness

Enemy drops are chance-based and can include:

- potions
- weapons
- armor
- accessories

Loot is also rarity-based:

- `Common`
- `Uncommon`
- `Rare`
- `Epic`
- `Legendary`
- `Mythic`

Higher progression improves the odds of stronger rewards, but lucky low-level rolls can still produce very powerful gear.

### 4. Reward randomness

Gold rewards and drops are influenced by:

- monster type
- monster affix
- encounter context
- bonus drop rolls

That means one battle might be a normal farming fight, while another unexpectedly becomes a big payout with strong gear.

### 5. Boss randomness

Boss fights are no longer always the same encounter. The game can now roll different late-game threats with different stat profiles and behaviors, including:

- `Dread Knight Valtar`
- `Abyss Dragon Nyra`
- `Titan Warden Kharos`

That makes the boss slot feel more like a real endgame pool instead of a single scripted check.

### 6. Travel and world-event randomness

Before some battles, the game can trigger short travel events such as:

- a healer restoring health
- a scavenged cache giving a potion
- gold found in a damaged caravan
- a rescued traveler increasing reputation
- ominous tracks increasing the danger of the next fight

These events make the time between menu selection and combat feel less mechanical.

## How the Game Works

Here is the clearest way to explain the game as a demo:

"This is a console RPG where the player creates a hero and moves through a menu-driven adventure loop. The main gameplay is built around combat encounters, progression, and loot. The player fights randomized monsters, earns gold and experience, collects better gear, and gradually becomes stronger. Because weapons, armor, accessories, encounter conditions, and monster affixes are all randomized, each fight can play out differently."

"Combat is handled by a separate `BattleSystem` class so the turn logic stays modular. In battle, the player can attack, block, use potions, use combat abilities, or run away. The battle screen redraws in place and keeps the current state visible instead of printing a massive wall of scrolling text. Early fights also show recommendation tips, enemy introductions add more personality, and invalid combat input no longer throws away a turn."

"Outside of battle, the player manages inventory, equips gear, buys and sells items, tracks quests, and saves progress. Shops give a predictable path to improvement, while loot drops create the chance of finding unexpectedly strong equipment. Comparison hints make it easier to judge whether an item is worth buying or equipping. Accessories are limited to one at a time and can provide stat boosts or extra effects, which adds build variety without making the system too complicated."

"There is also a boss progression layer. After defeating enough monsters, the player can challenge a stronger boss enemy with better stats, unique behavior, and better rewards. The quest system adds another progression track by paying out milestone rewards for goals like defeating monsters, leveling up, and winning boss fights. Reputation and win streaks add a light meta-layer to the town and combat loop, so successful runs feel like they are building momentum. If the player dies, the game offers a recovery flow so they can quickly restart or load a saved game instead of losing everything."

## Running the Project

From the project directory:

```powershell
dotnet build
dotnet run
```

## Save File

The game writes progress to:

```text
savegame.json
```

in the project directory.

## Notes on UI

Even though this is a command-line game, the UI includes:

- colored menu sections
- HP and XP bars
- compact player summary panels
- in-place battle screen redraws
- grouped inventory summaries
- comparison hints in gear menus
- ambient location and NPC text
- quick keyboard shortcuts
- rarity-colored items
- cleaner inventory, battle, and shop layouts

This keeps the project console-based while still making it easier to read and more enjoyable to play.
