using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelSelectManager : MonoBehaviour
{
    public void LoadFloor1()
    {
        SceneManager.LoadScene("First Level");
    }

    public void LoadFloor2()
    {
        SceneManager.LoadScene("Tower Climb");
    }

    public void ReturnToMainMenu()
    {
        SceneManager.LoadScene("Main Menu");
    }
}