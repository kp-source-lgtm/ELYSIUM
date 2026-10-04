using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Serialization;

public class HackableEnemy : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Renderer bodyRenderer;
    [FormerlySerializedAs("rangedEnemy")]
    [SerializeField] private EnemyBase enemy;
    [SerializeField] private NavMeshAgent agent;

    [Header("Hack Settings")]
    [SerializeField] private float hackDuration = 3f;

    private MaterialPropertyBlock propertyBlock;
    private bool isHacked;

    private void Awake()
    {
        // find references if they were not assigned in the Inspector
        if (bodyRenderer == null)
            bodyRenderer = GetComponentInChildren<Renderer>();

        if (enemy == null)
            enemy = GetComponent<EnemyBase>();

        if (agent == null)
            agent = GetComponent<NavMeshAgent>();

        propertyBlock = new MaterialPropertyBlock();

        // start with all effects turned off
        SetShaderValue("_SelectionAmount", 0f);
        SetShaderValue("_HoverAmount", 0f);
        SetShaderValue("_HackAmount", 0f);
    }

    public void SetSelectable(bool selectable)
    {
        SetShaderValue("_SelectionAmount", selectable ? 1f : 0f);
    }

    public void SetHovered(bool hovered)
    {
        SetShaderValue("_HoverAmount", hovered ? 1f : 0f);
    }

    public void Hack()
    {
        if (!isHacked)
            StartCoroutine(HackRoutine());
    }

    private IEnumerator HackRoutine()
    {
        isHacked = true;

        // turn off selection effects
        SetSelectable(false);
        SetHovered(false);

        // turn on distortion
        SetShaderValue("_HackAmount", 1f);

        // stop enemy behaviour while hacked
        if (enemy != null)
            enemy.enabled = false;

        if (agent != null && agent.isOnNavMesh)
            agent.isStopped = true;

        yield return new WaitForSeconds(hackDuration);

        // turn distortion off again
        SetShaderValue("_HackAmount", 0f);

        if (agent != null && agent.isOnNavMesh)
            agent.isStopped = false;

        if (enemy != null)
            enemy.enabled = true;

        isHacked = false;
    }

    private void SetShaderValue(string propertyName, float value)
    {
        if (bodyRenderer == null)
            return;

        bodyRenderer.GetPropertyBlock(propertyBlock);

        propertyBlock.SetFloat(propertyName, value);

        bodyRenderer.SetPropertyBlock(propertyBlock);
    }
}