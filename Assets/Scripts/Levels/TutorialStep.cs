using System;
using UnityEngine;

[Flags]
public enum PlayerAbility
{
    None = 0,
    Attack = 1,
    Dodge = 2,
    Parry = 4,
    Hack = 8,
    Supercharge = 16
}

// Values are serialized in scenes, so keep them fixed when adding or removing goals.
public enum TutorialGoal
{
    None = 0,
    Dodge = 1,
    Parry = 3,
    Hack = 4,
    Supercharge = 5,
    Attack = 6
}

[Serializable]
public class TutorialStep
{
    public string title;
    public string key;
    [TextArea] public string instruction;

    [Tooltip("Abilities unlocked from this step onwards. Earlier unlocks carry over.")]
    public PlayerAbility unlocks;
    public bool fillSupercharge;
    [Tooltip("The player cannot walk or dodge during this step.")]
    public bool rootPlayer;

    [Tooltip("Action the player must perform goalCount times. The step also waits for every enemy below to die.")]
    public TutorialGoal goal;
    public int goalCount = 1;
    [Tooltip("Enemies cannot die until the goal is reached, so the player cannot remove what the goal needs.")]
    public bool protectEnemiesUntilGoal;
    [Tooltip("The step ends as soon as the goal is reached and any enemies still standing are destroyed.")]
    public bool endWhenGoalMet;

    [Tooltip("Existing scene object whose enemies are switched on for this step.")]
    public GameObject group;
    public EnemySpawn[] spawns;

    [Header("Slow Motion Beat")]
    [Tooltip("Time slows and the first enemy is boxed until the player performs this step's goal action.")]
    public bool slowMotion;
    [Tooltip("Seconds at normal speed before the beat starts.")]
    public float slowMotionDelay;
    [Tooltip("If above zero, the beat waits until the boxed enemy is this close to the player.")]
    public float slowMotionRange;
    public string calloutTop;
    public string calloutBottom;

    [Header("Beat Enemies")]
    [Tooltip("If above zero, each spawn appears this far from the player, in the direction of its position.")]
    public float spawnNearPlayer;
    [Range(0f, 1f)] public float spawnHealthFraction = 1f;
    [Tooltip("Ranged enemies hold their shot and fire just after the player parries.")]
    public bool holdFireUntilParry;
    [Tooltip("Ranged enemies hold their shot and fire just after the player dodges.")]
    public bool holdFireUntilDodge;
    [Tooltip("Held ranged enemies start fighting normally after their shot.")]
    public bool wakeAfterShot;
    [Tooltip("Which enemy of this step gets the callout box.")]
    public int calloutIndex;
    [Tooltip("Degrees between spawns placed near the player, fanned around the middle of their positions.")]
    public float spawnArc;
    [Tooltip("Hacked enemies stay hacked until they die.")]
    public bool stayHacked;
    [Tooltip("The step ends once the goal is met and its enemies stay alive and protected into the next step.")]
    public bool keepEnemiesForNextStep;
    [Tooltip("Seconds to wait after the goal before remaining enemies are destroyed.")]
    public float finishDelay;
}
