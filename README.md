# Tsotsi — side-scrolling infinite runner (Unity, mobile)

You are the Tsotsi. The job in Jozi is done, the loot bag is on your back, and a police van is on your tail. Dodge cones, dumpsters and police drones, grab dropped loot, and run until you're busted.

Everything is built in code: no prefabs, art or scene wiring needed.

## Run it
1. In Unity Hub create a new **2D (Built-in)** project (2021 LTS or newer).
2. Copy this `Assets` folder's contents into the new project's `Assets` folder.
3. Unity creates `Assets/Scenes/Main.unity` automatically (or use **Runner > Set Up Project**). Press **Play**.
4. For a phone: **File > Build Settings**, switch to Android or iOS, **Build And Run**.

If the project uses the new Input System only, set **Project Settings > Player > Active Input Handling** to **Both**.

## Controls
- Tap (or click / Space): jump. Hold for a higher jump, quick tap for a short hop.
- Tap again in the air: double jump.
- Hitting an obstacle makes you stumble and the van closes in. Run clean and it slowly drops back; when it reaches you, you're busted (roughly three stumbles in quick succession).
- **SOUND ON / OFF** button at the top centre mutes everything; the choice is remembered.
- **PAUSE** button beside it during a run; tap it again or anywhere else to resume.
- Police drones: stay on the ground and run under them.

## Leaderboard
The five best runs on the device are saved with a name (up to 10 letters or digits, asked for when a run makes the board and remembered for next time) and shown on the busted screen (top three on the title screen). Score is metres run plus loot in rand.

## Power-ups
Glowing orbs floating at jump height, appearing after the first 100 m:
- **Pink, horseshoe magnet: Loot Magnet** pulls nearby loot to you for 8 seconds.
- **Blue, shield: Shield** absorbs your next stumble.
- **Yellow, "x2": Double Loot** makes every loot pickup worth R20 for 10 seconds.
- **Green, double chevron: Second Wind** sends the van all the way back.

## Tuning
- `Game.cs`: start speed, max speed, acceleration, loot value, how much lead a stumble costs and how fast it recovers.
- `Player.cs`: gravity and jump strength.
- `Sound.cs`: sound effects and the music loop, all synthesised in code.
- `Police.cs`: the chasing van.
- `World.cs`: obstacle patterns, spacing, and when harder patterns unlock.
