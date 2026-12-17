# TAPESBOUND
A project to demonstrate the possibilities of creating a video game. This game was made to be showcased for an audience on the Ferstruc TAPES Vol 2. Gameplay and art are inspired by the SNES classic Earthbound.

Open the project with **Unity 6.3 LTS (6000.3.27f2)**.

## Dialogue & quests

Everything below is set up in the Inspector, no code needed. The City scene has a working example: Shoenice's liquor quest.

### Writing dialogue
Create one through `Create > Dialogue`:

| Asset | Use |
| --- | --- |
| Dialogue Text | Plain lines. |
| Dialogue Event | Lines + UnityEvents that fire on a line number. |
| Dialogue Options | Lines + up to 2 choices (Yes/No) shown after the last line. |
| Dialogue Timeline | Pauses the timeline while it's on screen. |

Every line has a **Commands** list that runs when the line appears:

| Command | Does |
| --- | --- |
| GiveItem / TakeItem | Adds/removes an item and prints *"You got the Liquor!"* right after the line. |
| GiveMoney / TakeMoney | Same for money. |
| StartQuest / CompleteQuest | Starts or completes a quest (rewards included). |
| AdvanceQuest | Adds progress to an objective (by key, empty = current objective). |
| SetFlag / ClearFlag | Story flags, like Earthbound's event flags. |
| PlayDialogue / PlaySound | Plays another dialogue right after this line / a sound. |
| SetOutfit | Changes MC's clothes (e.g. from the pajamas). They stay on in the next scenes and in the save. |

Tick **Silent** to skip the message. Text can use `{player}` and `{money}`, and rich text like `<color=red>` types out correctly.
Each option of a Dialogue Options has a Next Dialogue, Commands and a UnityEvent. An option without a Next Dialogue ends the conversation.
The messages ("You got the {item}!") and an optional text blip sound and `@` line prefix are set on the **DialogueManager**.

### NPCs
`DialogueTrigger` plays its **Default Dialogue** (cycling each talk), unless one of the **Conditional Dialogue** entries matches. They are checked top to bottom and the first one where all conditions pass is used:

- **QuestState**: a quest is NotStarted / Active / ReadyToTurnIn / Completed
- **Flag**: a story flag is set
- **HasItem / HasMoney**

A Dialogue Options has up to four options, shown in two rows of two.
Every condition has a **Not** toggle. Put the most specific situations at the top, e.g. Shoenice: *Completed → Ready to turn in → Active → Not started*.
A DialogueTrigger also works without an NPC component (signs, presents, trash cans).

### Quests
Create one through `Create > Quest > Quest`:

- **Objectives**: `TalkTo` an NPC (drag the NPC from the open scene into *NPC In Scene*), `CollectItem`, `Flag` (e.g. set by an EventTriggerZone when reaching a place) or `Custom` (advanced by an AdvanceQuest command with the same key).
- **Objectives In Order**: steps are done one by one, later steps stay hidden in the quest log.
- **Requires Turn In**: when all objectives are done the quest waits as *Ready to turn in* until a CompleteQuest command runs, usually in the quest giver's conditional dialogue. Without it the quest completes by itself.
- **Rewards**: money and items are given on completion and printed in the text box. *On Complete Commands* can set flags or start the next quest. *Complete Dialogue* replaces the default "Quest complete" message.

Start a quest with a StartQuest command, or add it to **Starting Quests** on the scene's QuestManager.
Progress is kept by the QuestManager (it survives loading another scene), never inside the quest asset.

### Quest log
Press **Q** (or **!**) to open the quest log, a paper note: up/down to select, **Space** / **A** to track a quest, **Q** or **Shift** to close.
The tracker is one quiet line with the step to do now. It sits in the black bar above the picture when there is room (phones held upright), otherwise in the top left of the picture. When a quest starts or moves on it shows at full strength for a few seconds ("New quest: ..."), then dims; it hides during conversations, menus and cutscenes.
The QuestManager creates this UI when the scene has none, copying the dialogue box's font. Add a `QuestUI` component yourself to change it: the tracker strip, outline and dim level, the paper and ink colours of the log, sizes and texts are all in its inspector.

### Events
- **EventTriggerZone**: put it on a trigger collider. When the player walks in it plays a dialogue, runs commands and/or a UnityEvent. Use *Once Flag* to only trigger it once.
- The **GenericEvents** asset (`EventBehaviour`) has StartQuest, CompleteQuest, SetFlag, GiveMoney, JoinParty and LeaveParty for UnityEvents and timeline signals.

## Underwhere: the train chapter

Open `Assets/Scenes/Underwhere Train.unity` and press Play. It's the whole of script 0.2, in one scene.

- **Train Chapter Director** runs the cutscenes. Pictures, sounds, dialogue and timing are all in its inspector. Set **Start At** to *Player Control* to skip the opening while testing.
- Every room is an object under **Train**, with a **Floor** (the outline you can walk in), its doors and its people. Doors are `RoomDoor` components: walk in and you come out at the door's **Arrival** point.
- The machinist's door is a `KnockingDoor`: add or remove **Knocks** to change how many it takes.
- On phones the **Touch Controls** show in the black bars around the picture, see *Phone controls* below.
- After the chapter card the director loads **Next Scene** (*MC Bedroom*). The prologue isn't saved, the first save is made in the bedroom.
- The dialogue font is drawn on a 16 pixel grid, keep its size at 16 (or 32) so the text stays sharp.
- Dialogue is in `Assets/Dialogues/Underwhere`, art in `Assets/Sprites/Underwhere`.
- The sound effects in `Assets/Audio/SFX/Underwhere` are generated placeholders, and the earbuds and first ambience both use *Earthbound type beat*. Swap them on the director.

## Party & co-op

### Party members
A party member is a **Character** (`Create > Character > New Character`): a name and an animator controller with `Horizontal`, `Vertical` and `IsWalking` (`LastHorizontal`/`LastVertical` are optional).

- **Joining**: use the **JoinParty** / **LeaveParty** commands (on a dialogue line, option, quest or event zone). They print *"Paula joined the party!"* unless Silent. Or add the character to **Starting Members** on the scene's PartyManager.
- Like Earthbound, up to 3 members travel with the player. They walk in line behind the player (**Line Spacing**), and the party stays the same when loading another scene.
- Every scene with a player gets a PartyManager by itself. Add one to the Player yourself to change its settings.
- **What a member looks like**: a `Follower` placed in the scene for that character is used (it stays hidden until they join, like *Peniswise Party* in City). Otherwise the PartyManager creates one, from **Member Prefab** when set.
- The **InParty** condition works everywhere conditions do. Put a **ConditionalActive** component on an NPC with *InParty (Not)* to make them disappear once they joined. It also works for other things, like showing someone after a quest.
- The demo starts without party members. Add a character to the Player's PartyManager (Starting Members) to try the party out.

### Playing together
Player 1 plays the leader with the keyboard and the first controller they use. Anyone else presses **Start** on their own controller to take over the next free party member (P2 to P4), and **Select** to give it back; it then walks back into line. Unplugging a controller also leaves.

| | Keyboard | Gamepad | Other joysticks | Touch |
| --- | --- | --- | --- | --- |
| Walk | Arrows / WASD | Left stick / D-pad | Stick / hat | D-pad |
| Talk, check, read on | Space | A | Button 1 or 2 | A |
| Menu | Shift | B | Button 3 | ☰ (top right) |
| Quest log | Q | Y | Button 4 | ! (top right) |
| Join as a party member | | Start | Button 10 | |
| Leave | | Select / Back | Button 9 | |

- Everybody stays on one screen: the camera frames all players and nobody can walk off the screen (**Screen Margin** on the PartyManager).
- Co-op players can talk to NPCs, check things, read on in the text box and trigger EventTriggerZones. The menu and quest log belong to player 1. Everybody waits while player 1 is in a conversation, a menu or a cutscene.
- "P1"/"P2" tags show above the characters and join messages show top right. The PartyManager creates this `CoopUI`; add one yourself to change the colors or text.

## The demo, scene by scene

The build list is the order of the demo: **Underwhere Train** (prologue) → **MC Bedroom** → **MC Livingroom** → **MC Dad Room** → **MC Bathroom** → **Studio Floor 5** → **Studio Floor 6** → **Banana Room** → **MBK Room** → **City**. The other scenes stay in the project for testing but are not in the build.

- A door to another scene is a `LevelLoader` on a trigger collider: set **Scene Name** and **Arrival**. Only the player sets it off.
- Put a `SceneArrival` where the player should come out and give it the same **Id** as the door's Arrival. Without one the player stays where the scene put them.
- Bedroom: the door on the left goes down to the living room, the chest of drawers is MC's closet (change out of the pajamas). Living room: the door on the left goes back up, the two doors in the back wall go to Dad's room and the bathroom, the open door on the right goes out to the City. The way out of Dad's room and the bathroom is the rug at the bottom. In the City the door the player starts next to leads back into the house.
- Act 1, the house: the screen shakes now and then (`ShakeNowAndThen`) until MC meets the kid outside (`kid_intro_done`). The front door only opens once MC is dressed (`changed_clothes`) and used the toilet (`used_toilet`); before that it says why (EventTriggerZones on the door, the door itself has a ConditionalActive). Using the toilet fades out and in and puts the kid at the bathroom window. Outside, the first time, the kid's scene plays (timeline *MBK Outside* in City, started by the trigger at the door) and starts the quest *Missing Underwear*.
- Act 1, the town: Schleep Studios is the big building east of MC's house (the sign covers TOWN HALL). Floor 5 has the helpdesk, two desks, the elevator and Dad, who walks over the first time (timeline *Dad Office*), gives cash and starts *Pray to Banana*. The elevator is a check on its doors (`GoToScene` on GenericEvents). Floor 6 has Kappert, Jesse's PC and the Banana's door (open once `dad_office_talked`). Tipping the Banana sets `banana_blessed`, which completes the quest. Coming out of the studio MBK runs up and joins the party (timeline *MBK Runs Up*). At his house (the small orange one next to Shoenice's) he talks, then MC finds the Sewer Scanner under his pillow and MBK stays home. The Sumo Wrestler on the manhole in the middle of town ends the demo with the To be continued card (`EndDemo`), then the first screen.
- The new art is in `Assets/Sprites/Act1`, drawn by `Tools/Act1Art/make_act1_art.py` and `make_act1_round2_art.py` in the style of the living room. Replace any file by hand-made art with the same name and size.
- Every door uses the same pixel transition (`ScreenTransition`): the picture breaks up into bigger and bigger pixels while it darkens in steps, and comes back the same way in the next area. Its style (mosaic or only darkening), times and steps are on `Assets/Resources/Screen Transition.prefab`. The train chapter's cutscene fades stay as they are.
- A timeline that plays when its scene loads (the bedroom wake-up, Dad's "Morning son!") is an intro: it only plays the first time. Coming back through a door, or continuing a saved game, skips it, so the player comes out at the door. The flag `intro_seen:<scene name>` remembers it.
- Doors don't work while a cutscene moves the player around.
- Flags, quests, the party, money and items carry over to the next scene. Every scene has its own `PlayerInventory`, the first one of a game starts with what is set in its inspector, later ones take over what the player carries.

## Phone controls

Every scene with a player gets the **Touch Controls** prefab (`Assets/Resources/Touch Controls.prefab`) by itself, unless the scene has its own. They show on phones and tablets, and on a computer as soon as the screen is touched. Tick **Always Show** on the prefab to try them in the Editor.

- They sit in the black bars around the picture and are sized for the phone, held upright or sideways. Once the screen is touched they stay, also in the next scenes.
- The d-pad and buttons are a virtual gamepad: **A** talks and reads on, **☰** opens and closes the menu (B), **!** opens and closes the quest log (Y). In the quest log the d-pad picks a quest and A tracks it. In the menu and in the text box's options the d-pad moves the cursor and A picks; options and menu entries can also be tapped.
- The menu and quest buttons hide in scenes without a menu or quest log.

## Acts

**Acts** in the menu (and on the first screen, next to Continue / New game) asks which act to go to, then "Go to ...? Yes / No". Yes starts that act from its beginning, with the game as it is at that point, and saves from there.
The acts are listed in `Assets/Resources/Acts.asset`: per act a short button name, the title for the question, the scene and arrival point it starts at, and the flags, items, money, party members and outfit it starts with. Add Act 2 to 4 as one more entry each (the text box has room for four).

## Debug menu (for testing)

Nothing of it shows until it is opened:
- **F1** or **`** (backquote) on a keyboard, again to close;
- on a phone: **five quick taps in the top left corner** of the screen;
- or open the page with **?debug=1** at the end of the address, e.g. `https://armin-rkb.github.io/TAPESBOUND/?debug=1`.

Up/down (arrows, d-pad, stick) picks, **Space / Enter / A** does it, **Shift / Esc / B** goes back. On a phone tap the rows (the on-screen d-pad rests while the menu is open). The game waits while it is open.

| Entry | Does |
| --- | --- |
| Jump to an act | Starts an act from the act list, like Acts. |
| Jump to a checkpoint | Places inside Act 1 with the flags, quests, money, items and party they need: studio floor 5, the Banana's room, MBK's house, the sewers (end). They are entries in `Assets/Resources/Checkpoints.asset`. |
| Jump to a scene | Any scene of the build, at where it starts or at any of its arrival points. |
| Flags | Every flag the game uses, tap to switch it on or off. |
| Quests | Per quest: start, advance one step, complete, reset (never started). |
| Items and money | Give or take any item, money +100 / -100. |
| Party | Add or remove any character. |
| Outfit | Pajamas or day clothes. |
| Skip cutscene / Skip dialogue | Closes the text box; a cutscene jumps to its last moment, so what happens at its very end still happens. |
| Fast text, Game speed | Lines show at once; 1x, 2x, 4x. |
| Walk through walls, Fast walk | Walls let MC through (doors still work); walk 2.5 times as fast. |
| Save now, Delete save, Restart act | |
| Overlay | Build label, scene, player position, FPS, set flags, quest step, collider and trigger outlines. |
| Sound | Mute. |

The flags and arrival points come from `Assets/Resources/DebugCatalog.asset`, filled before every build (or *TAPESBOUND > Debug > Refresh Debug Catalog*).

## Saving

The game saves by itself to `PlayerPrefs` as JSON, which in a web build stays in the browser:

- When a scene loads, and a second after flags, quests, the party or the inventory change.
- A save has the scene, where the player stands, the outfit, flags, quests with their progress, the party, items and money.
- The prologue isn't saved (the train director sets `SaveGame.AutosaveBlocked`).
- When there is a save, the first screen asks **Continue / New game** in the text box.
- Items, quests and characters are saved by key through `Assets/Resources/SaveCatalog.asset`. It fills itself when those assets change and before every build, or with *TAPESBOUND > Save > Refresh Save Catalog*. *TAPESBOUND > Save > Delete Saved Game* removes the save of the Editor.
- In code: `SaveGame.HasSave`, `Save()`, `Continue()`, `NewGame()` and `Delete()`.

## Web build

*TAPESBOUND > Build > WebGL* builds to `Builds/WebGL`. From the command line:

```
Unity.exe -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod WebBuild.BuildFromCommandLine -logFile build.log
```

- The files are gzipped and unpack themselves in the browser (decompression fallback), because GitHub Pages can't send the headers for compressed Unity files.
- The **Phone** template (`Assets/WebGLTemplates/Phone`) fills the whole screen and stops the page from scrolling or zooming. Held upright, the picture is as wide as the screen (whole-number scaling first, then a last sharp stretch, see `PortraitFill`).
- The template also has the page's icons (favicon, home screen icons, `manifest.webmanifest`) and the picture for shared links, made from the logo by `Tools/WebIcons/make_icons.py`. The build copies them next to `index.html`.
- The camera is put on the pixel grid while it renders (`PixelSnapCamera`), so the world and the UI stay sharp and still while walking.
- Browsers only play sound after the first tap, the train chapter waits for one (*Tap to start*).
- To try it, serve the folder with any web server, e.g. `npx http-server Builds/WebGL`. Opening `index.html` from disk doesn't work.
- To test a scene in the browser, type in the console: `unityInstance.SendMessage("Save Game", "JumpToScene", "MC Livingroom|FromBedroom")`. `unityInstance.SendMessage("Save Game", "LogPlayer")` prints where the player stands.
