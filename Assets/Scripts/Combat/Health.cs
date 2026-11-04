using System;
using UnityEngine;
using UnityEngine.AI;

public class Health : MonoBehaviour
{
    [SerializeField] private int HealingOnDeath = 0;
    [SerializeField] private int maximumHealth = 100;
    [SerializeField] private float corpseLifetime = 3f;
    [SerializeField] private bool isBoss = false;

    [Header("Sound")]
    [SerializeField] private AudioClip deathSound;
    [SerializeField] private float deathSoundVolume = 1f;
    [SerializeField] private AudioClip hurtSound;
    [SerializeField] private float hurtSoundVolume = 0.8f;

    private int currentHealth;
    private bool isDead;
    private PlayerKillTracker playerKillTracker;

    public int CurrentHealth => currentHealth;
    public int MaximumHealth => maximumHealth;
    public bool IsDead => isDead;
    // When false, damage stops at 1 health so the object keeps taking hits without dying.
    public bool CanDie { get; set; } = true;
    // When true, all damage is ignored. Used by the editor-only Film Mode (F2) for recording.
    public bool Invincible { get; set; }
    public float NormalizedHealth =>
        maximumHealth > 0
            ? (float)currentHealth / maximumHealth
            : 0f;

    public event Action<int, int> HealthChanged;

    private PlayerController playerController;
    private EnemyHitFeedback hitFeedback;

    void Start()
    {
        PlayerController playerController = FindFirstObjectByType<PlayerController>();
        playerKillTracker = playerController.GetComponent<PlayerKillTracker>();

        if (GetComponent<PlayerController>() != null && FindAnyObjectByType<CombatHud>() == null)
            gameObject.AddComponent<CombatHud>();
    }

    private void Awake()
    {
        currentHealth = maximumHealth;
        playerController = GetComponentInParent<PlayerController>();

        hitFeedback = GetComponent<EnemyHitFeedback>();
        if (hitFeedback == null)
            hitFeedback = gameObject.AddComponent<EnemyHitFeedback>();

        NotifyHealthChanged();
    }

    public void TakeDamage(int damage)
    {
        TakeDamage(damage, Vector3.zero);
    }

    public void TakeDamage(int damage, Vector3 knockback)
    {
        if (playerController != null && playerController.IsDodgeInvulnerable)
            return;
            
        if (isDead || damage <= 0 || Invincible)
            return;

        int previousHealth = currentHealth;
        currentHealth = Mathf.Max(currentHealth - damage, CanDie ? 0 : 1);
        NotifyHealthChanged();

        if (GetComponent<PlayerController>() != null)
        {
            DamageFeedback.Play();
            PlayHurtSound();

            if (hitFeedback != null)
                hitFeedback.Flash();
        }
        else
        {
            if (hitFeedback != null)
                hitFeedback.Play(currentHealth == 0);

            CombatPopups.ShowDamage(this, previousHealth - currentHealth, currentHealth == 0);
        }

        if (currentHealth == 0)
            Die(knockback);
    }

    private void NotifyHealthChanged()
    {
        HealthChanged?.Invoke(currentHealth, maximumHealth);
    }


    public void SetCurrentHealth(int value)
    {
        if (isDead)
            return;

        currentHealth = Mathf.Clamp(value, 1, maximumHealth);
        NotifyHealthChanged();
    }

    // Used by super enemies: multiplies maximum health and refills to the new maximum.
    public void ScaleMaximumHealth(float multiplier)
    {
        if (isDead || multiplier <= 0f)
            return;

        maximumHealth = Mathf.Max(1, Mathf.RoundToInt(maximumHealth * multiplier));
        currentHealth = maximumHealth;
        NotifyHealthChanged();
    }

    public void Heal(int amount)
    {
        if (isDead || currentHealth <= 0 || amount <= 0)
            return;

        currentHealth = Mathf.Min(currentHealth + amount, maximumHealth);
        NotifyHealthChanged();
    }

    private void Die(Vector3 knockback)
    {
        if (isDead)
            return;

        isDead = true;
        PlayDeathSound();
        SpawnDeathParticles();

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

        LaunchCorpse(knockback);
    }

    private void PlayDeathSound()
    {
        if (deathSound == null)
            return;

        GameObject soundObject = new GameObject("DeathSound");
        AudioSource audioSource = soundObject.AddComponent<AudioSource>();
        audioSource.clip = deathSound;
        audioSource.volume = deathSoundVolume;
        audioSource.Play();
        Destroy(soundObject, deathSound.length);
    }

    private void PlayHurtSound()
    {
        if (hurtSound == null)
            return;

        GameObject soundObject = new GameObject("HurtSound");
        AudioSource audioSource = soundObject.AddComponent<AudioSource>();
        audioSource.clip = hurtSound;
        audioSource.volume = hurtSoundVolume;
        audioSource.Play();
        Destroy(soundObject, hurtSound.length);
    }

    private void SpawnDeathParticles()
    {
        if (isBoss)
        {
            Instantiate(Resources.Load<GameObject>("BossDeathParticle"), gameObject.transform.position, Quaternion.identity);
        }
        else
        {
            Instantiate(Resources.Load<GameObject>("EnemyDeathParticle"), gameObject.transform.position, Quaternion.identity);
        }
    }

    private void LaunchCorpse(Vector3 knockback)
    {
        foreach (MonoBehaviour behaviour in GetComponents<MonoBehaviour>())
        {
            if (behaviour == this || behaviour == hitFeedback)
                continue;

            behaviour.StopAllCoroutines();
            behaviour.enabled = false;
        }

        NavMeshAgent agent = GetComponent<NavMeshAgent>();
        if (agent != null)
            agent.enabled = false;

        if (Ragdoll.TryBuild(gameObject, knockback))
        {
            foreach (Collider ownCollider in GetComponents<Collider>())
                ownCollider.enabled = false;
        }
        else
        {
            Rigidbody body = GetComponent<Rigidbody>();
            if (body == null)
                body = gameObject.AddComponent<Rigidbody>();

            body.isKinematic = false;
            body.AddForce(knockback, ForceMode.Impulse);
        }

        IgnorePlayerCollisions();

        Destroy(gameObject, corpseLifetime);
    }

    private void IgnorePlayerCollisions()
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player == null)
            return;

        Collider[] ownColliders = GetComponentsInChildren<Collider>();

        foreach (Collider playerCollider in player.GetComponentsInChildren<Collider>())
            foreach (Collider ownCollider in ownColliders)
                Physics.IgnoreCollision(playerCollider, ownCollider);
    }
}