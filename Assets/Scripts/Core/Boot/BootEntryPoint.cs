using System;
using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-1000)]
public class BootEntryPoint : MonoBehaviour
{
    [SerializeField] private string _firstSceneName = "Menu";
    
    private static BootEntryPoint _instance;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        _instance = this;

        DontDestroyOnLoad(gameObject);
    }
    

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private IEnumerator Start()
    {
        if (SceneManager.GetActiveScene().name != "Boot")
        {
            yield break;
        }

        yield return null;
        
        Debug.Log("Boot: loading" + _firstSceneName);

        AsyncOperation operation = SceneManager.LoadSceneAsync(_firstSceneName);

        yield return operation;
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }
}
