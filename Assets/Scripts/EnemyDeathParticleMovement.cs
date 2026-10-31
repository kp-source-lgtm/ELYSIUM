using UnityEngine;
using System.Collections;

public class EnemyDeathParticleMovement : MonoBehaviour
{
    [SerializeField] private Transform player;

    private ParticleSystem deathParticleSystem;
    private ParticleSystem.Particle[] deathParticles = new ParticleSystem.Particle[30];

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        deathParticleSystem = GetComponent<ParticleSystem>();

        if (player == null)
        {
            PlayerController playerController = FindAnyObjectByType<PlayerController>();
            if (playerController != null)
                player = playerController.transform;
        }
    }

    // LateUpdate is called after other Update
    void LateUpdate()
    {
        if (GetComponent<ParticleSystem>().isPlaying)
        {
            int length = deathParticleSystem.GetParticles(deathParticles);
            Vector3 playerPosition = player.position;

            for (int i = 0; i < length; i++)
            {
                deathParticles[i].position = deathParticles[i].position + (playerPosition - deathParticles[i].position) / (deathParticles[i].remainingLifetime) * Time.deltaTime;
            }
            deathParticleSystem.SetParticles(deathParticles, length);
        }
    }
}
