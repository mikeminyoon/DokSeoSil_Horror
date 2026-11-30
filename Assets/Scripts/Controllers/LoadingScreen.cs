using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 로딩 화면 (Loading 씬, 구현노트 §15.30) — 유저가 꾸민 화면의 빈 오브젝트에 붙임
//   뒤에서 MainGame을 불러오고, 다 됐고 최소 시간이 지나면 넘어감 (로딩이 순식간이어도 화면이 잠깐은 보이게)
//   진행 막대·퍼센트 글자는 비워도 됨 — 넣으면 채워줌
//   ESC = 게임 종료 (원작처럼)
public class LoadingScreen : MonoBehaviour
{
    [Header("시간")]
    public float minShowTime = 2f;        // 최소로 보여줄 시간

    [Header("표시 (비워도 됨)")]
    public Image progressFill;            // Image Type = Filled 로 두면 fillAmount로 참 (아니면 코드가 바꿔줌)
    public TMP_Text progressText;         // 퍼센트 글자
    public string progressFormat = "{0}%";

    [Header("상태 (확인용)")]
    public float progress = 0f;

    private AsyncOperation op;
    private float t = 0f;

    void Start()
    {
        Time.timeScale = 1f;
        if (progressFill != null && progressFill.type != Image.Type.Filled)
        {
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;
        }

        if (!Application.CanStreamedLevelBeLoaded(GameSession.GameSceneName))
        {
            Debug.LogError($"'{GameSession.GameSceneName}' 씬이 빌드 목록에 없음 — 로딩할 수 없음");
            return;
        }
        op = SceneManager.LoadSceneAsync(GameSession.GameSceneName);
        op.allowSceneActivation = false;   // 다 불러와도 최소 시간까지 기다림
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) { GameSession.Quit(); return; }
        if (op == null) return;

        t += Time.unscaledDeltaTime;
        // allowSceneActivation이 꺼져 있으면 0.9에서 멈춤 → 0~1로 바꿔서 보여줌
        progress = Mathf.Clamp01(op.progress / 0.9f);
        if (progressFill != null) progressFill.fillAmount = progress;
        if (progressText != null) progressText.text = string.Format(progressFormat, Mathf.RoundToInt(progress * 100f));

        if (op.progress >= 0.9f && t >= minShowTime)
            op.allowSceneActivation = true;
    }
}
