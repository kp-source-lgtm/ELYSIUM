using UnityEngine;
using UnityEngine.Serialization;
using System.Collections;

public class IntroCameraController : MonoBehaviour
{
    [SerializeField] private Camera introCamera;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private float transitionDuration = 2.0f;
    bool isTransitioningActive = false;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        introCamera.enabled = true;
        mainCamera.enabled = false;
    }

    void Update()
    {
        if (!isTransitioningActive)
        {
            StartCoroutine(WaitCamera());
        }
    }

    private IEnumerator WaitCamera()
    {
        isTransitioningActive = true;
        yield return new WaitForSeconds(transitionDuration);
        mainCamera.enabled = true;
        introCamera.enabled = false;
    }

}
