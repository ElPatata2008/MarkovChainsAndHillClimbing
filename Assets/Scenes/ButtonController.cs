using UnityEngine;
using UnityEngine.SceneManagement;

public class ButtonController : MonoBehaviour
{
    public void SetActiveScene(int scene) => SceneManager.LoadScene(scene);
    public void Exit() => Application.Quit(0);
}
