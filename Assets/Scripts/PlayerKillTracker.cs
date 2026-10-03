using UnityEngine;

public class PlayerKillTracker : MonoBehaviour
{
    [SerializeField] int numEnemiesArea1 = 4;
    [SerializeField] int numEnemiesArea2 = 3;

    private int enemiesKilled = 0;
    private int currArea = 1;

    // Update is called once per frame
    void Update()
    {
        if ((enemiesKilled >= numEnemiesArea1) && (currArea == 1))
        {
            currArea = 2;
            Debug.Log($"Area 2 unlocked.");
        } else if ((enemiesKilled >= numEnemiesArea1+numEnemiesArea2) && (currArea == 2))
        {
            currArea = 3;
            Debug.Log($"Area 3 unlocked.");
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
}
