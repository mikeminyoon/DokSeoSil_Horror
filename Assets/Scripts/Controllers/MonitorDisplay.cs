using UnityEngine;

// 모니터 화면 상태 관리 (페이드 대비 구조)
// OFF: 스태틱만 / SWITCHING: 전환 스태틱(버튼 눌림 — 12-01부터) / ACTIVE: 방 영상(버튼 활성)
// 화면 글자: AUDIO FAILURE(오디오 고장 중) / AUDIO ONLY(CAM02 창고) — 유저가 만든 글자 오브젝트를 켜고 끔
// 방 번호 = CAM 번호 - 1 (12-02 새 맵): 0 세로복도 / 1 창고 / 2 가로복도 / 3 화장실 / 4 공부방1 / 5 공부방2 / 6 윗복도 / 7 로비
public class MonitorDisplay : MonoBehaviour
{
    // 모니터 상태
    public enum State { Off, Switching, Active }
    public State state = State.Off;

    [Header("참조")]
    public CCTVController cctv;
    public CanvasGroup buttonGroup;      // 방 전환 버튼 묶음 (CanvasGroup)
    public Yeonho yeonho;
    public CameraSystem cameraSystem;    // 고장 시 완전 먹통(스태틱) 처리용

    [Header("방 영상들")]
    public Texture[] roomFeeds;
    public int currentRoom = 0;

    [Header("창고 카메라 (CAM02 — 화면 안 보임, 소리만)")]
    public int storageRoomIndex = 1;   // roomFeeds 기준 [1]=창고 (12-02 새 맵 — 예전엔 [6])
    // 일반 스태틱(전환/고장)과 구분되는 전용 화면: 거의 검은 바탕 + 드문드문 먼지 점
    [Range(0, 255)] public int storageBaseMin = 4;          // 바탕 밝기 범위 (거의 검정, 미세하게 일렁임)
    [Range(0, 255)] public int storageBaseMax = 18;
    [Range(0f, 0.05f)] public float storageSpeckChance = 0.006f;  // 픽셀 하나가 먼지 점일 확률 (클수록 많음)
    [Range(0, 255)] public int storageSpeckMin = 70;        // 먼지 점 밝기 범위
    [Range(0, 255)] public int storageSpeckMax = 190;
    public float storageInterval = 0.08f;                   // 화면 갱신 간격 (클수록 느리게 깜빡)

    [Header("화면 글자 (유저가 만든 글자 오브젝트 — 비우면 이름으로 자동: 'Audio Failure' / 'Audio Only' / 'Camera Failure' / 'Vent Error')")]
    public GameObject audioFailureLabel;   // 오디오 고장 중 CCTV 화면에 "AUDIO FAILURE" (12-01 유저)
    public GameObject audioOnlyLabel;      // CAM02(창고)를 볼 때 "AUDIO ONLY" (12-01 유저)
    public GameObject cameraErrorLabel;    // 카메라 고장 중 (12-01 유저)
    public GameObject ventErrorLabel;      // 환기 오류 중 (12-01 유저)
    public AudioSystem audioSystem;        // 비우면 자동으로 찾음
    public VentilationSystem ventSystem;   // 비우면 자동으로 찾음

    [Header("오류 글자 깜빡임 (오디오·카메라·환기 오류 — 12-01 유저)")]
    public float labelBlinkOn = 0.6f;      // 켜져 있는 시간
    public float labelBlinkOff = 0.4f;     // 꺼져 있는 시간
    public bool blinkAudioOnly = false;    // AUDIO ONLY도 깜빡일지 (오류가 아니라 기본은 계속 켜짐)

    [Header("스태틱 설정")]
    public int staticSize = 128;
    public float staticInterval = 0.05f;

    [Header("전환 스태틱")]
    public float switchStaticTime = 0.25f;

    private Texture2D staticTex;
    private Material monitorMat;
    private Color32[] pixels;
    private float staticTimer = 0f;
    private float switchTimer = 0f;

    private Texture2D storageTex;        // 창고(CAM02) 전용 화면
    private Color32[] storagePixels;
    private float storageTimer = 0f;

    private bool poweredOff = false;     // 전기 나감(방전 암전 / 배선 고장) — 화면 까맣게, 아무것도 안 함

    void Start()
    {
        monitorMat = GetComponent<Renderer>().material;
        staticTex = new Texture2D(staticSize, staticSize);
        staticTex.filterMode = FilterMode.Point;
        pixels = new Color32[staticSize * staticSize];

        storageTex = new Texture2D(staticSize, staticSize);
        storageTex.filterMode = FilterMode.Point;
        storagePixels = new Color32[staticSize * staticSize];
        GenerateStorageStatic();   // 처음 들어갔을 때 빈 화면 안 보이게 미리 한 장

        if (cctv == null)
            cctv = FindAnyObjectByType<CCTVController>();
        if (cameraSystem == null)
            cameraSystem = FindAnyObjectByType<CameraSystem>();   // Inspector 연결 안 해도 작동 (연결 누락으로 고장 화면이 안 뜬 적 있음)
        if (audioSystem == null)
            audioSystem = FindAnyObjectByType<AudioSystem>();
        if (ventSystem == null)
            ventSystem = FindAnyObjectByType<VentilationSystem>();
        if (audioFailureLabel == null) audioFailureLabel = FindLabel("audiofailure");
        if (audioOnlyLabel == null) audioOnlyLabel = FindLabel("audioonly");
        if (cameraErrorLabel == null) cameraErrorLabel = FindLabel("camerafailure") ?? FindLabel("cameraerror");
        if (ventErrorLabel == null) ventErrorLabel = FindLabel("venterror") ?? FindLabel("ventilationerror");
        FixCopiedBatteryText(audioFailureLabel);
        FixCopiedBatteryText(audioOnlyLabel);
        FixCopiedBatteryText(cameraErrorLabel);
        FixCopiedBatteryText(ventErrorLabel);

        ApplyButtonState();  // 시작 시 버튼 상태 반영
        UpdateLabels();      // 글자는 숨기고 시작
    }

    // 이름으로 글자 오브젝트 찾기 (띄어쓰기·밑줄·대소문자 무시, 꺼진 오브젝트도)
    static GameObject FindLabel(string key)
    {
        foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            string n = t.name.Replace(" ", "").Replace("_", "").ToLowerInvariant();
            if (n.Contains(key)) return t.gameObject;
        }
        return null;
    }

    // 배터리 글자를 복사해서 만든 글자엔 BatteryDisplay가 따라 붙어 있어서 글자가 배터리 %로 덮어써짐 (12-01 실제로 겪음)
    //   → 그 스크립트만 끄고 글자는 원래대로. Inspector에서 Remove Component 해 두면 이 경고도 안 뜸
    static void FixCopiedBatteryText(GameObject label)
    {
        if (label == null) return;
        var bd = label.GetComponent<BatteryDisplay>();
        if (bd == null) return;
        bd.enabled = false;
        var tmp = label.GetComponent<TMPro.TMP_Text>();
        if (tmp != null) tmp.enabled = true;
        Debug.LogWarning($"화면 글자 '{label.name}'에 BatteryDisplay가 붙어 있어서 껐음 (배터리 %로 덮어씀) — Inspector에서 Remove Component 해줘");
    }

    // 화면 글자 (전부 CCTV 켜진 동안만):
    //   AUDIO FAILURE = 오디오 고장 / CAMERA = 카메라 고장 / VENT = 환기 오류 — 셋 다 깜빡임
    //   AUDIO ONLY = 창고(CAM02) + 카메라 고장 아님 + 전환 노이즈 끝난 뒤(Active) (기본은 계속 켜짐 — 12-01 유저: 노이즈 중엔 안 뜨게)
    void UpdateLabels()
    {
        bool screenOn = !poweredOff && cctv != null && cctv.isCameraDown;
        bool audioBroken = audioSystem != null && audioSystem.IsAudioBroken();
        bool camBroken = cameraSystem != null && cameraSystem.IsCameraBroken();
        bool ventBroken = ventSystem != null && ventSystem.IsVentBroken();
        float period = Mathf.Max(0.05f, labelBlinkOn + labelBlinkOff);
        bool blinkOn = (Time.time % period) < labelBlinkOn;
        SetLabel(audioFailureLabel, screenOn && audioBroken && blinkOn);
        SetLabel(cameraErrorLabel, screenOn && camBroken && blinkOn);
        SetLabel(ventErrorLabel, screenOn && ventBroken && blinkOn);
        SetLabel(audioOnlyLabel, screenOn && !camBroken && state == State.Active && currentRoom == storageRoomIndex && (!blinkAudioOnly || blinkOn));
    }

    static void SetLabel(GameObject go, bool on)
    {
        if (go != null && go.activeSelf != on) go.SetActive(on);
    }

    void Update()
    {
        if (poweredOff) return;   // 방전 암전 — 꺼진 화면 그대로

        // === 1. 상태 결정 === (카메라 고장 중에도 꼭 함)
        // ⚠️ 예전엔 고장이면 이걸 건너뛰어서, 고장 중에 CCTV를 꺼도 버튼이 켜진 채 남음 → 멀리서도 눌림 (유저 발견)
        //    반대로 꺼진 채 고장 나면 CCTV를 켜도 버튼이 안 나와서 종을 못 쳤음
        UpdateState();
        UpdateLabels();

        // 카메라 시스템 고장 = 화면은 방/상태 무관하게 항상 스태틱.
        // 버튼은 위 상태대로 (CCTV 켜져 있으면 눌림 — 고장 중에도 종은 침, 원작대로)
        if (cameraSystem != null && cameraSystem.IsCameraBroken())
        {
            ShowStatic();
            return;
        }

        // === 2. 상태별 화면 처리 ===
        switch (state)
        {
            case State.Off:
            case State.Switching:
                ShowStatic();               // 둘 다 스태틱 표시
                break;
            case State.Active:
                // 창고(CAM02)는 언제나 화면이 안 보임 — 전용 어두운 먼지 화면 + 소리만(Phase 8 사운드 연결 예정)
                if (currentRoom == storageRoomIndex)
                    ShowStorageStatic();
                else
                    ShowRoom();
                break;
        }
    }

    // 현재 상황에 따라 상태 전환
    void UpdateState()
    {
        bool camOn = (cctv != null && cctv.isCameraDown);

        if (!camOn)
        {
            // CCTV 꺼짐 → 무조건 OFF
            SetState(State.Off);
            return;
        }

        // CCTV 켜진 상태
        if (state == State.Switching)
        {
            // 전환 스태틱 시간 소진 중
            switchTimer -= Time.deltaTime;
            if (switchTimer <= 0f)
                SetState(State.Active);     // 스태틱 끝 → 방 영상 + 버튼 활성
        }
        else if (state == State.Off)
        {
            // 방금 CCTV 켜짐 → 전환 스태틱부터 시작 (첫 진입도 스태틱 한 번)
            StartSwitch();
        }
        // Active면 그대로 유지 (방 바꿀 때 SwitchRoom이 Switching으로 보냄)
    }

    // 상태 변경 + 버튼 상태 반영
    void SetState(State next)
    {
        if (state == next) return;
        state = next;
        ApplyButtonState();
    }

    // 상태에 따라 버튼 표시/클릭 설정 (지금은 즉시, 나중에 alpha를 Lerp로)
    void ApplyButtonState()
    {
        if (buttonGroup == null) return;

        switch (state)
        {
            case State.Off:
                buttonGroup.alpha = 0f;
                buttonGroup.interactable = false;
                buttonGroup.blocksRaycasts = false;
                break;
            case State.Switching:
                // 지직(전환·귀신 이동 스태틱) 중에도 버튼 눌림 — 12-01 유저: 후반에 귀신이 자주 움직이면
                // 지직 동안 다른 방을 못 눌러서 시간 손해가 큼. 누르면 그 방으로 바로 바뀌고 지직 한 번 더 (SwitchRoom)
                buttonGroup.alpha = 1f;
                buttonGroup.interactable = true;
                buttonGroup.blocksRaycasts = true;
                break;
            case State.Active:
                buttonGroup.alpha = 1f;
                buttonGroup.interactable = true;    // 클릭 가능
                buttonGroup.blocksRaycasts = true;
                break;
        }
    }

    // 방 전환 요청 (버튼이 호출) — 지직 중에 눌러도 됨 (그 방으로 바꾸고 지직을 처음부터 짧게)
    public void SwitchRoom(int roomIndex)
    {
        if (roomIndex < 0 || roomIndex >= roomFeeds.Length) return;
        if (roomIndex == currentRoom) return;   // 같은 방 = 무시 (지직 중이면 그대로 끝나길 기다림)
        currentRoom = roomIndex;
        StartSwitch();
    }

    // 귀신 이동 시 짧은 스태틱 (외부에서 호출)
    public void GhostMoveStatic()
    {
        // CCTV 켜져 있을 때만 (꺼져있으면 어차피 스태틱)
        if (state == State.Active)
            StartSwitch();
    }

    // 전환 스태틱 시작
    void StartSwitch()
    {
        switchTimer = switchStaticTime;
        SetState(State.Switching);
    }

    // === 화면 표시 ===
    void ShowRoom()
    {
        if (roomFeeds != null && roomFeeds.Length > 0)
            monitorMat.mainTexture = roomFeeds[currentRoom];
    }

    void ShowStatic()
    {
        staticTimer += Time.deltaTime;
        if (staticTimer >= staticInterval)
        {
            GenerateStatic();
            staticTimer = 0f;
        }
        monitorMat.mainTexture = staticTex;
    }

    void GenerateStatic()
    {
        for (int y = 0; y < staticSize; y++)
        {
            int rowBase = Random.Range(0, 256);
            for (int x = 0; x < staticSize; x++)
            {
                int v = Mathf.Clamp(rowBase + Random.Range(-40, 40), 0, 255);
                byte b = (byte)v;
                pixels[y * staticSize + x] = new Color32(b, b, b, 255);
            }
        }
        staticTex.SetPixels32(pixels);
        staticTex.Apply();
    }

    // === 창고(CAM02) 전용 화면 (거의 검은 바탕 + 드문드문 먼지 점) ===
    void ShowStorageStatic()
    {
        storageTimer += Time.deltaTime;
        if (storageTimer >= storageInterval)
        {
            GenerateStorageStatic();
            storageTimer = 0f;
        }
        monitorMat.mainTexture = storageTex;
    }

    void GenerateStorageStatic()
    {
        for (int i = 0; i < storagePixels.Length; i++)
        {
            int v = Random.Range(storageBaseMin, storageBaseMax + 1);          // 바탕: 거의 검정
            if (Random.value < storageSpeckChance)
                v = Random.Range(storageSpeckMin, storageSpeckMax + 1);        // 가끔 먼지 점
            byte b = (byte)Mathf.Clamp(v, 0, 255);
            storagePixels[i] = new Color32(b, b, b, 255);
        }
        storageTex.SetPixels32(storagePixels);
        storageTex.Apply();
    }

    // 전기 나감 (방전 암전 / 배선 고장): 모니터 꺼짐 (검은 화면 + 방 버튼 숨김)
    public void PowerOff()
    {
        poweredOff = true;
        UpdateLabels();   // 꺼진 화면엔 글자도 없음
        if (monitorMat != null) monitorMat.mainTexture = Texture2D.blackTexture;
        if (buttonGroup != null)
        {
            buttonGroup.alpha = 0f;
            buttonGroup.interactable = false;
            buttonGroup.blocksRaycasts = false;
        }
    }

    // 전기 복구 (배선 고장 수리): 꺼진 상태(Off)부터 다시 — CCTV 올리면 전환 스태틱부터 정상 작동
    public void PowerOn()
    {
        poweredOff = false;
        state = State.Off;
        ApplyButtonState();
    }

    // 지금 플레이어가 CCTV로 이 방을 "보고(듣고) 있나" — 연호 창고 부스럭 소리 판정용 (구현노트 §15.24)
    //   CCTV 켜짐 + 방 영상 상태(Active, 전환 스태틱 아님) + 그 방 + 카메라 고장 아님 + 전기 들어옴
    public bool IsShowingRoom(int room)
    {
        if (poweredOff) return false;
        if (cctv == null || !cctv.isCameraDown) return false;
        if (state != State.Active || currentRoom != room) return false;
        if (cameraSystem != null && cameraSystem.IsCameraBroken()) return false;
        return true;
    }

    public void RingBellCurrentRoom()
    {
        if (yeonho != null)
            yeonho.RingBell(currentRoom);
    }
}