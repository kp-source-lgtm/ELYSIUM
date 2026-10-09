using System;
using UnityEngine;

public class Health : MonoBehaviour
{
    [SerializeField] private int HealingOnDeath = 0;
    [SerializeField] private int maximumHealth = 100;

    private int currentHealth;
    private bool isDead;
    private PlayerKillTracker playerKillTracker;

    public int CurrentHealth => currentHealth;
    public int MaximumHealth => maximumHealth;
    public bool IsDead => isDead;
    public float NormalizedHealth =>
        maximumHealth > 0
            ? (float)currentHealth / maximumHealth
            : 0f;

    public event Action<int, int> HealthChanged;

    private PlayerController playerController;

    void Start()
    {
        PlayerController playerController = FindFirstObjectByType<PlayerController>();
        playerKillTracker = playerController.GetComponent<PlayerKillTracker>();
    }

    private void Awake()
    {
        currentHealth = maximumHealth;
        //playerController = GetComponentInParent<PlayerController>();
        NotifyHealthChanged();
    }

    public void TakeDamage(int damage)
    {
        if (playerController != null && playerController.IsDashing)
            return;
            
        if (isDead || damage <= 0)
            return;

        currentHealth = Mathf.Max(currentHealth - damage, 0);
        NotifyHealthChanged();

        if (GetComponent<PlayerController>() != null)
            DamageFeedback.Play();

        Debug.Log(
            $"{gameObject.name} took {damage} damage. " +
            $"Remaining health: {currentHealth}"
        );

        if (currentHealth == 0)
            Die();
    }

    private void NotifyHealthChanged()
    {
        HealthChanged?.Invoke(currentHealth, maximumHealth);
    }


    public void Heal(int amount)
    {
        if (isDead || currentHealth <= 0 || amount <= 0)
            return;

        currentHealth = Mathf.Min(currentHealth + amount, maximumHealth);
        NotifyHealthChanged();
    }

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        if (HealingOnDeath > 0)
        {
            PlayerController player = FindFirstObjectByType<PlayerController>();

            if (player != null)
            {
                Health playerHealth = player.GetComponent<Health>();

                if (playerHealth != null)
                    playerHealth.Heal(HealingOnDeath);
            }
        }

        Debug.Log($"{gameObject.name} died. RIP.");

        if (GetComponent<PlayerController>() != null)
        {
            gameObject.SetActive(false);
            DeathScreen.Show();
            return;
        }

        if (gameObject.name != "Player")
        {
            playerKillTracker.addKill();
        }

        Destroy(gameObject);
    }
}