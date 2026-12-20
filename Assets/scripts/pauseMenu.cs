using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class pauseMenu : MonoBehaviour
{

    public static event Action<bool> OnPauseChanged;

    public bool isPaused { get; private set; }

    private float previousTimeScale = 1f;

    public GameObject PauseMenu;

    [SerializeField]
    private GameObject winPanel;
    [SerializeField]
    private GameObject failPanel;

    private bool isGameOver;


    // Start is called before the first frame update
    void Start()
    {
        isGameOver = false;
        if (winPanel != null) winPanel.SetActive(false);
        if (failPanel != null) failPanel.SetActive(false);


        if (PauseMenu != null)
        {
            PauseMenu.SetActive(false);
        }
           

        Time.timeScale = 1f;
        isPaused = false;
    }

    // Update is called once per frame
    void Update()
    {

        if (isGameOver) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused)
            {
                ResumeGame();

            }
            else if (!isPaused)
            {

                PauseGame();
            }
        }
    }

    public void PauseGame()
    {
       
        if (isPaused)
        {
            return;
        }

        previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        isPaused = true;

        if (PauseMenu != null)
        {
            PauseMenu.SetActive(true);
        }
        OnPauseChanged?.Invoke(true);


    }
    public void ResumeGame()
    {
       

        if (!isPaused)
        {
            return;
        }

        Time.timeScale = previousTimeScale;
        isPaused = false;

        if (PauseMenu != null)
        {
            PauseMenu.SetActive(false);
        }

        OnPauseChanged?.Invoke(false);

    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        isPaused = false;
        isGameOver = false;

        if (PauseMenu != null)
            PauseMenu.SetActive(false);

        OnPauseChanged?.Invoke(false);

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }


    public void QuitGame()
    {
        Application.Quit();
    }

    private void OnDisable()
    {
        if (isPaused || isGameOver)
        {
            Time.timeScale = previousTimeScale;
            isPaused = false;
            isGameOver = false;
            OnPauseChanged?.Invoke(false);
        }
    }

    public void ShowWinScreen()
    {
        if (isPaused || isGameOver) return;
        PauseWithoutMenu();
        if (winPanel != null) winPanel.SetActive(true);
    }

    public void ShowFailScreen()
    {
        if (isPaused || isGameOver) return;
        PauseWithoutMenu();
        if (failPanel != null) failPanel.SetActive(true);
    }

    private void PauseWithoutMenu()
    {
        previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        isGameOver = true;
        isPaused = true;
        OnPauseChanged?.Invoke(true);
    }


}
