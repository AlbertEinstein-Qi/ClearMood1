using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class scenetransition : MonoBehaviour
{
    public string targetScene = "classroom";
    public bool requirePlayerTag = true;

    private bool triggered = false;

    void OnTriggerEnter(Collider other)
    {
        if (triggered) return;
        if (requirePlayerTag && !other.CompareTag("Player")) return;
        triggered = true;
        LoadTargetScene();
    }

    void OnMouseDown()
    {
        if (triggered) return;
        triggered = true;
        LoadTargetScene();
    }

    void LoadTargetScene()
    {
        sceneloader.LoadScene(targetScene);
    }
}