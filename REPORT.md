# Project 2 Report

Read the [project 2
specification](https://github.com/feit-comp30019/project-2-specification) for
details on what needs to be covered here. You may modify this template as you
see fit, but please keep the same general structure and headings.

Remember that you should maintain the Game Design Document (GDD) in the
`README.md` file (as discussed in the specification). We've provided a
placeholder for it [here](README.md).

## Table of Contents

- [Evaluation Plan](#evaluation-plan)
- [Evaluation Report](#evaluation-report)
- [Shaders and Special Effects](#shaders-and-special-effects)
- [Summary of Contributions](#summary-of-contributions)
- [References and External Resources](#references-and-external-resources)

## Evaluation Plan

Our evaluation plan consists of four evaluation techniques, each with a different focus. The plan is split into two sections. First, information that pertains to all evaluation techniques will be covered, such as participant recruitment. Second, each evaluation technique will be explained individually in its entirety.

---

### Participants

We will recruit participants by casting a wide net and asking as many people as possible to try our game. These participants will be split evenly across each evaluation method.

Each participant will be sorted into three categories according to their weekly hours spent playing video games:

- A casual player: Less than 6 hours per week playing games
  - An individual that plays video games infrequently or not at all
- An average player: 6 to 10 hours per week playing games
  - An individual that plays games frequently
- A seasoned player: More than 10 hours per week playing games
  - An individual that plays video games frequently and often

This will allow us to gauge the difficulty/user experience of our game across a wide cohort.

Our preferred target audience is a casual player or a seasoned player. We will incorporate their feedback to enhance user experience across all cohorts.

---

### Overview of Evaluation Techniques

- [Evaluation Technique 1: Querying - Questionaire](#evaluation-technique-1-querying---questionaire)
  - Focus: Music
  - Key Question: Is the music immersive?
- [Evaluation Technique 2: Querying - Interview](#evaluation-technique-2-querying---interview)
  - Focus: Difficulty
  - Key Question: Is the difficulty acceptable?
- [Evaluation Technique 3: Observational - Think Aloud](#evaluation-technique-3-observational---think-aloud)
  - Focus: Experience
  - Key Question: Is the game fun?
- [Evaluation Technique 4: Observational - Cooperative Evaluation](#evaluation-technique-4-observational---cooperative-evaluation)
  - Focus: Controls
  - Key Question: Are the controls intuitive?

### Evaluation Technique 1: Querying - Questionaire

<i><sup>Is the music immersive?</sup></i>

Music is an important part of the game, so we want feedback on it. Music is hard to comment on while playing and most players will not notice it unless asked to. Therefore, a querying technique is the most suitable. A short written questionnaire at the end is quick to fill out, asks every participant the exact same questions, and gives numbers we can compare across groups.

Participants will be asked to focus on the music while playing, and fill out a Google Form at the end of the session (about 5 minutes).

#### Data Collection - Form

<i>Each question is answered on a scale: 1 = Strongly Disagree, 5 = Strongly Agree</i>

- Music
  1. The music matched the pace and intensity of the combat.
  2. The music made me feel more engaged in the fight.
  3. The music fit the setting of the game (an overgrown, post-war world of machines).
  4. The music became repetitive or annoying over time. (reverse-scored)
- Sound effects
  1. The sound effects made attacks and parries feel satisfying.
  2. I could tell from sound alone when I hit an enemy or got hit.
  3. The music and sound effects were well balanced (neither drowned the other out).
- Overall immersion
  1. I felt absorbed in the game while playing.
  2. The audio made me feel like I was "dancing with death".

#### Data Analysis

The responses will be exported from Google Forms and moved to Excel. We will then calculate the average for each statement. If the score is 4 or above, there is no change needed. If it is between 3 and 4, then we need to make small tweaks. If it is below 3, then we need to do some larger changes such as a different soundtrack or reworked sound effects.

### Evaluation Technique 2: Querying - Interview

<i><sup>Is the difficulty acceptable?</sup></i>

According to our GDD, the game should be easy enough for casual players to pick up while still being challenging for more experienced gamers. Naturally, it's hard for a player to answer if a game is difficult during the game, since they are focused on surviving. It's also too limiting to use a questionnaire, as it would miss some nuance about a player's experience with difficulty. Therefore, we will use an interview process so that the player can accurately explain their perception of difficulty in the way they like.

Participants will answer the interview questions after playing (around 6 minutes). The answers are summarised by the interviewer and audio-recorded.

#### Data Collection - Interview Questions

- Closed questions (to compare)
  1. On a scale of 1 to 5, how difficult was the game? (1 = far too easy, 3 = about right, 5 = far too hard)
  2. Did any part feel unfair? (Yes / No)
  3. Would you replay the level to beat your time? (Yes / Maybe / No)
- Open questions
  1. Which part of the game was hardest, and why?
  2. (While watching a clip of a death) What was going through your mind here?
  3. Did you feel you were getting better as you played? What changed?
  4. What would make you want to play again?
  5. If you could change one thing about the difficulty, what would it be?

#### Data analysis

- Difficulty rating: We calculate the average for each group. Target: Casual players average between 2.5 and 3.5. Above 3.5 means the game is too hard for our main audience, and below 2.5 means it's too easy.
- Replay intent: the share of seasoned players answering "Yes". Target: at least half.
- Open answers: grouped into themes (for example "boss too long" or "didn't see the attack coming"). A theme mentioned by 3 or more participants goes on the "to be changed" list.
- Observed deaths (counted by the interviewer during the session) are compared with the answers. If a sub-area has many deaths but players call it "fair", we keep it. If it has many deaths and players call it "unfair", we change it.

<b>Sample data:</b>


| Participant       | Rating | Unfair? | Replay? | Deaths                 | Key themes                                   |
| ----------------- | ------ | ------- | ------- | ---------------------- | -------------------------------------------- |
| Casual Player 1   | 3      | No      | Maybe   | Area 1: 0<br>Area 2: 3 | The ranged enemies' bullet was hard to dodge |
| Seasoned Player 1 | 2      | No      | Yes     | Area 1: 0<br>Area 2: 1 | Too easy until area 2                        |
| Casual Player 2   | 5      | Yes     | No      | Area 1: 2<br>Area 2: 7 | "I didn't know the bullet was coming"        |


<b>Sample analysis:</b> Casual average is 4.0 (above target). Both casual players brought up the ranged enemies' bullet, and one called it unfair. In this case, we should try a clearer audio and visual warning before the bullet fires.

### Evaluation Technique 3: Observational - Think Aloud

<i><sup>Is the game fun?</sup></i>

A player's experience with the game is what decides whether the game is fun, so naturally, it’s important to test. Fun happens in the moment and it’s hard to retrospectively give feedback on what is good. For example, players may subconsciously think “that dash was great” or “I feel immersed”, and it’s easier to get that data in the moment rather than afterwards. There’s also no real need to interrupt or probe the player if they are giving their raw train of thought, therefore “Think Aloud” was a natural fit for measuring this metric, allowing us to gauge a player's thoughts and reactions to the game as they happen.

Participants will be asked to:

1. Clear sub-area 2.
2. Defeat the final wave of enemies.
3. Replay the level and try to beat previous time.

#### Data Collection - Observer Notes

- Positive and negative comments, and where they happened: Observer notes, checked against the recorded audio.
- Visible reactions (laughing, leaning in, sighing, losing focus): Observer notes.
- Which mechanics the player uses and enjoys (slash, dash, parry, hack, ranged): Observer notes and recording.
- Completion time: Timer.
- Whether they keep playing after the tasks are done: Observer note (yes/no).

#### Data Analysis

Each comment is coded as positive, negative, or other, and tagged with a game element (combat, hacking, movement, level, boss). For each element, we count positive and negative comments across all participants, split by group. Any game element with more than 3 negative comments will be reviewed. We also track how many keep playing even after the task is done. Additionally, we use the comments themselves to determine the direction to take for any adjustments.

<b>Sample data:</b>


| Participant       | Time Taken | Positive comments                                                                          | Negative comments                                                                    | Other comments                           | Kept playing? | Observations                                                                                                                                                                                           |
| ----------------- | ---------- | ------------------------------------------------------------------------------------------ | ------------------------------------------------------------------------------------ | ---------------------------------------- | ------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| Casual Player 1   | 401s       | "Dashing through enemies feels so good" (combat)<br>"These aftereffects are cool" (combat) | "Long walk to the next area" (level)                                                 | None                                     | Yes           | Player enjoyed dashing towards enemies to use basic attack on them.<br>Player only used basic attack, without using super or parry.<br>Died often at first but became much better at the game in time. |
| Seasoned Player 1 | 233s       | "Wow, parrying that laser is satisfying" (combat)                                          | "Every enemy fights the same way" (combat)<br>"These enemies die so easily" (combat) | "I think I can do better on another run" | Yes           | Player progressed to second area smoothly when fog faded away.<br>Player laughed when they parried two attacks at once.                                                                                |
| Casual Player 2   | 937s       | "Slow-mo hack is cool" (hacking)                                                           | "Not sure where to go after clearing the room" (level)                               | None                                     | No            | Player struggled to complete the first area.                                                                                                                                                           |


<b>Sample analysis:</b> 2 of 3 participants were negative about the level, both about getting between areas. We should look into shortening the walk between areas and make the path forward clearer when the trees part. Only the seasoned player commented on combat difficulty, but the casual players still had fun, so we can look into ways to better cater to the experienced audience while maintaining what made the game fun for casual players.

### Evaluation Technique 4: Observational - Cooperative Evaluation

<i><sup>Are the controls intuitive?</sup></i>

Our game has a lot of inputs and many different mechanics. We chose standard controls (WASD, left click, right click, space, shift, Q), but we wanted to see if these controls would be intuitive when combined together. The reason we chose a cooperative technique is because a user that cannot fully utilise the controls will struggle to progress and will not experience the game in the intended way. Therefore, it is ideal if the player can ask the observer questions. The risk here is over-helping, so we want to ensure the observer gives adequate time for the player to figure out the controls first, and not handhold.

In area 1, with no instructions given beforehand, participants will be asked to:

- Move around the area.
- Defeat an enemy with a melee attack.
- Dash through an enemy attack.
- Parry an incoming attack.
- Hack an enemy.
- Fire the ranged weapon.
- Proceed to area 2.

#### Data Collection - Observer Notes

- Whether each task was done without help: Observer notes (Yes / With help / Not done).
- Time until each control is first used: Timestamps from the recording.
- Wrong inputs: Observer notes.
- What help was given and why: Observer notes.
- Frequency of each control use after area 1: Observer notes.
- Participant's comments on the controls: Observer notes and audio.

#### Data analysis

For each control, we will calculate the unaided success rate, which is the share of participants who used it with no help, and the median time until first use. Our target is for each control to be used without help by at least 70% of participants. Any control below 70% gets a fix, such as an on-screen prompt, a tutorial hint, a rebind, or clearer visual or audio feedback.

Additionally, we will look at the frequency of each control use after area 1 to gauge whether participants found the controls easy to remember in the midst of combat, as well as whether they felt encouraged to use all the tools at their disposal.

<b>Sample analysis:</b>


| Move                | Unaided use | First use (median) | Common issues                                                                      | Possible changes                           |
| ------------------- | ----------- | ------------------ | ---------------------------------------------------------------------------------- | ------------------------------------------ |
| WASD                | 10/10       | 2s                 | None                                                                               | None                                       |
| Attack (Left click) | 10/10       | 5s                 | None                                                                               | None                                       |
| Parry (Right click) | 6/10        | 45s                | Unsure when to parry<br>"I keep parrying too early"<br>"How did I not parry that?" | More feedback on enemy attacks<br>Tutorial |
| Dash (Space)        | 8/10        | 40s                | Didn't notice they were invulnerable while dashing                                 | Parry effect while dashing<br>Tutorial     |
| Hack (Q)            | 4/10        | 89s                | Didn't know the ability existed                                                    | UI prompt<br>Tutorial                      |
| Laser (LShift)      | 5/10        | 110s               | Didn't understand the charge meter                                                 | Clearer visuals                            |


- Since hack, parry, and laser miss the 7/10 target, we need to make them clearer. This could be done through a tutorial or clearer visuals.
- Participants that did figure out how to hack, parry, and use the laser, were adept at using them beyond area 1. We don't need to make any changes to the attacks or controls themselves.

---

### Responsibilities

To make sure the evaluation runs smoothly, each team member will have specific responsibilities. Everyone will also take part in collecting feedback and deciding what changes should be made to the game.

#### Individual Responsibilities

- Kayson and Felix
  1. Evaluation and Data Collection
  2. Create the Google Form with questions about the gameplay experience.
  3. Conduct playtesting sessions and observe how participants play the game.
  4. Record observations about controls, difficulty, combat, and progression.
- Aadi
  1. Participant Recruitment and Data Analysis
  2. Recruit participants for both evaluation techniques.
  3. Organise the feedback and observations using Excel.
  4. Analyse the results to identify common problems and areas for improvement.
- Jack
  1. Feedback Review and Game Improvements
  2. Review the feedback and observations collected during playtesting.
  3. Identify bugs, gameplay issues, and areas that need improvement.
  4. Help implement changes based on the evaluation results.

#### Team Collaboration

All team members will help recruit participants and carry out the evaluation. We aim to have at least 5 participants for each technique, giving us a minimum of 20 participants in total.

Once testing is complete, we will go through the results together and decide which changes are worth making. Our main focus will be on fixing bugs, improving controls, balancing gameplay, and making the game feel more polished.

We will divide the remaining work fairly based on what needs to be improved and each member's responsibilities. We will also use GitHub issues and commits to track our progress and make sure everyone contributes to the evaluation and final improvements.

## Evaluation Report

### Evaluation Technique 1: Querying - Questionaire

6 participants were recruited for this technique, with 1 casual player, 2 average players, and 3 seasoned players. The results are summarised below:


| Question                                                                          | Mean | Median | Standard Deviation |
| --------------------------------------------------------------------------------- | ---- | ------ | ------------------ |
| The music matched the pace and intensity of the combat.                           | 4.5  | 5      | 0.84               |
| The music made me feel more engaged in the fight.                                 | 4.67 | 5      | 0.52               |
| The music fit the setting of the game (an overgrown, post-war world of machines). | 3.83 | 4      | 1.17               |
| The music became repetitive or annoying over time. (reverse-scored)               | 3.83 | 4.5    | 1.47               |
| The sound effects made attacks and parries feel satisfying.                       | 4.17 | 4.5    | 0.98               |
| I could tell from sound alone when I hit an enemy or got hit.                     | 3.17 | 3      | 1.17               |
| The music and sound effects were well balanced (neither drowned the other out).   | 3.33 | 3      | 0.52               |
| I felt absorbed in the game while playing.                                        | 4.5  | 4.5    | 0.55               |
| The audio made me feel like I was "dancing with death".                           | 4.33 | 4      | 0.52               |


The questions pertaining to music generally received high scores. While two questions received an average score below 4 ("music fit the setting" and "music became repetitive"), they still had a high median score, along with a high standard deviation, indicating a possibility that participants were divided in their opinion. As most participants rated the music highly, with only some disliking the music, we decided that changing the music was not necessary.

The main issues identified were related to the sound effects, with an average score of 3.17 for "sound effects for hits" and 3.33 for "balance between music and sound effects". Hence, we needed to make changes to the sound effects to increase their clarity. Combined with the data from Technique 3, we identified that the issue was caused by sound effects being too loud.

Using these results, we adjusted the balance of the music and sound effects, and added more audio and visual feedback for when the player or an enemy is hit.

### Evaluation Technique 2: Querying - Interview

6 participants were recruited for this technique, with 1 casual player, 2 average players, and 3 seasoned players. The results are summarised below: 

#### Closed questions


| Participant | Difficulty (1–5) | Felt unfair? | Replayed to beat it? |
| ----------- | ---------------- | ------------ | -------------------- |
| Casual 1    | 5                | Yes          | No                   |
| Average 1   | 4.5              | Yes          | Yes                  |
| Average 2   | 4                | Yes          | Yes                  |
| Seasoned 1  | 4                | Yes          | Yes                  |
| Seasoned 2  | 3                | Yes          | Yes                  |
| Seasoned 3  | 4                | Yes          | Yes                  |




&nbsp;


| Group            | Mean difficulty |
| ---------------- | --------------- |
| Casual (n = 1)   | 5.0             |
| Average (n = 2)  | 4.25            |
| Seasoned (n = 3) | 3.67            |
| **All (n = 6)**  | **4.08**        |


Difficulty: The casual participant rated the game 5, well above our 2.5–3.5 target band. This is our most important result, because casual players are a core part of our target audience. Average players also found the game hard (mean 4.25), and even seasoned players, who should find it challenging, came in slightly above the band (mean 3.67). Only one seasoned participant rated the difficulty as about right (3). Across all groups, the game was too difficult.

Unfairness: All 6 participants said at least one part of the game felt unfair. This shows that there was some core mechanics that had no counterplay, that players felt they had no answer to (see themes below).

Replayability: All 3 seasoned players and 2 average players kept replaying until they beat the level, which clears our target of at least half. The casual player did not replay, which may indicate the game's learning curve is too steep to the point of being demotivating for casual players.

#### Themes from open questions


| Theme                                 | Raised by | Description                                                                                                                                           |
| ------------------------------------- | --------- | ----------------------------------------------------------------------------------------------------------------------------------------------------- |
| Time-to-kill on the player is too low | 4 / 6     | Players were "instantly popped" with no chance to react or counter. Enemies dealt too much damage relative to the player's health.                    |
| AoE attack is too punishing           | 6 / 6     | Being caught by the controller enemy's AoE stunned the player, which nearly always led to death, with no way out once hit.                            |
| Parry timing is too difficult         | 3 / 6     | Players struggled to time the parry correctly.                                                                                                        |
| Laser is hard to fire                 | 3 / 6     | The charge-up before the laser fired made it hard to aim and time. It felt like a tool to master rather than a reward for kills (which it should be!) |


#### Analysis

Under our plan, a theme raised by 3 or more participants goes on the "to be changed" list, so all four themes qualify. The AoE attack was the only theme raised by every participant, which makes it the highest priority.

The interviews point to one main issue, a steep learning curve with little room for error. Seasoned and average players were willing to push through it, and the replay results show the game is rewarding once mastered. Casual players were overwhelmed before they could learn the mechanics, which goes against the GDD's goal of a game that is "easy to pick up and learn".

#### Changes made

- Laser fires almost instantly: The laser's charge time was reduced from 1.5s to 0.3s ([SuperLaser.cs](Assets/Scripts/Player/SuperLaser.cs)). The laser now feels like a reward for collecting charge from kills, rather than another weapon that has to be timed precisely.
- Clearer feedback when hit: A sound effect and stronger visual feedback were added for when the player takes damage ([DamageFeedback.cs](Assets/Scripts/Combat/DamageFeedback.cs), [Health.cs](Assets/Scripts/Combat/Health.cs)). Players now notice that they are being hit before their health is gone.
- Fewer enemies: The number of enemies was reduced across the game's scenes. This lowers the chance of being overwhelmed and gives players, especially casual players, more room to learn the mechanics.
- Reduce enemy damage so the player survives more hits.
- Shorten the AoE stun so the player has a chance to escape after being caught.
- Make parrying more forgiving, with a wider parry window.

### Evaluation Technique 3: Observational - Think Aloud

**Key:** 🟥 Combat · 🟦 Bug · 🟩 Art · 🟪 Movement · 🟨 Sound · 🟧 Gameplay flow (tutorial, camera, getting lost)

| Player | Positive Comments | Negative Comments | Observations | Other Comments | Time to Completion | Replayed/Would replay? |
|---|---|---|---|---|---|---|
| **Seasoned player 1** | 🟩 Thought the art design and level design was good | 🟦 Very laggy | 🟧 Got confused over where to go | No comments on anything else | Completed game in 5:03 | Played the game twice to beat time |
|  | 🟪 Likes dash movement | 🟨 Waterfall sound way too loud | 🟧 Got confused on tutorial, didn't finish it without prompting. |  | Completed the second time in 2:03 minutes |  |
|  | 🟥 Player enjoyed parrying, said is satisfying | 🟥 Said game was too hard. | 🟥 Got confused on hack slowdown |  |  |  |
|  | 🟩 Doesn't look like palworld, like artstyle | 🟥 Dodge cancel melee attacks, said its clunky | 🟪 Kept getting stuck on debris |  |  |  |
|  |  | 🟨 SFX too loud | 🟦 Fell out the map and complained about it |  |  |  |
|  |  | 🟩🟧 Tree and catwalk obscures enemies | 🟥🟧 Died multiple times on the parry tutorial. |  |  |  |
|  |  | 🟥 Said super should be instant |  |  |  |  |
|  |  | 🟧 Complained that they had to do the tutorial twice |  |  |  |  |
|  |  | 🟧 Said camera is not good, confusing, and would prefer third person |  |  |  |  |
|  |  | 🟦🟧 Got confused multiple times. Said game is buggy |  |  |  |  |
|  |  | 🟥 Said needs more plainly visible player and enemy damage indicators |  |  |  |  |
| **Seasoned player 2** | 🟩 Art style said similar to Nier, they like. | 🟨 Waterfall sound way too loud | 🟧 Got confused over the fixed camera scene and where to go in the waterfall scene | Game looks like Palword | Completed game in 3:46 | Player would play the game again |
|  | 🟥 Liked blocking the most | 🟨 Combat SFX too loud | 🟧 Player kept getting lost in forest area |  |  |  |
|  | 🟥 Player enjoyed parrying | 🟥 Player said game was too hard | 🟦🟧 Player went out of bounds and got lost |  |  |  |
|  | 🟥 Player enjoyed the combat generally | 🟥 Player said controls suck, needs more damage indicators | 🟧 Player kept getting lost in forest area and asked where the next area was |  |  |  |
|  |  | 🟩🟧 Said the tree should be see-through | 🟦 Player bugged out by using hack and super together |  |  |  |
|  |  | 🟥 Liked everything combat wise the least |  |  |  |  |
|  |  | 🟥 Player damage indicator is not present enough |  |  |  |  |
| **Average Player 3** | 🟩 Liked art direction of the three last scenes. | 🟧 Tutorial is not indepth enough/good enough | 🟦 Fell out the map often |  | Completed game in 6:04 | Would replay |
|  | 🟩 Player liked the art direction (of the tower scenes) | 🟨 SFX too loud | 🟥 Died often at the last level |  |  |  |
|  | 🟩 Player loved the main character design | 🟥 Said there was a parry latency so parrying feels bad | Player was relaxed and talking throughout the entire experience |  |  |  |
|  | 🟥 Liked the parry mechanic the most | 🟩 Did not like art direction of the forest scenes |  |  |  |  |
|  |  | 🟥 Said the super firing is not very good since it inhibits movement |  |  |  |  |
|  |  | 🟨 Said the game needed more SFX |  |  |  |  |
|  |  | 🟥 Said the game needed better indicators (dash cooldowns, hack cooldowns) |  |  |  |  |
|  |  | 🟧 Player disliked the tutorial the most |  |  |  |  |
| **Average Player 4** | 🟩 The art is the best part | 🟧 Got confused at the tutorial | 🟧 Forgot controls often | Player suggested a first-person view | Completed game in 6:42 | Would replay |
|  | 🟩 Likes the setting, enjoyed the forest area | 🟪🟧 Forgot how to dash midway, blamed it on tutorial | Player was laughing throughout the entire playthrough | Got stuck on the second level for 3 minutes |  |  |
|  | 🟪 Likes how the dashing feels | 🟨 Complained about going deaf to the SFX | 🟧 Player was often unable to proceed to the next area without prompting |  |  |  |
|  | 🟥 Combat feels "ok" | 🟥 Died often and complained about difficulty |  |  |  |  |
|  |  | 🟧 Got lost on the waterfall area and complained about the fixed camera |  |  |  |  |
|  |  | 🟧🟦 Got stuck at the tutorial and started blaming the devs when he fell off the map |  |  |  |  |
|  |  | 🟧 Disliked the tutorial the most, said its confusing |  |  |  |  |
|  |  | 🟥 Often complained about getting "one-shot" |  |  |  |  |
| **Casual Player 5** | 🟩 Likes the design of the enemies | 🟧 Hates the camera view | 🟧 Got lost at the tutorial and was unable to proceed without prompting | Fell off the map too and had to restart | Did not finish game | Would not replay |
|  | 🟩 Thinks the art style is good | Mentioned that the genre of game is not for them | Got frustrated and stopped playing at the last level | Participant did not want to finish the game due to the game being 'too loud' |  |  |
|  | 🟩 Thought the overall visual effects were cool and the best part of the game | 🟧 Got stuck at the tutorial | 🟥 Died very often at the second level |  |  |  |
|  | 🟩🟨 Liked the ambience | 🟥 Complained that the parry window is too small, wanted the glare to be right before the attack | Participant was frustrated easily |  |  |  |
|  |  | 🟥 Complained that the player died too fast | 🟥 Player got stuck in the slow motion hack mode often |  |  |  |
|  |  | 🟨 SFX too loud |  |  |  |  |
|  |  | 🟨 Did not like the music, said it didn't fit the game |  |  |  |  |
|  |  | 🟥 Mentioned that the game was too hard |  |  |  |  |
|  |  | 🟪 Did not appreciate obstacles and complained that they got stuck on debris often (and died) |  |  |  |  |
|  |  | 🟥 Did not like the parrying mechanic, compared it to devil may cry |  |  |  |  |

**Positive Elements**

According to the data, all five play testers hold art and level design as the best portion of the game, and all five consistently praised or at least considered the art and level design as ok or better than ok. Players consistently enjoyed the visual effects of the game. Some players (specifically the more seasoned ones), enjoyed the combat feel and parrying the most. At least one player mentioned the satisfaction of dashing, noting that it felt fluid. Which is good, since these gameplay elements are the core of our game.

**Negative Elements**

As for the negatives, there were a lot of varied opinions. However, we’ve identified some main components that require attention and changes from the team due to them being noted as subpar at least thrice by our play testers: combat, sound, and gameplay flow. It seems in all 5 cases, of all 3 skill levels, the combat was generally considered to be too hard, unfair, and unintuitive. A main point of contention in combat is the rather long windup of the super, the damage the enemies do, and the limited amount of feedback when you damage an enemy. In addition, the UI was noted to be not sufficient enough, and many players mentioned that they did not know when the parry or dash was off cooldown. The tutorial was a primary source of complaint by all play testers and may have been the source of the “unintuitiveness” of our game, with them considering the tutorial bland, not fit for purpose, and confusing. In addition, most of the players did not know how to proceed to the next area and had to be prompted. The camera was also a point of contention with most play testers, with some mentioning that the camera should either be more zoomed in, or adopt a different perspective entirely. SFX wise, our game needed urgent tuning of the volume or at least a slider to lower the volume, with all of our play testers noting the loudness of the game and mentioning that “they were going deaf”. There were also noted issues bug-wise, and we considered our players falling off the map to be an urgent issue, so it was marked to be fixed.

**Other Notes**

All but one of the play testers finished the game, with one replaying it to beat their previous time, and all but one reporting that they would play it again, indicating a high level of replayability for our game. We note that the one player who did not want to finish the game did not want to finish it due to the game being ‘too loud’.

**Changes**

From the data gained in this technique, we’ve identified a few key changes that could be made to make it more fair and easier regarding the three main issues the players raised. Relating to the combat and difficulty, we’ve added a player damage SFX and damage numbers for better damage feedback for better intuitiveness. We’ve also lowered the supercharge cooldown as well, along with adding a pause menu to allow the players to adjust the volume of the game to their leisure. We’ve also added indicators (specifically the floor lights that light up) to tell the player where to proceed to the next area. We’ve also changed the tutorial to be more in-depth and cohesive. We’ve also added additional invisible walls to make sure our players stay on the map. As for the camera, we’ve zoomed in on the player more.

### Evaluation Technique 4: Observational - Cooperative Evaluation

For this analysis, we recorded evaluation results for 5 participants: 1 casual, 2 average, 2 seasoned players. The table below presents the results of whether participants could successfully use each control without assistance:

Key: Y = Without help, H = With help, N = Not completed.

| Control | Seasoned 1 | Seasoned 2 | Average 1 | Average 2 | Casual 1 |
|---|---|---|---|---|---|
| WASD (Movement) | Y | Y | Y | Y | Y |
| Left Click (Attack) | Y | Y | Y | Y | Y |
| Right Click (Parry) | Y | Y | H | H | H |
| Space (Dash) | Y | Y | Y | H | H |
| Q (Hack) | Y | H | H | H | N |
| Left Shift (Laser) | Y | Y | H | H | N |
| Proceed to Area 2 | Y | H | H | H | H |

Results Summary:

| Control | Unaided Success | Median First Use | Common Issues |
|---|---|---|---|
| WASD | 5/5 (100%) | 3s | No significant issues |
| Attack | 5/5 (100%) | 8s | Some difficulty combining attacks with dodging |
| Parry | 2/5 (40%) | 48s | Unclear timing and attack indicators |
| Dash | 3/5 (60%) | 32s | Some participants forgot the control |
| Hack | 1/5 (20%) | 95s | Confusing slowdown mechanic |
| Laser | 2/5 (40%) | 112s | Unclear charge-up and activation |
| Area Progression | 1/5 (20%) | N/A | Players became lost and needed prompting |

Data Analysis:

According to our evaluation plan, we aimed for at least 70% of participants to successfully use each control without assistance. Only movement and basic attacking met this target, both achieving 100% unaided success.

The remaining mechanics performed considerably worse. Parrying achieved 40% unaided success, with participants struggling to identify the correct timing for incoming attacks.

Dashing performed slightly better at 60%. While players generally found the mechanic enjoyable, some forgot how to dash during combat.

Hacking had the lowest unaided success rate at 20%. Most participants required assistance to understand the slowdown mechanic, and some struggled to use it effectively during combat. The laser also performed poorly at 40%, primarily because players did not understand its charge-up behaviour and found it difficult to activate at the intended moment.

Another significant issue was area progression, with only 20% completing the navigation task without assistance. Participants frequently became confused about where to proceed after defeating enemies, particularly in the forest and waterfall areas. 

Overall, the results suggest that the basic controls were intuitive, but the more advanced mechanics were not introduced or communicated effectively. The primary issue identified was the lack of clear instructions, visual feedback, and reinforcement throughout gameplay.

Changes Made:

Based on these findings, we made several improvements to address the controls and gameplay issues.

Improved tutorial: Reworked the tutorial to provide clearer explanations of the controls and a more structured introduction to each mechanic.

Laser improvements: Reduced the laser charge time from 1.5 seconds to 0.3 seconds, allowing players to fire it more responsively during combat.

Combat feedback: Added damage numbers and player damage sound effects to provide clearer feedback during combat.

Navigation improvements: Added illuminated floor indicators to guide players towards the next area without requiring assistance.

Camera adjustments: Zoomed the camera closer to the player to improve visibility during combat and exploration.

Environmental fixes: Added invisible walls to prevent players from accidentally leaving the playable area.

## Shaders and Special Effects

### Shader Report

#### Shader 1: RollingCore

Link to shader source file: [Assets/Shaders/RollingCore.shader](Assets/Shaders/RollingCore.shader)

Related scripts: [SuperOrb.cs](Assets/Scripts/Player/SuperOrb.cs) (builds the mesh, moves the ball and drives the shader), [Supercharge.cs](Assets/Scripts/Player/Supercharge.cs) (fires the superorb)

<p align="center">
  <img src="Images/rollingCoreGameplay.gif" width="60%">
  <p align="center"><em>The rolling core assembling, rolling through the battlefield and bursting.</em></p>
</p>

##### What the shader is

The RollingCore shader draws the player's super attack. It is a ball that looks like an ancient war-machine core. It has dark, low-poly armour plates, with molten energy visible through the cracks between them. We designed it to match the rest of the game, which uses dark, flat-shaded low-poly shapes.

Previously in project 1, we implemented a basic laser for the super using Gaussian lighting logic. However, we found several issues that made us want to rework it. First, the laser's effect did not match the art style of the game. Second, the laser didn't feel satisfying to use. Hence the switch to the metallic rolling ball with an explosion at the end.

##### How the shader is used in the game

When the super is fully charged, pressing it spawns the rolling core in front of the player. The attack happens in four stages, and each stage is shown through the shader:

1. **Assemble (0.3s):** the plates start blown apart and fly inward to lock together, while the ball grows to full size. This reuses the burst effect played in reverse.
2. **Launch:** the camera shakes and the player recoils.
3. **Roll:** the ball rolls forward and kills every enemy it touches. On a kill, the shell flashes amber and the camera shakes.
4. **Burst:** when the ball hits a wall or reaches its maximum distance, it explodes and deals area damage, throwing its plates outward in the process.

The ball gives the super a clear visual identity that matches the yellow energy particles which charge it (see the [Particle System Report](#particle-system-report)). It also makes the player's most powerful attack the most visually striking moment in combat.

##### What the shader does

The shader draws the same mesh in multiple passes. I think just for the sake of understanding, it is also important to show what the ball looks like without the shader.

<p align="center">
  <img src="Images/rollingCoreNoShader.gif" width="60%">
  <p align="center"><em>The same super with Unity's Standard shader instead of RollingCore: a plain sphere with no plates, seams, core, assembly or burst.</em></p>
</p>

**The Core:** One might notice that the plates are not part of the core but rather sit on top of it. Therefore, the core is separate to the plates. The shader draws a sphere shrunk to \~86% (randomly chosen, this seemed to work well) of its size, so it sits inside the plates. Its colour comes from three sine waves (one per axis) multiplied together, which creates moving blobs of heat. Because the pattern uses object-space position, it rolls with the ball. Surfaces facing the camera are made hotter so the core looks like as a glowing sphere. The result is then snapped into three hard colour bands (dark orange, amber and white).

**The Shell:** draws the armour plates.

**Vertex stage:** each triangle is treated as a separate plate. It is shrunk toward its own centre, which opens the gaps that reveal the core, and it can be pushed outward along its normal. Each plate "breathes" (its gap opens and closes on a sine wave), and a per-plate random value puts the plates out of sync so the shell has a pulsing effect. For the final explosion, the `_Burst` uniform widens the gaps and throws the plates outward (creating the effect of the plates "flying out).

**Fragment stage:** the plates are lit with the same wrapped diffuse and ambient lighting as our enemy shader (`RetroLitEnemy`, written in project 1 by Jack), causing the ball to react to each level's lighting in the same way. An amber rim light is added at the silhouette. The glowing seams are found from barycentric coordinates (refer to appendix), where each pixel checks how close it is to the nearest edge of its triangle, and pixels near an edge are coloured amber. This means the seams need no texture and stay sharp at any size.

To fit the game's PS1-inspired style, the shader also uses three retro (making the game look retro) techniques. First, time advances in steps of 1/12 of a second, so the animation runs at a low frame rate (the same approach as `RetroLitEnemy`). Second, vertices snap to a grid in view space, giving it a jaggedly look (the same approach as `RetroLit`). Thirdly, when the ball disappears, pixels are removed in an ordered **Bayer dither** pattern (essentially a checkerboard-like pattern) instead of fading out smoothly, which according to our research is how older consoles faked transparency.

<p align="center">

  <img src="Images/rollingCoreOverShoulder.gif" width="60%">

  <p align="center"><em>Close-up of the rolling core's plates, seams and molten core.</em></p>

</p>

##### Setup

The shader works with a specially built mesh, which [SuperOrb.cs](Assets/Scripts/Player/SuperOrb.cs) generates at runtime (`BuildPlatedSphere`). It starts from an icosahedron and subdivides it, giving 80 triangles. Every triangle gets its own three vertices (allows for independent movement, otherwise would move together with the vertices).


| Data                                            | Stored in   | Used for                                                                          |
| ----------------------------------------------- | ----------- | --------------------------------------------------------------------------------- |
| Plate centre                                    | `TEXCOORD1` | The point each plate shrinks toward, and the seed for its random breathing timing |
| Barycentric corner, (1,0,0), (0,1,0) or (0,0,1) | `COLOR`     | Finding plate edges to draw the glowing seams                                     |


[SuperOrb.cs](Assets/Scripts/Player/SuperOrb.cs) does not draw anything itself. It drives the shader through these uniforms on its own copy of the material:


| Uniform          | What it controls                                  | How and when it is set                                                                              |
| ---------------- | ------------------------------------------------- | --------------------------------------------------------------------------------------------------- |
| `_Burst`         | 0 = plates locked together, 1 = fully blown apart | Goes from 1 to 0 while assembling, and from 0 to 1 during the final burst (eased)                   |
| `_Fade`          | 0 = fully visible, 1 = fully dithered away        | Goes from 0 to 1 during the burst                                                                   |
| `_HitFlash`      | How strongly the ball flashes amber               | Set to 1 when an enemy is killed, then fades back to 0                                              |
| `_BurstDistance` | How far the plates fly out                        | Raised from its material value before the final burst, so the explosion is bigger than the assembly |


The shader is configured through [Assets/Materials/Resources/RollingCore.mat](Assets/Materials/Resources/RollingCore.mat). `SuperOrb.cs` loads it. The material exposes the look of the effect so it can be tuned in the Inspector without changing code:

- **Shell:** plate colour, ambient strength, light wrap, seam colour and width, rim colour and power.
- **Plates:** base gap size, breathing amount and rate, burst distance.
- **Core:** core scale, the three HDR core colours, pattern scale and number of colour bands.
- **Retro:** animation steps per second and vertex snap grid size.

A reader may be interested to note that the boss applies the same shader to it! We found that this gave a very cool "prism effect". Notably, here, the gaps between the plates is set to a very low value.

<p align="center">

  <img src="Images/bossRollingCore.gif" width="60%">
</p>

##### External resources

- Our own `RetroLit` and `RetroLitEnemy` shaders, for the vertex snapping, stepped time and wrapped diffuse lighting.
- Unity Manual, [Vertex and fragment shader examples](https://docs.unity3d.com/Manual/SL-VertexFragmentShaderExamples.html), for the lighting and shadow caster passes.
- Catlike Coding, [Flat and Wireframe Shading](https://catlikecoding.com/unity/tutorials/advanced-rendering/flat-and-wireframe-shading/), for using barycentric coordinates to find triangle edges.


#### Shader 2: HackedEnemy

Link to shader source file: [HackedEnemy.shader](Assets/Shaders/HackedEnemy.shader)

Shared effect implementation: [HackEnergy.cginc](Assets/Shaders/HackEnergy.cginc). The same effect is integrated into [RetroLitEnemy.shader](Assets/Shaders/RetroLitEnemy.shader), which is also used by enemy materials in the project.

Related scripts: [HackableEnemy.cs](Assets/Scripts/Enemies/HackableEnemy.cs), [EnemyHackVisuals.cs](Assets/Scripts/Enemies/EnemyHackVisuals.cs), and [EnemyHackClock.cs](Assets/Scripts/Enemies/EnemyHackClock.cs).


<p align="center">
  <img src="Images/hack2.gif" width="70%">
</p>
<p align="center"><em>The hacking effect during combat</em></p>


##### What the shader is

The hacking effect was developed to feel satisfying to activate and easy to recognise during combat. The earlier version did not create enough visual change, so the effect was expanded with a brief activation flash, a moving cyan energy band, fine horizontal scan lines and a pulsing rim glow. Together, these make the enemy look electronically disrupted while keeping its shape readable.

The visual direction follows the game's contrast between ancient machines and natural surroundings. Cyan energy gives hacking a clear identity against the darker mechanical surfaces, while the original low-poly silhouette keeps the effect consistent with the rest of the game.

##### How the shader is used in the game

<p align="center">
  <img src="Images/hack1.gif" width="70%">
</p>
<p align="center"><em>The hacking effect in a brighter outdoor environment.</em></p>

Before activation, the enemy can display a cyan hover highlight and selection outline. When the hack starts, the selection indicators clear and the body flashes briefly. A bright band repeatedly travels upwards across the enemy while finer scan lines and rim pulses continue underneath it. When hacking ends, the shader returns to the enemy's ordinary appearance.

`HackableEnemy.cs` controls the gameplay state and sets `_HackAmount` through `EnemyHackVisuals.cs`. The shader provides visual feedback for that state; the script handles disabling and restoring enemy behaviour. The tutorial can hold an enemy in the hacked state using `StayHacked`, allowing the animation to continue until the tutorial releases it. The enemy spawn-stun behaviour also uses this visual state.

This provides two forms of feedback: the initial flash confirms activation, while the continuing scan shows that the enemy remains disabled.

##### What the shader does

<p align="center">
  <img src="Images/hackedgolem.gif" width="70%">
</p>
<p align="center"><em>Isolated Golem shader test showing the travelling scan and pulsing rim glow. Development preview rendered in Unity.</em></p>

**The surface:** the body starts with its normal textured lighting. During hacking, it blends towards a subdued, lit red surface tint and darkens slightly. Reducing texture detail gives the cyan energy more contrast without removing the shading that describes the enemy's shape. Existing hit-flash feedback is applied after the hacking effect so damage remains visible.

**The travelling scan:** the fragment shader normalises each pixel's vertical position using the enemy's height bounds. A repeating time value moves the scan centre from below the feet to above the head. Distance from that centre produces two masks: a narrow bright core and a wider, softer halo. The core receives an additional pale highlight, making the moving band stand out from the surrounding cyan.

The height interval covers all active compatible body renderers, so separate body parts share one scan instead of each restarting it. Height is measured along world vertical relative to each renderer's origin, which also accommodates imported meshes whose local up axis differs from Unity's world Y axis.

**The rim glow:** a view-dependent rim uses `(1 - saturate(dot(normal, view)))²`. The dot product compares the surface normal with the direction towards the camera. Pixels near the silhouette receive more cyan energy than surfaces facing the camera, emphasising the enemy's outline while leaving more surface detail visible in the centre.

**The fine scan lines:** a cosine pattern adds 32 horizontal scan cycles over the normalised height and scrolls them over time. These provide smaller-scale movement beneath the main travelling band. Screen-space derivatives (`fwidth`) soften the bright scan edge and fade fine lines when they become too small to resolve, reducing distant shimmer.

**The timing:** the activation flash decays exponentially as `2^(-12 × age)`. This produces a strong initial response that quickly settles. Afterwards, a repeating squared envelope produces short pulses in the rim and a restrained surface flash. The broad scan, fine lines and pulses run at different rates, creating layered movement without obscuring the model.

An earlier iteration used offset ghost copies of the mesh. Although these added movement, the overlapping silhouettes blurred the effect and made the enemy harder to read. Removing them produced a cleaner result, with the energy attached to one clear silhouette. The final energy effect is calculated in the body fragment shader, with no additional texture samples for the procedural patterns. Removing the ghost passes also avoids drawing those extra copies of the enemy.

The selection outline uses an expanded inverted hull: a separate pass expands the mesh along its normals and draws its back faces to create a border. This outline is hidden during hacking so the animated body effect communicates the active state.

Another issue during testing was that the effect appeared on some enemies but not others. The project uses two enemy shader families, so both now include the same `HackEnergy.cginc` implementation. This include file holds the shared effect calculations, meaning future changes only need to be made in one place. Their underlying lighting remains separate, while the scan, pulse and colour calculations stay consistent. The retro shader also suppresses its additional-light contribution during hacking to preserve the energy overlay's contrast.

##### Setup

Enemy body materials use either `Custom/HackedEnemy` or `LateBloomers/RetroLitEnemy`. Examples include [HackedEnemyMaterial.mat](Assets/Materials/HackedEnemyMaterial.mat) and [Golem_Mat_Retro.mat](Assets/Materials/Enemies/Golem_Mat_Retro.mat). The effect works on mesh and skinned-mesh renderers without requiring a specially generated mesh or scan texture.

`EnemyHackVisuals.cs` collects compatible child renderers and updates them using `MaterialPropertyBlock`. This allows enemies to have individual hacking states while sharing materials. It preserves unrelated property overrides and updates existing per-material blocks, preventing one body part from retaining a different state.

| Uniform | What it controls | How it is set |
| --- | --- | --- |
| `_HackAmount` | Enables the hacking overlay | Gameplay sets it to 1 on activation and 0 on release |
| `_HackStartTime` | Start timestamp for the flash and animation | Recorded when hacking activates |
| `_HackBounds` | Shared vertical interval for scanning the enemy | Calculated from renderer bounds at activation |
| `_HackEnergyColor`, `_HackEnergy` | Cyan colour and intensity | Material settings; defaults are `(0.04, 0.72, 1)` and `1.15` |
| `_HackSurfaceColor`, `_HackSurfaceBlend` | Underlying tint and texture suppression | Material settings; default blend is `0.85` |
| `_HackSweepRate` | Large scans per second | Material setting; default `0.85` |
| `_HackBurstRate` | Rim and flash pulses per second | Material setting; default `1.25` |
| `_FlashColor`, `_FlashStrength` | Activation and pulse-flash appearance | Material settings |

`EnemyHackClock.cs` creates one persistent clock automatically and updates a global shader time once per frame. Activation timestamps and animation time both use scaled game time, preserving pause and slow motion.

Testing across levels revealed that enemies could become white instead of showing the full animation. The cause was a mismatch between the activation timestamp and shader time after a scene change. Using one shared clock fixes this and lets the effect progress past its initial flash. No clock object needs to be placed manually in each scene.

##### External resources

- The project's existing `HackedEnemy` and `RetroLitEnemy` shaders provide the underlying enemy lighting, selection and damage feedback. The shared hacking overlay extends these shaders.
- Game VFX references informed the visual direction of layered cyan energy and brief activation feedback. The implementation uses procedural scan and rim calculations rather than imported effect assets.
### Particle System Report

Link to prefab: [Assets/Prefab/Resources/EnemyDeathParticle.prefab](https://github.com/feit-comp30019/2026s2-project-2-late-bloomers/blob/main/Assets/Prefab/Resources/EnemyDeathParticle.prefab), [Assets/Prefab/Resources/BossDeathParticle.prefab](https://github.com/feit-comp30019/2026s2-project-2-late-bloomers/blob/main/Assets/Prefab/Resources/BossDeathParticle.prefab)

This particle system triggers upon killing an enemy. When an enemy dies, its model ragdolls, while some yellow particles representing balls of energy are spawned in its place. These energy balls briefly float in place before flying to and being absorbed by the player, providing a visual indicator for charging up the Rolling Core special attack. In this way, players are able to see that killing enemies charges the special attack, reminding them of it and hence encouraging them to use the special attack more often.

<p align="center">
  <img src="Images/oneEnemyMove.gif" width="50%">
  <p align="center"><em>An enemy's energy being absorbed.</em></p>
</p>

As the particle effect only triggers once upon an enemy's death, it's set to non-looping, with a duration of 0.5 seconds and particle lifetime of 1.5 seconds for a quick burst of particles. Additionally, the particle's "Color over Lifetime" and "Size over Lifetime" attributes emphasise that it's being absorbed by the player instead of simply fading away, with each particle growing in size and colour while fading in, but not fading out. Each particle also has a trail behind it to contribute to it being a "ball of energy".

Randomness is used to modify the number of particles spawned, as well as their position. The "Rate over Time" parameter is randomised between 10 and 20.

For the boss, the particle system's colour is changed to red, and its size, duration, lifetime, shape radius, and emission rate are all increased. This gave the visual effect of dropping more particles for the larger and more difficult boss enemy, further reinforcing the feeling of absorbing the enemy's energy.

<p align="center">
  <img src="Images/bossParticle.gif" width="65%">
  <p align="center"><em>The boss's energy being absorbed.</em></p>
</p>

However, modifying the attributes alone wasn't enough to achieve the desired effects. To have the particles float in place then fly towards the player, we wrote a script, which can be found [here](https://github.com/feit-comp30019/2026s2-project-2-late-bloomers/blob/main/Assets/Scripts/Enemies/EnemyDeathParticleMovement.cs). This script moves the particles towards the player based on the particle's remaining lifetime, so that they always reach the player at the end of their lifetime and don't need to be destroyed by the script itself. For each particle, the script uses the following equation to determine where to move it to on each frame:

$$
\text{New position} = \text{Old position} + \left( \frac{\text{Player position} - \text{Old position}}{\text{Remaining lifetime}} \times deltaTime \right)
$$

This equation first calculates the distance between the particle and the player, giving the remaining distance the particle must travel (as a negative value). After, it divides that by the particle's remaining lifetime to get its distance per second, then by the time since the previous frame to get its distance per frame. Finally, that distance is added to the particle's old position to get its new position for the frame.

By default, each particle only moves during the final 0.5 seconds of its lifetime, resulting in them floating in place for some time, before travelling quickly to the player. For the boss's particles, this duration is increased to 0.8 seconds. This, coupled with the increased particle size and duration, make the particles feel heavier and more consequential.

<p align="center">
  <img src="Images/multipleEnemies.gif" width="32%">
  <img src="Images/multipleEnemiesMove.gif" width="40%">
  <p align="center"><em>Multiple enemies spawning particles upon death.</em></p>
</p>

## Summary of Contributions

- Jack Kooaroon: Level design, Environment design, UI design, Enemies, Evaluation plan (Participants, Data analysis), Data collection (Technique 3), Evaluation report (Technique 3), Gameplay video (Recordings)
- Felix Huang: Repository setup, Environment design (Old), Evaluation plan (Evaluation techniques, Data collection, proofreading), Data collection (Technique 1), Evaluation report (Technique 1), Gameplay video (Recordings, video editing), Particle system, Particle report, Submission
- Kayson Wang: Sound, Evaluation plan (Evaluation techniques, Data collection, Timeline), Data collection (Technique 2), Evaluation report (Technique 2), Gameplay video (Recordings), Shader (RollingCore), Shader report (RollingCore)
- Aadi Jain: Enemy models, Evaluation plan (Responsibilities), Data collection (Technique 4), Evaluation report (Technique 4), Gameplay video (Recordings), Shader, Shader report

## References and External Resources

- Jack Kooaroon: External Music used: https://www.youtube.com/watch?v=TF2pRuv4iWs, https://www.youtube.com/watch?v=nCQ5_-j6WNA
- Felix Huang: Unity Documentation [1](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/trailrenderer) [2](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/trailrenderer/time) [3](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/audiosource/play) [4](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/particlesystem/particle) [5](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/particlesystem) [6](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/resources/load), Unity discussions [1](https://discussions.unity.com/t/solved-particle-system-move-to-player/643082) [2](https://discussions.unity.com/t/i-am-trying-to-implement-a-magnetic-field-with-particle-system/143159) [3](https://discussions.unity.com/t/optimizing-moving-particles-towards-destination-point/706497) [4](https://discussions.unity.com/t/how-can-i-play-a-particle-effect-after-my-gameobject-has-been-destroyed/765714) (used for troubleshooting)
- Kayson Wang:
- Aadi Jain:
