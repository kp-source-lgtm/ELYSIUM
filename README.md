# Game Design Document

## Table of Contents

- [Game Overview](#game-overview)
- [Story and Narrative](#story-and-narrative)
- [Gameplay and Mechanics](#gameplay-and-mechanics)
- [Level Design and World Design](#level-design-and-world-design)
- [Art and Audio](#art-and-audio-1)
- [User Interface](#user-interface)
- [Technology and Tools](#technology-and-tools)
- [Team Communication, Timelines and Task Assignment](#team-communication-timelines-and-task-assignment)
- [Possible Challenges](#possible-challenges)

## Game Overview

### Premise

The player character is a robot/cyborg/synthetic built to fight a long-forgotten war 150 years ago. The world around them has been reclaimed by nature and foliage covers a lot of the machinery and war machines that once roamed the area. However, ancient war machines now stir to life, awakened by a mysterious signal, ready to resume an ancient war for their long-dead masters and the player character is one of them.

<p align="center">
  <img src="Images/{2E855109-6858-4B6C-AD68-02E8864F75A6}.png" width="15%">
  <img src="Images/{B68E4A7A-90A1-4F89-8C7B-0E8A94B6106C}.png" width="45%">
  <p align="center"><em>Source: Pinterest, Wallpaperflare</em></p>
</p>

### Vision

The main idea behind the game is a fun, fast-paced, isometric hack’n’slash. We want to be clear that the game plays without mid run upgrades. We choose to forego this “roguelike” feature (e.g., Slay the Spire) and focus instead on making a satisfying combat experience. The player progresses through sub-areas that are cleared when they defeat all enemies, culminating in a final boss fight that allows them to proceed towards the next level. The game is not open-world. It is a linear game with a clear start and finish.

<p align="center">
  <img src="Images/{49D22AD1-A852-41FA-8DFF-767CA91BC249}.png" width="40%">
  <img src="Images/{8277286F-6345-4E7F-903E-71304C7339FE}.png" width="40%">
  <p align="center"><em>Games focused on the combat experience rather than upgrades. Source: Ultrakill, SUPERHOT</em></p>
</p>

<p align="center">
  <img src="Images/{699C5178-1641-454A-9038-36ABEF342E73}.png" width="40%">
  <img src="Images/{742E9DF4-F50C-4030-BE1F-CCAACA48D9D1}.png" width="40%">
  <p align="center"><em>Isometric view hack and slashes. Source: Hades, Furi</em></p>
</p>

The player controls should be simple and feel responsive. The player can parry, dash, slash, and shoot (once charged by a meter that goes up depending on how much damage the player has done). The game uniquely should feature a “hacking” mechanic ala Cyberpunk, where time slows down as you select a target to hack and stun for a few seconds.

### Audience

The target audience of the game are primarily casual players or hardcore speedrunners. The game should not be difficult, and easy to pick up and learn. Speed is key, and each level is timed by the system with a leaderboard system for an extra challenge by the most dedicated players.

### Art and Audio

The game will primarily be based on retro-games with low-poly models (PS1 era graphics). However, the shading and lighting system should look and feel modern, which would provide a unique contrast to the game that feeds into the plot (ancient war machines living in the present).

The audio should communicate the “heart” of the game. In this case the music will be some form of death metal, giving the player a feeling they are dancing with death.

<p align="center">
  <img src="Images/{99847CE6-621D-4D39-BA2E-2270C7FFC831}.png" width="60%">
  <p align="center"><em>Source: Signalis</em></p>
</p>

<p align="center">
  <img src="Images/{9A5D20A8-3FB6-49C3-9FC0-B6FE58C4B153}.png" width="60%">
  <p align="center"><em>Source: Megabonk</em></p>
</p>

## Story and Narrative

The world of the game, as mentioned before, takes place in the far future long after a cataclysmic global war that may or may not have eradicated humanity (it is left up to interpretation). The game is not particularly story heavy, but there will be background elements in the world that hint more at the story, like factory markings on the character itself. The only creatures populating this world should be animals, trees, and newly reactivated robots.

<p align="center">
  <img src="Images/{E3A95047-5010-483B-AC8C-E11C6F73A308}.png" width="60%">
  <p align="center"><em>Example of the general feel of the world. Should be overgrown with trees and shrubbery interspersed with ruins of megastructures. Sourced from Warframe.</em></p>
</p>

In the current scope, the player is the only “friendly” character, other robots and/or animals are primarily hostile towards the player and counts as enemies.

## Gameplay and Mechanics

### Player perspective

<p align="center">
  <img src="Images/{7D8D87F4-DD9A-4C1B-B5B9-7F9BC991A348}.png" width="40%">
  <p align="center"><em>The player perspective of our game, sourced from a self-made technical demo.</em></p>
</p>

- The player primarily plays the game in a top-down angular view, similar to Hades or Furi.

### Controls

- The controls are straight-forward
	- **WASD** for movement
	- **Space** for dash
	- **Q** for hacking
	- **Left click** to attack
	- **Right click** to parry
	- **E** to use your ranged weapon

### Mechanics

- The player has a maximum of 100 health and recovers a flat 20 health upon killing any enemy. The player fully recovers all health between stages.
- The levels are timed to enhance replayability, so that players can challenge themselves to beat each level faster and faster.
- The team wanted to keep gameplay and mechanics relatively simple. An element of rogue-like upgrade progression was considered but it is outside the current scope and deemed too complex for the vision of the game.
- The gameplay emphasizes speed above all and enemy TTK (time to kill) is relatively low taking at most 1-3 hits of the sword and one hit of the cannon depending on the enemy type.
- The attacks the player uses should be fast and responsive. Above all, it should look and feel impressive since the player is a highly-advanced machine made for war.

<p align="center">
  <img src="Images/Kill-Knight-2024.10.07-19.44.48.07.DVR_1.webp" width="60%">
  <p align="center"><em>Sourced from Kill Knight.</em></p>
</p>

#### Player attacks

- We have five main mechanics the player uses to interact with the world (primarily by defeating enemies).
- Slashing
	- A simple slash of their sword that deals 35 damage. Two slashes should be enough to destroy a normal enemy.

<p align="center">
  <img src="Images/{7125280C-FFC5-46CC-9D97-E4F48A2BBD20}.png" width="40%">
  <p align="center"><em>Zagreus performing a basic slash attack. Sourced from Hades.</em></p>
</p>

- Parrying
	- A simple parrying mechanic. The player presses a dedicated parry key and holds their sword up to deflect all projectiles or melee attacks. The parry holds for a short parry window (1 second). If the player successfully parries an attack, they can immediately parry another. If they are not, the parry goes on cooldown for 3 seconds.

<p align="center">
  <img src="Images/{38D73FA8-F815-4CA5-8EF3-98F1E09525A2}.png" width="40%">
  <img src="Images/{84979790-5435-41CD-A7E2-20F4D3083EA0}.png" width="40%">
  <p align="center"><em>The player character parrying a nuke, sourced from a game called V.A. Proxy.</em></p>
</p>

- Cannon mode
	- Dealing damage fills up a meter that is used to unlock a one-use , devastating ranged weapon.
	- This weapon is a punch-through laser beam that destroys all normal enemies in one shot.
	- Should be visually impressive to highlight the destructive nature of the weapon.
	- When the player uses the cannon, they are held still as they charge their laser beam, however, they can still dash to position themselves.

<p align="center">
  <img src="Images/{4390F6DC-D2FD-4E94-A185-3257F3E1469A}.png" width="40%">
  <img src="Images/{CB02B270-F3A2-4028-99E3-60A750E524EE}.png" width="20%">
  <p align="center"><em>A generic image of an impressive sci-fi laser cannon from Google Images. Source unknown.</em></p>
</p>

- Hacking
	- The player can also “hack” enemies, by pressing a dedicated hack button. The hack button puts the entire game in slow motion as the player switches between their hack target. Once selected, the player hacks the target which stuns them for three seconds.
	- Once a target is hacked, the ability goes on cooldown for 3 seconds.

<p align="center">
  <img src="Images/{3D1CFC5A-F5D9-4F2B-B1C6-E7CA40B734E8}.png" width="60%">
  <p align="center"><em>A hacking mechanic similar to what we will implement. However, there will be no options to select a specific hack, there will only be one hack. Sourced from Cyberpunk 2077.</em></p>
</p>

- Dashing
	- A simple dash on a very low cooldown meant both as a movement tool and a dodging tool.
	- When the player is in a dash, they are invulnerable.
	- In addition, the player can also slash while dashing.

<p align="center">
  <img src="Images/{486DC3B1-BADC-497A-8575-42981338C5D2}.png" width="40%">
  <p align="center"><em>The player character performs a dash. Sourced from our team demo.</em></p>
</p>

#### Enemies

- Enemy design is basic and consists primarily of 3 enemy types.
- Melee
	- A simple enemy that charges down the player and inflicts a flurry of melee attacks.

<p align="center">
  <img src="Images/{E97EBE0B-0AC7-4A0B-AA37-8DEC25B57A5C}.png" width="40%">
  <p align="center"><em>A melee enemy approaches the player with malicious intent. Source: The Forever Winter.</em></p>
</p>

- Ranged
	- An enemy that fires projectiles at the player. 0.5 seconds before the enemy fires their weapon, a red glare should be indicated on the enemy, giving the player visual indication of when exactly to parry.

<p align="center">
  <img src="Images/{8D4A6D33-B3AD-42F3-9797-628CA47A661F}.png" width="40%">
  <p align="center"><em>A ranged enemy type firing its projectile, sourced from our self-made team demo.</em></p>
</p>

- Crowd control
	- A specialized enemy that inflicts a channeled AOE on a designated area which stuns the player if they are in the area. This will be extremely debilitating due to the fast-paced nature of the game.

<p align="center">
  <img src="Images/{48E102D0-60C9-4DF2-91BB-AA34546E369C}.png" width="40%">
  <p align="center"><em>A FFXIV enemy channelling an AOE attack that is clearly marked by a yellow circle.</em></p>
</p>

## Level Design and World Design

- The game is fully 3D. The camera is locked onto the player, and the perspective does not change, always facing North.
- The player is centred on the screen. When the player moves, the camera follows, scrolling across the level.
- The levels of this game are linear, consisting of several sub-areas and a boss area.
- On each level, the player progresses through a series of sub-areas, with enemies spawning from the sides of the room. These enemies range from plants and animals to robots, and have been cybernetically augmented as a result of the nearby factory.
- The player is surrounded by a thick barrier of trees that blocks their path to the goal. Areas beyond the player's vision are also blocked by trees. Once all enemies in a sub-area are defeated, the trees part to guide the player into the next sub-area.
- As the player progresses through the areas, the surrounding environment becomes more and more affected by the factory. This is reflected in the enemies too, who gradually become more machine-like and less organic, and thus more susceptible to the hacking mechanic.
- The player has enough health to survive at least three enemy hits. When the player dies, they get reset to the start of the sub-area with full health and resources. Enemies are also reset.

### Levels

- The first sub-area, which features a lush green forest. Some enemies have electronic parts, but they still behave organically. There are some rock piles, which can block player movement, or be used as cover to avoid enemy projectiles.

<p align="center">
  <img src="Images/{3606FA0C-E1E4-4834-86A1-E0351438DF97}.png" width="60%">
  <p align="center"><em>Concept art of the first sub-area.</em></p>
</p>

- A later sub-area. Most trees are dying, some are taken over by mechanical parts, and the forest itself is less dense. More enemies flood through the cracks. These enemies move erratically, and are more unpredictable than the earlier enemies. Scrap piles litter the ground, impeding movement and blocking projectiles.

<p align="center">
  <img src="Images/{7549B38F-D521-4ADD-8170-0646E5C952EB}.png" width="60%">
  <p align="center"><em>Concept art of the second sub-area.</em></p>
</p>

- This image shows all planned sub-areas for the first level.

<p align="center">
  <img src="Images/{FD55B58B-84F3-44AC-84C9-650336F5E9A3}.png" width="60%">
  <p align="center"><em>All planned sub-areas of Level 1.</em></p>
</p>

- The player starts in a square clearing in the forest and learns the basics of the gameplay there. This first sub-area is intended to be the tutorial, hence the simple enemy movement and small number of possible enemy spawn locations.
- After clearing the first sub-area, the player moves on to a long corridor sub-area that showcases the forest's gradual change between being lush and being overrun by the factory.
- The final area of Level 1 is a boss fight, located in a large room. Defeating this boss allows the player to progress to the next level.

## Art and Audio

### Art and World Design

<p align="center">
  <img src="Images/{4AE4E851-D659-4F7D-9007-8B9D04F1ABD5}.png" width="40%">
  <img src="Images/{13B71455-8E8C-4FA9-8E20-6315A3257147}.png" width="40%">
  <p align="center"><em>An example of what the general environment should look like. Source: https://blenderartists.org/t/low-poly-deer/669490</em></p>
</p>

- The game should primarily feature low-poly models with modern shaders and lighting. The robotic enemies and the player character should be low in definition. The grass, foliage, and animals are of relatively higher definition (but not quite hi-res). This provides an interesting contrast in the game world and fits in with the theme of ancient machines of war now finding themselves in a relatively peaceful present.


<p align="center">
  <img src="Images/{B27740C9-1045-4E5B-A417-2070F33A1227}.png" width="50%">
  <p align="center"><em>General feel of the first level. Source: Warframe</em></p>
</p>

<p align="center">
  <img src="Images/{FEEBC81F-9664-4501-876B-91AE47969EEC}.png" width="50%">
  <p align="center"><em>Fields of Verdun, modern day, real life Source: https://www.reddit.com/r/pics/comments/8exg8r/what_the_verdun_battlefield_looks_like_now/</em></p>
</p>

- As mentioned before, the game primarily takes place on a dilapidated, nature-reclaimed Earth after a particularly devastating war.
- The Earth should hide its scars via greenery and foliage.

<p align="center">
  <img src="Images/{D24E17DB-1429-4BAC-9AC4-DD4B93B1DF49}.png" width="50%">
  <p align="center"><em></em></p>
</p>

- The first level should show a contrast between the lush greenery and the broken Earth as the player approaches the factory entrance. Similar to the No Man’s Land of World War 1. A reminder that war comes again.

<p align="center">
  <img src="Images/{D190FDAB-19EE-41F7-95BE-2E65A8448E72}.png" width="60%">
  <p align="center"><em>General feel of the lower factory levels. Source: Peripeteia</em></p>
</p>

- As the player progresses throughout the game they proceed inside the giant, monstrous factory that is trying to consume the world around them.
- Most of the Factory levels should have the general feel of an oppressive, brutalist, world, but also have an element of being dilapidated, worn, and disused after over a century of inactivity.

<p align="center">
  <img src="Images/{69FF7843-4A70-4534-A020-57D7933A49DD}.png" width="50%">
  <p align="center"><em>An example of the sleek, hi-tech nature of the upper floors. Source: Ruiner</em></p>
</p>

- However, as the player progresses higher in the tower, the world design becomes more sleek, modern, and well-maintained, far removed from the ravages of time and nature, akin to a time capsule.

#### Enemies

<p align="center">
  <img src="Images/{25C5F1E6-6C92-4A5D-8221-969055E7F19F}.png" width="30%">
  <img src="Images/{33C9ED67-F48C-45DB-AAC8-141D461CEDDA}.png" width="50%">
  <p align="center"><em>A mechanized enemy. Source: The Forever Winter</em></p>
</p>

- Enemy types are primarily robotic or biomechanical.
- Enemies not made out of living matter should display a rugged robustness of a machine built to take a lot of damage. A good rule of thumb is that robotic enemies should look like a tractor.

<p align="center">
  <img src="Images/golem1.png" width="26.8%">
  <img src="Images/golem2.png" width="22%">
  <p align="center"><em>Self-made Blender model of a robotic enemy</em></p>
</p>

- Biomechanical enemies are also present in the game as the factory converts the jungle around them into weapons of war. Taking a form of a bizarre fusion of matter and bio-machinery.

<p align="center">
  <img src="Images/mushroom1.png" width="25%">
  <img src="Images/mushroom2.png" width="25.7%">
  <p align="center"><em>Self-made Blender model of a mushroom-like biomechanical enemy</em></p>
</p>

<p align="center">
  <img src="Images/plant.png" width="24%">
  <p align="center"><em>Concept art of the final boss of Level 1</em></p>
</p>

#### Player Character

<p align="center">
  <img src="Images/{3A5948A7-DBC1-4D8C-A0B0-317FB9D2C552}.png" width="60%">
  <p align="center"><em>A representation of what the player character could look like according to the art-style chosen. Source: Signalis</em></p>
</p>

<p align="center">
  <img src="Images/main1.png" width="20%">
  <img src="Images/main2.png" width="23%">
  <p align="center"><em>An early prototype of the player character. Source: Self-made Blender model</em></p>
</p>

- The player character itself is a primarily humanoid character, taking on a human-based shape. The character should be distinctly synthetic/robotic, possessing robotic limbs with an overall human silhouette and face.

<p align="center">
  <img src="Images/{50938573-53F8-4002-82E9-44F58483F6E7}.png" width="45%">
  <img src="Images/{76907BFA-48BC-4616-BD52-9052AF18ED0D}.png" width="18%">
  <p align="center"><em>Source: Cyberpunk 2077</em></p>
</p>

- The player should have their main weapon present on them at all times, holstered on their back in a sheath. This takes on the form of a hi-tech glowing, bright red katana.
- Their laser cannon, a secondary armament, is hidden on the body and only comes out when used.

### Sound Design

- The general sound design should reflect the fast-paced nature of the gameplay. Sounds are crisp, high definition, satisfying, and highly reactive to player input and gameplay.
	- For example, a successful parry should be accompanied with a satisfying “ping” of the sword as it deflects the attack.
	- The laser cannon should sound impressive, loud, and devastating.
	- Dashes should reflect swiftness and agility, et cetera.
- Every player and enemy action should come accompanied with sound.
- Especially important are the enemy sound cues that play just before an enemy launches their attack, giving the player time to dodge or parry.
- In sections without combat, the environment should exude an aura of calm as a contrast between the frantic nature of combat and peaceful exploration. Sections like this (as few and far between as they may be) may include the main menu, areas in-between levels, et cetera.
	- The only noises present here should be the low hum of machinery or foliage gently swaying in the wind depending on the area of the world they’re in.

#### Soundtrack

- The soundtrack is a core part of the gameplay experience and our team wanted the music to interweave with the story and narrative. We want the player to feel as if they are "dancing with death”, and as such we lean in to music that is almost “nerve rattling” - dark, aggressive, metal. This music is built for high intensity combat that our game revolves around, rather than just ambient exploration music (e.g., Genshin Impact, Stardew Valley).

<p align="center">
  <img src="Images/{3D5D07AA-067F-4680-BAE1-6BB8A55A41B6}.png" width="30%">
  <img src="Images/{8090C0FD-A804-4942-8D4D-73FF8F604735}.png" width="30%">
  <p align="center"><em>Source: Kill Knight, Pinterest</em></p>
</p>

## User Interface

- We wanted to keep the UI consistent with the game’s aesthetic. Following the low poly theme, we aimed to keep the UI clean and minimalistic. We also wanted the UI to look slightly “rough around the edges” to complement the raw, post apocalyptic feel.

### Start Screen

- The start and transition screens are therefore drawn as flat fills or single-weight vector outlines with no gradients or textures, and typography is limited to one condensed display face for headers and one monospace face for readouts. The goal of the start screen is to provide a contextual narrative to immerse the player in the gameplay.

<p align="center">
  <img src="Images/{13A2B3D1-EC4A-4171-B900-B0ECDBD932D1}.png" width="60%">
  <p align="center"><em>Sample cutscene used at the start of the game, sourced from Ultrakill.</em></p>
</p>

### Menu Screens

- We aim to have one simple menu for the game which follows the same aesthetic as the start screen. This menu will consist of the typical functional components including general, controls, graphics, audio, and saves. The image below serves as reference, but our game will have less extensive menu components and only include what is essential.

<p align="center">
  <img src="Images/{57969CD6-1D04-4B38-8C77-8383CC0B35EE}.png" width="60%">
  <p align="center"><em>Sample menu, sourced from Ultrakill.</em></p>
</p>

### Gameplay Screen

- Enemy health and incoming attack telegraphs are drawn in world space using the same flat vector language, keeping the two interface layers visually unified.

<p align="center">
  <img src="Images/{C9E77A9C-37EE-4502-9568-6ECDD560E908}.png" width="60%">
  <p align="center"><em>Sample gameplay overlay, sourced from Ultrakill.</em></p>
</p>

- We aim to give the player a simple UI providing the essential information needed to play the game. Translating this specifically to our game is a simple health and super bar at the top left of the screen.

<p align="center">
  <img src="Images/{D7E30B5D-8B49-47F1-A564-CF675D6C8CF4}.png" width="60%">
  <p align="center"><em>Mock up of gameplay UI</em></p>
</p>

## Technology and Tools

- Unity for gameplay design and level design
- WebGL as a graphics engine
- Github for project management
- Blender for model design

## Team Communication, Timelines and Task Assignment

### Team Communication

- Team communication will take place through online and in person channels. In terms of online channels, we will mainly use a discord server to call and provide updates. In terms of in person channels, we will use our post tutorial time to provide updates and discuss topics that are easier done in person.
- During each meeting, one person will be selected to take notes on Google Docs and to upload the notes to the Discord. We share in this responsibility and a different person is selected for each meeting.

<p align="center">
  <img src="Images/{81B0221D-DD26-4B68-966B-269F5774CB78}.png" width="60%">
  <p align="center"><em>Discord used for communication and organisation.</em></p>
</p>

### Timelines

| Phase     | Week | Milestone / Tasks                      | Lead         |
| --------- | ---- | -------------------------------------- | ------------ |
| Sept 6    | 6    | Finish GDD                             | All          |
| Sept 6-13 | 7    | Core prototype, playable movement loop | Felix, Jack  |
| Sept 6-13 | 7    | First playable level                   | Kayson, Aadi |
| Sept 6-13 | 7    | Shaders (one each)                     | All          |
| Sept 13   | 7    | Finish working prototype               | All          |
| Sept 14   | 8    | Prepare for oral assessment            | All          |

## Possible Challenges

| Challenge                 | Description                                                                                                                            | Solution                                                                                                        |
| ------------------------- | -------------------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------- |
| Enemy AI                  | "Fighting war machines" implies varied, reactive enemies, which can be hard to get feeling fair.                                       | Begin with simple state-machine behaviours (idle → detect → attack) and layer complexity only if time allows.   |
| WebGL constraints         | WebGL builds can expose performance issues and break features that work in the editor.                                                 | Test WebGL builds throughout development, not just at the end. Keep asset poly-counts and texture sizes modest. |
| Multiple levels           | Compared to most games which have a single area, our game utilises a level system which may take more time to implement than intended. | Agree on the level system beforehand; do an early test import to catch issues.                                  |
| Merge conflicts on scenes | Unity scene/prefab files conflict badly when multiple people edit them.                                                                | Use branches, split work into separate prefabs/scenes, and communicate before touching shared scenes.           |
