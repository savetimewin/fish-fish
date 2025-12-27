using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Runtime.InteropServices;

public class LobbyController : MonoBehaviour
{
    public void OnInGameButtonClicked()
    {
        // Refresh Session ID for a new game
        SessionID.Refresh();
        
        SceneManager.LoadScene("Scenes/test");
    }

    public void OnTutorialButtonClicked()
    {
        // Refresh Session ID for a new game
        SessionID.Refresh();
        
        SceneManager.LoadScene("Scenes/Tutorial");
    }

    public void OnLeaderBoardButtonClicked()
    {
        SceneManager.LoadScene("Scenes/LeaderBoard");
    }

    public void OnExitButtonClicked()
    {
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
        // 2. Mac (Standalone Player, Windows/Linux)
#elif UNITY_STANDALONE_OSX
        Application.Quit();
        // 3. WebGL
#elif UNITY_WEBGL
        RefreshPage();
#else
        Application.Quit();
#endif
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void RefreshPage();
#else
    private static void RefreshPage()
    {
        // Editor나 다른 플랫폼에서는 아무것도 하지 않음
        // WebGL 빌드에서만 JavaScript 함수가 호출됨
    }
#endif
}