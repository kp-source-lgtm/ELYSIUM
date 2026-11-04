using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MusicControl : MonoBehaviour
{
    void Awake()
    {
        GameObject[] bgmList = GameObject.FindGameObjectsWithTag("bgm");

        if (bgmList.Length > 1)
        {
            Destroy(this.gameObject);
        }

        DontDestroyOnLoad(this.gameObject);
    }
}
