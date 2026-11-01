using UnityEngine;
using System.Collections;

public class EnemyDeathParticleMovement : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private float moveDuration = 0.3f;

    private ParticleSystem deathParticleSystem;
    private ParticleSystem.Particle[] deathParticles = new ParticleSystem.Particle[30];
    private Vector3 riseDist = new Vector3(0, 1, 0);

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
            int numParticles = deathParticleSystem.GetParticles(deathParticles);
            Vector3 playerPosition = player.position;

            for (int i = 0; i < numParticles; i++)
            {
                if (deathParticles[i].remainingLifetime < moveDuration)
                {
                    // for each particle, if it should move, calculate the distance it should move on this update
                    // movement distance is (currPlayerPos - prevParticlePos) / (particle's remaining lifetime in seconds) * (time since last update)
                    // i.e. particle needs to travel (currPlayerPos - prevParticlePos) distance in remainingLifetime seconds; result gives its distance per second, deltaTime scales it to per frame
                    // then add that to current position to get new position
                    deathParticles[i].position = deathParticles[i].position + ((playerPosition - deathParticles[i].position) / (deathParticles[i].remainingLifetime) * Time.deltaTime);
                }
            }

            deathParticleSystem.SetParticles(deathParticles, numParticles);
        }
    }
}
