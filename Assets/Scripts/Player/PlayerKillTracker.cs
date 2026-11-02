using UnityEngine;
using System.Collections.Generic;

public class PlayerKillTracker : MonoBehaviour
{
    [SerializeField] List<int> Area1Enemies = new List<int>();
    [SerializeField] List<int> Area2Enemies = new List<int>();
    [SerializeField] List<int> Area3Enemies = new List<int>();

    private int enemiesKilled = 0; // enemies killed in current wave only
    private int currArea = 1;
    private int currWave = 1;

    // Update is called once per frame
    void Update()
    {
        //if ((enemiesKilled >= numEnemiesArea1) && (currArea == 1))
        //{
        //    currArea = 2;
        //    Debug.Log($"Area 2 unlocked.");
        //} else if ((enemiesKilled >= numEnemiesArea1+numEnemiesArea2) && (currArea == 2))
        //{
        //    currArea = 3;
        //    Debug.Log($"Area 3 unlocked.");
        //}
        switch (currArea)
        {
            case 1:
                if (currWave > Area1Enemies.Count)
                {
                    currWave = 1;
                    currArea = 2;
                    enemiesKilled = 0;
                    Debug.Log($"Area 2 unlocked.");
                } else if (enemiesKilled >= Area1Enemies[currWave - 1])
                {
                    currWave += 1;
                    enemiesKilled = 0;

                }
                break;
            case 2:
                if (currWave > Area2Enemies.Count)
                {
                    currWave = 1;
                    currArea = 3;
                    enemiesKilled = 0;
                    Debug.Log($"Area 3 unlocked.");
                } else if (enemiesKilled >= Area2Enemies[currWave - 1])
                {
                    currWave += 1;
                    enemiesKilled = 0;
                }
                break;
            case 3:
                if (currWave > Area3Enemies.Count)
                {
                    currWave = 1;
                    currArea = 99;
                    enemiesKilled = 0;
                    Debug.Log($"All areas complete.");
                } else if (enemiesKilled >= Area3Enemies[currWave - 1])
                {
                    currWave += 1;
                    enemiesKilled = 0;
                }
                break;
        }
    }

    public void addKill()
    {
        enemiesKilled++;
    }

    public int getKills()
    {
        return enemiesKilled;
    }

    public int getCurrArea()
    {
        return currArea;
    }

    public int getCurrWave()
    {
        return currWave;
    }
}
