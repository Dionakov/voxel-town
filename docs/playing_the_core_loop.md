# Playing the core loop

A guide to the first rough version, to try it and judge it. The design and its reasons are in
[design/core_loop.md](design/core_loop.md).

The game starts on a title screen, where you create a world, play one again, or move one to the trash. A new world starts
with an axe and a pickaxe. To skip that screen in Godot, run `main.tscn` (F6): it plays the world "core_loop", or a new
one each time if you tick `StartFresh` on the Main node.

## Keys

| Key | What it does |
|---|---|
| E | Bag and recipes |
| T | Town: jobs and stock goals, the crews, the villagers, the buildings |
| P | Designs: save the building you look at, place a copy, follow the construction sites |
| M | Map: the town from above, to place designs on it |
| R, up and down arrows | While placing a design: turn it, raise it, lower it |
| I | Progress: the goals of the current stage and what they unlock |
| H | Every key |
| Esc | Close a screen, or pause: save, quit, settings, back to the title screen |
| Left click, held | Break. The lowest log fells the whole tree |
| Right click | Use a block (bench, chest, bed, counter), look after a villager, pick wheat, or place. Hold it to eat, or on an apple tree to shake the apples down |
| Middle click | Put the block you look at in your hand, if your bag has some |
| Ctrl + G | To test: building materials |
| Ctrl + L | To test: 40 of each piece to decorate with |
| Ctrl + N | To test: finish the current stage and unlock its recipes |
| Ctrl + K | To test: time goes 5 times as fast, and back |
| Ctrl + U | To test: a whole town of 13 people at work around you, with the stages before the sawmill finished |
| Ctrl + J | To test: a finished home in front of you, and a chest with what a copy takes |
| Ctrl + V | To test: add a villager without a home where you look |

The town screen opens after the first stage, and the designs after the second. The town screen shows the crews from 8
villagers on, and the history after the first day.

Keys with Ctrl only help to test the game. The game itself never mentions them, and a released version doesn't have them.
F3 shows numbers for developers.

## Everything in five minutes

Do this in a new world, so that your own world stays. The town replaces what stands within 30 blocks of you.

1. Stand on fairly flat ground, wait until the land around you is there, and press Ctrl + U.
2. Look around. The workshops with tiled roofs are along the middle street. Farmers, sawyers and smiths go to work, a minecart brings ore from its chest, and the wheel at
   the pond drives the mill and the sawmill. Foremen walk from one person to the next.
3. Walk into a home to see the furniture, and right click on the bed. Right click on somebody to see what they do.
4. Press T: the stock and its goals, what the last day made and used and the crews.
5. Press M, choose "Draw a road" and right click on two places. Give somebody the job of builder to see it built.
6. In one of the homes, press P, save it as a design and place a copy. On the map, drag to place a row.
7. Press Ctrl + K to go 5 times as fast. Two beds are free, so a small group asks to join within 10 minutes: answer at the trade counter.
8. Look for the slow point. The carpenters soon wait for each other at the only bench: make a second one in your bag (E)
   and put it beside the chests. A copied home takes the town about 9 minutes, most of it for the lamp and the furniture.

The rest of this guide has each part in detail.

## Decorating

Press Ctrl + L to get 40 of each piece, or make them at the carpentry bench. The first recipes come after the first home, and more with the next three stages.
Builders can make and place them too, when a design has them.

- **Walls and roofs:** timber-framed walls or framed planks, with or without a brace, glass and shuttered windows, roof tiles, awnings, flower boxes.
  Windows and roof tiles close a room like any wall.
- **Pieces that join:** garden fences and low walls reach the walls and fences beside them. Carpets of one color
  become one large carpet with a border around it: red, blue and green.
- **Steps:** wooden or stone. You walk up them without jumping. Villagers still hop from one to the next.
- **Furniture:** a bench, a shelf of books and jars, a fireplace, a barrel, a crate of apples, a wall banner.

A piece takes its direction from where you stand. Steps and roof tiles rise away from you. A chair and the pillow of a bed
point away from you too, and all other furniture looks at you. Press R to turn the one you look at.

Steps and roof tiles follow the ones above and below them, whatever their own direction. So lay a roof row by row, from
the walls up. Where rows turn a corner, the tiles shape themselves into corners, valleys, ridges and peaks, so a roof can
go around an L-shaped house. Steps do the same.

## The shortest way through

1. Press Ctrl + G twice. You have a home and a Trade Spot in your bag, except for the walls.
2. Build a room of planks: floor, walls, roof, a door. Put the bed, the table and a chair inside.
   The bed is two blocks long: aim at the place for its foot, and the pillow goes behind it.
   Right click on the bed says what is missing. The floor can't be grass or dirt.
3. Put down the trade counter, inside or outside. Right click on the counter to answer the people who want to live here.
4. Put down the chest and the bench outside. Put the axe or the pickaxe in the chest for a woodcutter or a miner. Press Ctrl + N to finish the first stage, then T, give the villager a job, and set a stock goal for them to work on.
5. Press Ctrl + K and watch. Walk up to somebody and look at them to read what they are doing, or right click on them for the rest.
6. Follow the goals in the corner, or press Ctrl + N to skip them.
7. For bread: finish the Camp stage, or press Ctrl + N until the millstone and the oven are in the recipes. Right click on grass with the hoe to make a field, plant one wheat seed there and put the others in the chest, put down a millstone and an oven, then give out the
   jobs of farmer, miller and baker, and set stock goals for wheat, flour and bread. In the Villagers tab, one person can have all three.

## Trying designs in two minutes

1. In a new world, press Ctrl + N twice to unlock the designs. On flat ground, press Ctrl + J. Look at the home and press P, then "Save as a design".
   The blocks that go into the design glow. Left click leaves one out or adds one, and holding the button does several.
   Right click saves.
2. Press P, choose "Home 1", change the planks into stone bricks if you like, and "Place it".
   Type another name or category at the top right. The designs are grouped by category here and on the map.
   "Copy as text to share it" puts the design in the clipboard, and "Paste" reads one that another player shared.
3. Aim at the ground nearby and right click.
4. Press Ctrl + V a few times, then T, and give those people the job of builder. Press Ctrl + K to go faster.
5. Then try a stranger shape: give the home a second room, a roof, a porch or a tower, and save it again.

## Copying a part of a building

1. Press P, then "Copy and place". Right click on two corners around the part, on the ground or on the blocks, such as
   the two ends of a wall. What will be copied glows. The keys for the height of a design include more or fewer layers.
2. Place the copy like any other design: R turns it, the same keys raise and lower it, and right click has it built.
3. The copy is also saved as a design, "Part 1", in the category "Parts". There you can name it, change its materials or delete it.

## Walls, floors and roofs without a design

1. Put down the door where you want it, and hold the block to build with.
2. Press P, then "Floor", "Walls" or "Roof". Right click on two corners. The keys for the height of a design work here too.
3. Builders do the rest, and make missing planks themselves. What you built already stays, so the door keeps its place.

The blocks show before you confirm. A roof lies on the walls below, built or planned, and follows them, for example around the
corner of an L-shaped house. Choose a box larger than the house to have the roof stick out. The keys for the height make the
roof flatter or steeper, and R makes it tent-shaped, one way or the other. Roof tiles turn toward the middle by themselves.
Planks close the ends of a tent of roof tiles.

## Digging a zone

1. Press P, then "Have it dug". Right click on two corners of the zone.
2. The first corner decides the height. The up arrow digs from there upwards, to flatten a hill, and the down arrow
   digs deeper.
3. Builders dig from the top down and bring the blocks to a chest, until the chests have 100 of each kind. They throw
   away the rest. What people built stays, and so do resource nodes, and ground that touches water.
4. In a large pit, some ground stays along the edge as steps, so that everybody can walk out.
5. The designs screen (P) shows how many blocks are left and can cancel it.

## Moving a building

1. Right click on the bed of a finished home, or press T and choose "Details" in the Buildings tab. An oven, a millstone
   and a furnace open their recipes, with a button for the building.
2. "Move it" makes the building glow, with its roof, porch and other rooms. Left click leaves a block where it is, such
   as a fence. Right click, then choose the new place. Builders make the copy first, from what is in the chests. Then whoever
   lived in the old one moves over, and the builders take it down and bring its blocks back.
3. "Take it down" makes it glow too, and right click confirms. A wall shared with the building next door stays. Chests, rails and flags stay where they are.
4. The designs screen (P) shows what is left to do and can cancel it. For each missing block, it says who will make it,
   or what is missing and what you can do. It says the same about a design before you place it.
   Look at the see-through blocks of a site to read its progress. A message tells you once when it stops and needs you.

## The map

1. Press M. Move with the walking keys and zoom with the wheel. The world goes on while you look.
2. White names are buildings that work, red ones miss something. Dots are people, in the color of the crew that does
   their job. Their name and what they do are beside the dot, in yellow if they have nothing to do.
   In a crowd, point at somebody to read theirs.
3. Click a saved design, aim with the mouse and right click to have it built there. R turns it, left click cancels.
4. Keep the right button pressed and drag to place rows of the design, up to 30 copies with streets of 2 blocks. Each
   copy stands on its own ground. The red ones can't be built and are left out. This works without the map too.
5. "Draw a road" shows a paved road from right click to right click. The keys for the height of a design make it 1 to 9
   blocks wide. A third right click confirms it, and left click goes back. Villagers with the Builder job lay
   it, from any chest that has paving, and carpenters make what is missing. It goes around houses and fields, ends at the ground around a house that you click, and
   joins the roads that are there. It goes around a pond, and crosses a river on a bridge of planks. When the way around a
   hill is long, builders dig a tunnel, but never through ore or what somebody built. The designs screen (P) shows how much is left and can cancel it.
6. "Draw rails" does the same for a minecart: right click on the minecart, then on a chest in town. The rails keep away
   from other chests, and smiths make what is missing.
7. Workshops show in green when somebody works there, in yellow with the reason when they wait, and in red when nobody has
   the job. Chests turn red when they are full.
8. "Show where people walk" colors the ground: red is where people walked most for their work in the last day, so a road
   pays off there. Blue is paved already.
9. Diamonds are the resource nodes you came within 24 blocks of, with their kind and purity. A dark one is more than 48
   blocks from every chest, so miners don't go there.
10. Only what is loaded shows, except for these nodes, and nothing higher than 120 blocks above you.

## Finding the slow point

1. Press T. Each good shows how many were made and used in the last day. Red means that the stock runs down.
   A bar on each job shows what its people's last minutes went to: work, the way, or waiting. When half of it goes to
   the way or to waiting, a line says why. A long way calls for a closer chest, a road or a cart.
   Every stock goal starts at 0 and only changes when you change it, so raise the goals when the town grows.
2. Right click on a millstone or an oven, then "What villagers need to work here": it says who works there, or what they
   wait for.
3. Make paving at a bench (1 cut stone gives 4) and right click on grass or dirt with it: it goes into the ground.
   Everybody walks 1.5 times as fast on it, and goes a little out of their way to use it.
4. A town needs 7 or 8 bread in a day for each villager. Press Ctrl + K to see a day in 9 minutes.

## Outposts

An outpost is a chest beside a far node.

1. Villagers work within 48 blocks of any chest. The miners walk to the outpost, and put the ore in its chest. It counts
   for the whole town.
2. Leave some food in that chest, or the miners walk back to town to eat.
3. Shorten the way when it takes too much time: paving, then hand carts, then rails and a minecart.

## The smithy

1. Press Ctrl + N until the furnace is in the recipes. In the town screen, ask for iron ore and coal, and give somebody the
   job of miner. The nodes are often far: start an outpost.
2. Put down a furnace, with an anvil 5 blocks or less away. The first anvil takes 5 iron, which you smelt yourself.
3. Give somebody the job of smith. They keep one of each tool in the chests, and whoever needs one takes it.
   Pickaxes, axes, hammers (carpenters, builders, smiths) and hoes make the work twice as fast.

## Water wheel and carts

1. Finish the Smithy stage, or press Ctrl + N. Both need nails.
2. Put the wheel beside water, 8 blocks or less from a millstone. It turns if it works. Right click says why it doesn't.
3. Carpenters keep one hand cart in the chests, and whoever has a job takes it. They carry 24 items instead of 8.

## Comfortable homes

1. Finish the Wheels stage, or press Ctrl + N. The lamp and the cupboard take iron and nails.
2. Make a home for one person with 12 blocks of floor, a lamp, a cupboard and a rug. Right click on the bed says how good the
   home is and what the next level needs.
3. The four levels are cramped, simple, comfortable and mansion. Their rules are in `building/data/home.tres`.
4. A better home makes its owner happier, and happy people walk and work faster. So do 4 neighbors in other homes within 24 blocks.
   4 workstations within 24 blocks make people less happy.

## What comes next

Press I to open the Progress screen. It shows the goals of the stage you are at with what they let you make. Below, click on a stage
that you finished to see its goals and what it gave you. The screen also counts the better recipes that you found in ruins.

The History tab of the town screen (T) shows how the town grew: a bar for each day, for its villagers
or one good. It starts when the first day is over, and keeps the last 60.

To follow somebody, right click on them and choose "Pin to the screen". The top left corner then shows their face, what they
do, and an arrow to them. Several villagers can be pinned.

Right click on a villager to see what they made and built since they came, and how far they walked. A message names
the first in town to reach 100 of a good.

## Crews

1. With 8 villagers or more, press T and open the Crews tab. Press + to add people without a job, or choose a crew
   instead of a job in the Villagers tab.
2. Choose a foreman for each crew. The foreman makes nothing: they walk from one person to the next, and move
   whoever has nothing to do to the job of the crew that needs hands most.
   A foreman is one pair of hands less, so start with a crew of about four people.
3. Your part is then the stock goals and the size of each crew. A job you choose by hand takes somebody out of their crew.

## What comes first

Without an order from you, people do what the town lacks most, compared with its stock goals.
Everybody starts with the work within 48 blocks of their bed, and leaves the rest to the people who live there, if somebody
does. They only go far when nothing else is left to do. So a home beside a far mine gives it its own miners.
To choose who sleeps there, right click on a bed and press "Give to...". The two people swap their beds.
To change the order:

- **A crew:** press T, open the Crews tab, and drag the lines of its list. With a foreman, everybody in the crew
  does the first thing on the list that is possible, and changes job for it. Without one, they keep to what is for their job.
- **The people who have a single job and no crew:** press Priorities on the job in the Work tab.
- **One villager:** right click on them, or press Details in the Villagers tab. Their own order comes before that of the crew
  or the job, until they get another job.

The list says who is at each thing now, and why something can't be done. A change works at once: whoever does something less
urgent drops it, puts down what they carry, and starts. A meal or a night isn't interrupted. A new stock goal waits
until they finish their trip. Auto goes back to what the town lacks most.

## Chests for some goods only

Open a chest, press "Choose what they bring" and tick items, for example only wheat for the chest beside the mill. Search
for a name, or tick a whole group such as "Food" at once. "Copy" and "Paste" give another chest the same choice. You can
still put in anything yourself. Somebody who carries what no chest accepts keeps it, and says so.

## Rails and minecarts

1. Finish the Comfort stage, or press Ctrl + N. Smiths make rails (1 iron and 1 plank for 4) and minecarts.
2. Put a chest at the mine and the minecart beside it. The chest beside the minecart is the one it empties.
3. Lay rails from the minecart to a rail beside a chest in town, by hand or with "Draw rails" on the map (M). They turn, and go up and down one block at a time.
4. The minecart leaves by itself with up to 60 goods and comes back. Food and tools stay in the mine, for the miners.
   Right click on its place beside the chest says what it does or needs.

## The sawmill and a town of 100

1. After the Rails stage you can make a saw bench (6 iron, 10 nails, 10 planks). It works wherever
   it stands.
2. A sawyer gets 12 planks from a log instead of 8. A water wheel 8 blocks or less away makes it 3 times as fast.
3. The last stages ask for 45, 60 and 100 villagers. Drag rows of homes on the map to keep up.

A tick with 100 villagers took about 2 ms on average in the cloud, and 26 ms at worst. Drawing 100 villagers was not
checked.

## Far away

When you are so far that the world around your people isn't loaded (about 500 blocks), they stand still, and the chests
change instead as in the last day that they worked: up to each stock goal, and never below zero. On your way back, a
message says what changed.

## People who want to live here

1. Build a Trade Spot and a home with a free bed, and put 3 meals in a chest for each villager and for the newcomer.
2. A minute later, a message says who wants to live here. The corner of the screen keeps saying so.
3. Right click on the trade counter to answer. "Not now" lets them wait.
4. The next person comes 3 minutes after your answer. From 8 villagers on, groups come every 10 minutes. The trade counter
   and the Villagers tab say when, or what the town is missing.

A group has up to 4 people in a small town. A town of 60 or more can get 12 at once, if it has the beds and the food.

## Copper

The Crews stage teaches you to smelt copper. The ore only lies in the red canyon and the mesa. There is always a red canyon about
420 blocks from where you start. Put a chest beside a copper node, and homes nearby so that the miners don't walk all day.
Copper makes lantern posts, green roof tiles and the town bell. Right click on the bell to ring it.

## Old chests

1. People left a chest in every place they built and abandoned: ruined houses, watchtowers, mines, windmills, farms and so
   on. It has a mossy lid and stands on the lowest floor. Right click opens it and shows what is inside.
2. It holds what fits the place, such as a hammer and nails in an old forge or flour in a windmill. The desert pyramid and the
   jungle temple hold several glow crystals, which nobody can make. Next to that it holds goods and old plans until you have them all. Each plan is a better recipe for something you make
   already, such as 3 bread from 1 flour instead of 2. Villagers use it by themselves from then on.
3. One chest in four also has an old map. It leads to a chest at least 300 blocks away with much more inside: 4 kinds of goods
   instead of 2, and 3 times as many of each. Away from your town, an arrow in the corner of the screen shows the way.
   You have one map at a time.
4. There are seven plans. No stage needs them.

## Settlers

A few ruins, at least 300 blocks from the middle of the world, still have somebody living there. Each settler has something
that newcomers never have:

| Settler | Lives in | Brings | Wants |
|---|---|---|---|
| Old smith | Old forge | Is a master smith already | 20 iron, 20 coal |
| Old miller | Old windmill | Is a master miller already | 30 wheat, 10 bread |
| Teacher | Lost village | People who work within 16 blocks earn stars twice as fast | A bookshelf, 10 bread |
| Scout | Watchtower | The map shows the 12 nearest ruins | A lamp, 10 apples |

1. A message says when you come near one. Right click on them to see what they want.
   The map then shows where they are.
2. Bring the goods and press the button. They move to the town once there is a free bed and you have left their ruin.
3. Old maps lead to the ruins where a settler waits, before any other ruin.
4. There is one of each at a time. If one dies, another one waits in the next ruin of that kind.

The same corner shows the way back: an arrow to each town, and one to the nearest chest that you left far from all of them.

## What to look at

- **Designs.** Is the see-through copy easy to place? Are categories enough to find a design again?
- **Watching a site.** Do you want to see builders climb, or is their long reach fine?

- **Building by rules.** Is a closed room around the bed clear enough? Is it fun to do by hand?
- **Watching.** Does a villager's day read well from a distance? Is the item over their head useful or ugly?
- **Jobs and goals.** One or several jobs per villager, and stock goals for the town: enough control, or too much? Do you think in
  numbers (the Work tab) or in people (the Villagers tab)?
- **The screens.** `dev/labs/ui_lab.tscn` shows all of them over a sample town at once. What do you look for and not find?
- **The farm, the mill and the bakery.** Do you want to move them closer together? That is what the loop is for.
- **Outposts.** Resource nodes are often 40 to 80 blocks away. A chest beside one makes a miner go there, and the game
  now says so. Is it clear enough?
- **Time to the first villager without debug keys.** Nobody has timed it.

## How long each stage takes

Measured on 2026-12-24 by a script that played new worlds from the first tree on, by the game's rules and without debug
keys: three games without merchants, and two with one merchant from 6 villagers on.

| Stage | Minutes | What takes the time |
|---|---|---|
| Settle in | 3 | |
| Open the gates (then "Open for trade") | 12 or 13 | Wood and stone for the Trade Spot |
| Camp | 27 to 29 | Making goods to sell for the first three villagers |
| Daily bread | about 41 to 59 | Homes, and 1,000 Toxels per villager. It was still two stages, "Village" and "Daily bread" |
| Smithy | 14 to 32 | The first iron, then a smith |
| Wheels | 7 to 23 | Villagers and their homes |
| Comfort | 19 to 33 | Furniture for 8 homes |
| Crews | 14 to 32, or 5 to 9 with a merchant | Homes for 20 villagers |
| Rails | 20 to 72 | 10 to 15 once the rails are drawn. In the long games the script did other things first |
| Sawmill | 25 to 34 | Homes for 45 villagers |
| A large town | 42 to 103 | Homes for 60 villagers |
| A hundred people | 129, in the one game that got there, after 8 h | Homes for 100 villagers in two towns |
| **From the first tree to the end of Crews** | **2 h 35 to 3 h** | |

The script never hesitates, looks around or gets lost, and it walks straight to ore that a player has to find
first, so expect a person to need clearly longer. It chooses in the menus without opening them. It can't tell whether
a screen is clear, whether a stage is fun, or what the frame rate is.

- **Rails stay empty when nobody mines.** Miners stop at their stock goals. Raise the goal of the ore.
- **From 60 people on, most have nothing to do** when every stock goal is reached. They stand together and talk meanwhile, so a crowd that talks is a town with hands to spare.

These games were played when villagers still cost money, earned by selling goods. Since 2026-12-29, people come for free and
nothing can be sold, so the first stages take another time now. On 2026-12-29, villagers became twice as hungry, a batch of flour or
bread went from 4 to 30 seconds, and the bread goals grew with it. No whole game was played since.

## Numbers that are guesses

| What | Now | Where to change it |
|---|---|---|
| Trees grow in | 15 minutes | `GrowSeconds` in `blocks/data/oak_seedling.tres` and `apple_seedling.tres` |
| Apples from a shaken tree | 4 to 7 | `ShakeDrops` in `blocks/trees/data/apple_tree.tres` |
| Leaves of an apple tree that give an apple | 1 in 4 to villagers, 1 in 10 when broken | `Chance` in `blocks/data/apple_leaves.tres` |
| Apples grow back in | 10 minutes | `GrowSeconds` in `blocks/data/picked_apple_leaves.tres` |
| Wheat ripens in | 5 minutes | `GrowSeconds` in the three `*wheat.tres` stages |
| Player hunger, full to empty | 25 minutes | `player/Hunger.cs` |
| Villager food and rest, full to empty | 15 and 45 minutes | `villagers/work/Needs.cs` |
| Food in an apple, in a bread | 15 and 40 | `Food` in `items/data/` |
| Goods for one bread | 1 wheat | `crafting/data/flour.tres` and `bread.tres` |
| Items carried | 8 | `CarryCapacity` in `villagers/people/data/` |
| Fiber, seeds and other extras kept | 100 of each, villagers throw away the rest | `MaxByproducts` in `town/work/StockGoals.cs` |
| Trees in a field | 5 blocks apart | `town/work/Planting.cs` |
| How far villagers look for a way | About 100 blocks around obstacles | `navigation/Pathfinder.cs` |
| Distance from a chest | 48 blocks | `town/work/TownWork.cs` |
| Distance from their bed to the work they do first | 48 blocks | `villagers/work/Worker.cs` |
| Room in a chest | 500 items | `town/storage/Chest.cs` |
| Speed on paving | 1.5 times | `WalkSpeedRatio` in `blocks/data/paving.tres` |
| Speed of iron tools | twice | `Speed` in `items/data/iron_*.tres`; axes and pickaxes are 4, stone ones 2 |
| Speed near a water wheel | 3 times, 8 blocks around | `machines/data/water_wheel.tres` |
| Items in a cart | 16 more | `CartCapacity` in `items/data/hand_cart.tres` |
| Height that the player walks up without a jump | 0.3 blocks | `StepHeight` in `player/Player.cs` |
| Light of a lamp or a fireplace | 7 blocks around | `blocks/fixtures/Lamps.cs` |
| Raccoons in a night | 1 for 2 villagers, 10 at most | `nights/NightPlan.cs` |
| A raccoon | 50 health, bites for 6, 4 blocks per second, takes 8 items. Fists hit for 4, clubs for 8, daggers for 12 | `nights/Raccoon.cs`, `fighting/FightStep.cs`, `Damage` in `items/data/` |
| Newcomers | One a minute after the town is ready, then one every 3 minutes. From 8 villagers, every 10 minutes, up to 4 people or a fifth of the town, and 12 at most. 3 meals each in the chests | `town/arrivals/Arrivals.cs` |
| Goods for one iron | 2 iron ore, 1 coal | `crafting/data/iron.tres` |
| Crews | From 8 villagers | `VillagersNeeded` in `town/crews/Crews.cs` |
| Jobs of each crew | Food; wood and building; mining and metal | `town/crews/data/` |
| A foreman moves | One person every 5 seconds | `town/crews/Crews.cs` |
| A minecart | 60 items, 6 blocks per second | `town/rails/Minecart.cs` |
| Goods for rails and a minecart | 1 iron and 1 plank for 4 rails; 8 iron and 8 nails | `crafting/data/rail.tres` and `minecart.tres` |
| Roads | 2 blocks wide, about 40,000 cells searched per click, a block up costs as much as 2 blocks around, a block of bridge as much as 5, a block of tunnel as much as 6 | `building/roads/RoadPlanner.cs` |
| Rows of a design | at most 30 copies, streets of 2 blocks | `building/designs/DesignRows.cs` |
| What the map shows | 20 to 240 blocks from top to bottom | `ui/screens/map/MapScreen.cs` |
| Recent time of a job | the last 5 minutes count most; a line from 50% on the way or waiting | `villagers/work/TimeUse.cs`, `ui/screens/town/JobCard.cs` |
| An old chest | 2 kinds of goods, or 4 kinds and 3 times as many with an old map | `exploring/data/` and `exploring/OldChests.cs` |
| What each ruin holds | one or two kinds of goods | `Treasures` in `world/generation/landmarks/data/` |
| Settlers | From 300 blocks from the middle of the world | `exploring/settlers/data/` and `exploring/settlers/Settlers.cs` |
| Old maps | In 1 chest out of 4. They lead at least 300 blocks away, first to settlers up to 1,200 blocks away, and the arrow shows from 48 blocks from your chests | `exploring/OldChests.cs`, `exploring/OldMap.cs`, `exploring/WaysHome.cs` |
| Arrows home | From 48 blocks from your chests. A chest 100 blocks from the town counts as a place of its own | `exploring/WaysHome.cs` |
| Better recipes | 25 to 50% more from the same goods | the recipes with `Improves` in `crafting/data/` |
| Stage goals | 3, 5, 8, 12, 15, 20, 25, 45, 60, then 100 villagers | `progression/data/` |

## Taken from drafts that aren't approved

- **Trade Spot economy:** the furniture recipes, the trade counter,
  4 fiber and 1 or 2 seeds per tree.
- **Villager needs:** only food and rest, looked after at 40. Nobody dies or leaves.
- **Bread chain:** 2 wheat for 1 flour, 1 flour for 2 bread, 5 seconds to harvest, 30 seconds to grind or bake.
  One miller and one baker make about 155 bread in a day, enough for 20 villagers.
- **Made up for this version:** the eight traits, the smithy and all it makes, the water wheel, the cart, the sawmill, the lamp, the
  cupboard, the rug, all the pieces to decorate with, the small groups, the crews and what a foreman does, the rails and minecarts, and every goal.

## Known limits

- The light of a lamp goes through walls.
- A fireplace glows but doesn't light the room.
- Villagers can jump over a fence or a low wall.
- Minecarts drive through people and through each other, and only stop at the first chest on their way.
- Furniture turns by itself, and the player can't choose: a chair looks at the table beside it, a bed has its pillow at a wall,
  and a cupboard or a chest has its back to a wall. The rest always looks the same way.
- Villagers sit beside their bed to sleep, and those without a tool swing an empty hand to work.
- When there's no way to a workshop, villagers give up and the town screen says
  "Can't get to the millstone".
- The frame rate with many villagers still has to be checked on the Mac.
