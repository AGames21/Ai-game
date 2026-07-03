using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public Transform player;
    public int totalCollectibles = 5;

    int score;
    bool gameOver;
    bool won;

    public bool IsGameOver => gameOver || won;

    void Awake()
    {
        Instance = this;
    }

    void Update()
    {
        if ((gameOver || won) && Input.GetKeyDown(KeyCode.R))
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    public void CollectItem()
    {
        if (gameOver || won)
        {
            return;
        }

        score++;
        if (score >= totalCollectibles)
        {
            won = true;
        }
    }

    public void GameOver()
    {
        if (gameOver || won)
        {
            return;
        }
        gameOver = true;
    }

    void OnGUI()
    {
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = 24;
        style.normal.textColor = Color.white;

        GUI.Label(new Rect(10, 10, 300, 40), $"Score: {score} / {totalCollectibles}", style);

        if (gameOver || won)
        {
            GUIStyle bigStyle = new GUIStyle(GUI.skin.label);
            bigStyle.fontSize = 40;
            bigStyle.alignment = TextAnchor.MiddleCenter;
            bigStyle.normal.textColor = won ? Color.green : Color.red;

            string message = won ? "You Win!" : "Game Over";
            Rect rect = new Rect(Screen.width / 2f - 200f, Screen.height / 2f - 60f, 400f, 60f);
            GUI.Label(rect, message, bigStyle);

            GUIStyle smallStyle = new GUIStyle(GUI.skin.label);
            smallStyle.fontSize = 20;
            smallStyle.alignment = TextAnchor.MiddleCenter;
            smallStyle.normal.textColor = Color.white;
            Rect hintRect = new Rect(Screen.width / 2f - 200f, Screen.height / 2f, 400f, 40f);
            GUI.Label(hintRect, "Press R to Restart", smallStyle);
        }
    }
}
