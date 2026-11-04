using UnityEngine;

public class MusicControl : MonoBehaviour
{
    private static MusicControl current;

    public static AudioSource Playing => current != null ? current.source : null;

    private AudioSource source;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        current = null;
    }

    public static void Stop()
    {
        if (current != null)
            Destroy(current.gameObject);

        current = null;
    }

    private void Awake()
    {
        source = GetComponent<AudioSource>();

        if (current != null && current != this)
        {
            if (current.source != null && source != null && current.source.resource == source.resource)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }

            Destroy(current.gameObject);
        }

        current = this;
        DontDestroyOnLoad(gameObject);
    }
}
