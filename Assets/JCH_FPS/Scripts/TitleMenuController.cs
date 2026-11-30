using System.Collections;
using PesonShooting.SFX;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 2026-11-01: 타이틀 화면(게임 시작 / 설정 / 종료). UI는 Tools/HUD/Build Title Menu 로 생성/연결됨.
// 설정 창 내용은 SettingsPanelController가 담당한다.
public class TitleMenuController : MonoBehaviour
{
    [Header("메인 버튼")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;

    [Header("설정 화면")]
    [SerializeField] private GameObject settingsPanel;

    [Header("게임 씬 이름")]
    [SerializeField] private string gameSceneName = "Main";

    // 2026-11-30: 씬 전환·종료 대기 중 중복 클릭이 추가 전환이나 종료 코루틴을 만들지 않게 합니다.
    private bool isLeaving;

    private void Awake()
    {
        // 게임 중 메인 메뉴로 돌아왔을 때 커서/시간이 잠긴 상태일 수 있으므로 초기화
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (startButton != null) startButton.onClick.AddListener(StartGame);
        if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
        if (quitButton != null) quitButton.onClick.AddListener(QuitGame);

        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    private void Start()
    {
        if (startButton != null) startButton.Select();
    }

    private void Update()
    {
        // 설정 화면이 열려 있으면 ESC로 닫기
        if (!isLeaving && Input.GetKeyDown(KeyCode.Escape) && settingsPanel != null && settingsPanel.activeSelf)
        {
            // 2026-11-30: 타이틀 설정창을 ESC로 닫아도 닫기 버튼과 같은 메뉴 클릭음을 재생합니다.
            SfxService.Play(SfxId.MenuClick);
            settingsPanel.SetActive(false);
            if (settingsButton != null) settingsButton.Select();
        }
    }

    private void StartGame()
    {
        // 2026-11-30: 시작 클릭은 Main 씬으로 즉시 넘어가도 끊기지 않도록 독립 재생기를 유지합니다.
        if (isLeaving) return;
        isLeaving = true;
        SfxService.PlayPersistent(SfxId.MenuClick);
        SceneManager.LoadScene(gameSceneName);
    }

    private void OpenSettings()
    {
        // 2026-11-30: 실제 설정창을 열 때만 클릭음을 요청합니다.
        if (isLeaving || settingsPanel == null) return;
        SfxService.Play(SfxId.MenuClick);
        settingsPanel.SetActive(true);
    }

    private void QuitGame()
    {
        // 2026-11-30: 종료 직전에도 클릭을 들을 수 있게 한 번만 재생한 뒤 실시간 기준으로 기다립니다.
        if (isLeaving) return;
        isLeaving = true;
        StartCoroutine(QuitAfterClick());
    }

    // 2026-11-30: 일시정지 시간 배율에 영향받지 않고, 클립이 없거나 꺼져 있으면 대기 없이 종료합니다.
    private IEnumerator QuitAfterClick()
    {
        float duration = SfxService.PlayPersistent(SfxId.MenuClick);
        if (duration > 0f) yield return new WaitForSecondsRealtime(duration);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
