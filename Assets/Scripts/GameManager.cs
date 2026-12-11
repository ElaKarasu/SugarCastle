using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public int totalSweets = 5;
    public TMP_Text sweetsText;
    public GameObject castleDoor;
    public GameObject winPanel;
    public GameObject losePanel;

    int collected;
    bool gameOver;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
    }

    void Start()
    {
        winPanel.SetActive(false);
        losePanel.SetActive(false);
        UpdateText();
    }

    void Update()
    {
        if (gameOver && Input.GetKeyDown(KeyCode.R))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    public void CollectSweet()
    {
        collected++;
        UpdateText();
        if (collected >= totalSweets) castleDoor.SetActive(false);
    }

    public bool AllCollected()
    {
        return collected >= totalSweets;
    }

    public void Win()
    {
        EndGame(winPanel);
    }

    public void Lose()
    {
        EndGame(losePanel);
    }

    void EndGame(GameObject panel)
    {
        if (gameOver) return;
        gameOver = true;
        panel.SetActive(true);
        Time.timeScale = 0f;
    }

    void UpdateText()
    {
        sweetsText.text = "Sweets: " + collected + "/" + totalSweets;
    }
}