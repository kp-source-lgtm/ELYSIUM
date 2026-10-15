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
    Supercharge = 5
}

[Serializable]
public class EnemySpawn
{
    public GameObject prefab;
    public Vector3 position;
    [Tooltip("Dormant enemies stand still and never attack, like training dummies.")]
    public bool dormant;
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
}
