# CLAUDE.md — 독서실 경비 (DokSeoSil_Horror) 프로젝트 인수인계

> 이 문서는 웹 Claude와 준현(mikeminyoon)이 여러 세션에 걸쳐 만든 프로젝트를,
> Claude Code가 **맥락 손실 없이 이어받기 위한** 완전 인수인계서다.
> "이전 Claude를 그대로 옮긴다"는 목적으로 작성됨. 처음 읽고 이 프로젝트의
> 설계 철학·완성 시스템·코드 구조·함정·남은 작업·협업 방식을 전부 파악할 것.
>
> **마지막 갱신: 2026-12-24** (Claude Code 세션 — 12-24: ⭐첫 3·4·5일차 플레이 테스트 → 밸런스 조정(3일차 현승 12시부터, 연호 창문앞 밤별 10/9/7.6초, 현우 더 자주, 현승 R3 0.3/0.4/0.5) + 현승 문워크 수정(`LateUpdate`) + 할 일에 CCTV UI — §15.49. 이전: 2026-12-18 — 12-09~18: ⭐연호 3D 점프스케어 3종 완료(관리실 안 = 갑툭튀·정면 구역 `popToFrontZone` / 빼꼼 = 덮치기 / 방전 = 프레디 1식 검은 배경 갑툭튀 — 영상 방식도 만들었지만 유저가 3D로 확정), 액터 ⋮ 테스트도 즉사면 GAME OVER — §15.48. **다음 = 김욱 점프스케어(유저 모델링 준비 중)** → 그러면 귀신 점프스케어 전부 끝. 이전: 2026-12-09 — 12-08: 현우 1시부터, ⭐현승 3D 점프스케어 3종(창문·환풍구·퍼펫 즉사 = 창문 앞 달리기 → 환풍구식 덮침), 점프스케어 0.33초 렉 = ⋮ 메뉴(편집기) 탓으로 확인(게임엔 렉 없음, 숨기기는 그리기만 끄기로 바꿈) — §15.45~46 / 12-09: ⭐연호 리깅 모델 + 방별 자세(지도 각 방 Pose·창문앞·빼꼼) + 미리보기·키 지우기·모델 위치 정리 도구 — §15.47. **다음 = 연호 3D 점프스케어**(즉사 상황별 덮치는 곳부터 정하기). 이전: 2026-12-05 — 3D 점프스케어 2단계(준영 점프 덮치기·윤석 프레디 1식 갑툭튀, 즉사 끝 = 하얗게 → 스태틱 영상 → GAME OVER) + 패널 보던 중 정전 + ⭐현승 리깅 모델·위치별 자세(`nodePoses`, 관리실 환풍구 Vent 자세), 걷기 방향 보정 `walkYawOffset`, 지점 높이 ⋮ "자세 미리보기"로 맞춤 — 구현노트 §15.43~44. **다음 = 현승 점프스케어**(STRIKE1 색 반전 / STRIKE2 퍼펫 즉사 하얗게 → 스태틱 영상). 이전: 2026-12-03 — 새 맵 첫 플레이(3·4일차) 분석 → 연호 3일차 1시 시작·5일차 AI 12·김욱 4·5일차 -1(유저, Inspector), 탁상등 = 방전 표시(코드 없음), 비상 종 모델(Blender), 6시·GAME OVER 화면 소리 전체 멈춤(사이렌 계속 버그) — 구현노트 §15.42. 이전: 2026-12-02 — ⭐맵 확장: 윗복도(CAM7)·로비(CAM8) 추가, **방 번호를 CAM 번호대로 전부 다시 매김**(roomFeeds = CAM 번호 − 1), 연호 지도 8방·로비 출발, 현승 루트 새로(화장실 더 자주), 김욱 8칸 자동 — 구현노트 §15.40 / 씬 적용 확인 완료. + **CCTV 카메라 좌우 회전 `CctvPan`**(씬: CAM5·6·8, 김욱은 그 자리에 — 유저) + 배터리 글자 `Battery: n%` — §15.41. 이전: 2026-12-01 — 3D 점프스케어 1단계(현우: 고개 휙 → 날아옴 + FOV 당김 → 원작 팬텀식 색 반전 잔상 = 화면 전환, 연쇄 갑툭튀 대기열), 창고 통로 환풍구 덮개, CCTV 오류 글자 깜빡임·AUDIO ONLY. 이전: 2026-11-30 — 창고런 2단계 윤석 완료, 스파크 조명 랜덤, Blender 연동 + 전기실 모델(주름관 13·큰 장비 6·빨간 램프 패널 정전 연동·천장 등). 이전: 2026-11-27 — 현우 스택 후폭풍 + 배선 고장 임시판, 환풍구 불빛에만 보임 + "등 뒤로" 갑툭튀, CCTV UI World 캔버스, 환풍구 자리 관리 + 현승 R3, 현우 1스택 시계 분 고장, 창고런 1단계(전기실 브레이커), 윤진 삭제·창고런 = 전기실만, 5시 배선 컷오프, ⭐연호 원작식 갈아엎기 — 종 = 옆방 유인 + 방 지도 + 창문/빼꼼/관리실 안, 창문앞 복도 조명 깜빡 + 실루엣).
> 설계 결정 원문은 **구현노트 §15**(11-24: §15.1~11 / 11-25: §15.12~17 / 11-26: §15.18~24 / 11-27: §15.25~27)에 있다.

---

## 0. 가장 먼저 — 이 프로젝트가 뭔가

**FNAF(Five Nights at Freddy's) 스타일 호러 생존 게임.** 한국 독서실(불타 폐허가 된 5일 밤 경비)을 배경으로, 실제 친구들을 3D 스캔해 귀신으로 등장시킨 헌정 게임(친구들 허락받음). 플레이어는 관리실에 앉아 CCTV·창문·환풍구 셔터·오디오(종)·전력으로 밤을 버틴다.

- **엔진:** Unity URP (Unreal 대신 개발 속도/친숙도로 선택)
- **개발 환경:** MacBook Air M2, VS Code
- **Blender 연동 (2026-11-30):** Blender 5.3 + `blender-mcp`(커뮤니티 제작) — Claude Code에 로컬 MCP로 등록(`claude mcp add blender -- uvx blender-mcp`, 이 프로젝트 전용). 쓰려면 Blender에서 BlenderMCP 탭의 서버를 켜둔 채 새 세션. 간단한 3D 모델(소품·회색 박스)은 이걸로 직접 제작.
  - **저장 규칙:** `.blend` 원본·생성 스크립트 = 프로젝트 루트 `BlenderSources/`(Assets 밖 → Unity가 안 건드림, `.blend`는 git-lfs) / 게임용 FBX = `Assets/Models/<장소>/` / 공용 머티리얼 = `Assets/Models/<장소>/Materials/`. FBX `.meta`에 머티리얼 연결(externalObjects)을 미리 써서 넣음 → Unity에서 따로 연결할 필요 없음. 내보내기: 원점 = 바닥, 실제 크기(1 = 1m), Forward -Z / Up Y + Apply Transform(Unity에서 회전 0·크기 1).
  - **전기실 주름관 (11-30):** `BlenderSources/ElectricRoom_Conduits.blend` + `conduit_gen.py`(경로 점 + 굵기 → 주름관·금속 커프·벽 클램프) + `build_conduits.py`(세트 13종). FBX 13개 = `Assets/Models/ElectricRoom/Conduits/` — Hang(S자)·Loop(U자)·Wall(벽+클램프) × Thin 3.5/Mid 7/Thick 11cm + Bundle_3·5 + Curtain_01·02(폭 1.5m 덩어리). 머티리얼 3개 Conduit_Rubber/Metal/Inner. 높이는 천장 3.3m 기준, 벽 모델은 벽 = 모델 뒤(-Z), 방 안쪽 = +Z. (가져오기 배율 1 — 유저가 씬에서 일부를 0.85 등으로 줄여 배치함)
  - **전기실 큰 장비 (11-30):** `BlenderSources/ElectricRoom_Equipment.blend` + `equip_gen.py`(박스·원통·스티커 조립) + `build_equipment.py` + `make_decals.py`(한글 스티커 아틀라스 — `uv run --with pillow`로 실행, 애플 SD 산돌고딕 Neo). FBX 6개 = `Assets/Models/ElectricRoom/Equipment/` — ControlCabinet(바닥, 원점 = 바닥) / JunctionBox·JunctionBox_Piped·ControlPanel·BreakerPanel(장식)·AccessPanel(벽, 원점 = 뒷면 한가운데). ⭐ **유저 결정: 가져오기 배율 0.85**(.meta `globalScale`, Blender에선 실제 크기로 만듦) → Scale 1로 놓으면 실제의 0.85배. 머티리얼 7개 `Elec_*`(LampGreen/Red·Display는 발광), 스티커 아틀라스 `Textures/ElecDecals.png`. 표지는 한국식(유저 결정). 움직이는 부품 분리 안 함(유저 — 어차피 안 보임). 남은 것: 작은 장치(계기·밸브·스위치·단말기·표시등·환풍기)·구조물(케이블 트레이·금속관·클램프·받침대·표지판 2종).
  - **관리실 퓨즈함 + 전선 (12-01, 구현노트 §15.35):** `Office_Props.blend` + `office_gen.py` + `build_office.py` + `make_hazard.py`. FBX = `Assets/Models/Office/Props/`(배율 0.85) — `Office_FusePanel`(자식 Fuse_1~3, **`FuseIndicator.cs`를 붙이면 현우 스택마다 하나씩 사라짐**) + 전선 11종(Drop·Run·Sag·Bundle·Dangle + 12-01 추가 Loop·DanglePair·SagBundle·CeilingRun·Corner·FloorCoil). 원점: 벽 모델 = 뒷면/벽, 천장 모델 = 천장 점. **흔들림 = `CableSway.cs`**(Pendulum: Loop·Dangle·DanglePair / Swing: Sag·SagBundle, §15.36) — 흔드는 전선은 Static 금지. **스파크 = `SparkBurst.cs`**(빈 오브젝트에 붙이면 파티클 자동 생성, `autoLoop`로 혼자 지지직 + `flashLight`, 재질 `Resources/Effects/Spark_Additive`, §15.37).
  - **비상 종 (12-03, 구현노트 §15.42 — 12-04 PS2 스타일 로우폴리로 다시: 10각 버튼·각진 돔·스무딩 끔):** `build_bell.py`(+ `office_gen.py` 재질 `Bell_BlackPlastic`·`Bell_Red`) → `Office_Props.blend`, FBX `Assets/Models/Office/Props/Office_EmergencyBell.fbx`(배율 0.85) — 유저 레퍼런스(덮개 달린 빨간 버튼 상자)에서 덮개만 뺌. 원점 = 바닥 가운데, 앞 = Unity +Z, **빨간 버튼 = 자식 `Bell_Button`**(원점 = 눌리는 축). 클릭은 여전히 `EmergencyBellWorldCanvas` 버튼.
  - **빨간 램프 패널 + 천장 등 (11-30, 구현노트 §15.29):** `build_props.py` → `Elec_LampPanel`(바닥에 섬, 원점 = 바닥) + **`BreakerStatusLamps.cs`를 모델에 붙임**: 정전 중 빨강 깜빡 / 다 고치면 초록(`Panel_Lamp` 재질 칸만 MaterialPropertyBlock으로). Bloom·빨간 조명은 Phase 8. `Elec_CeilingLight_Long/Short` = 꺼진 장식 등(원점 = 천장 붙는 점), 전기실만.
- **작업 언어:** 반드시 **한국어**
- **레포:** https://github.com/mikeminyoon/DokSeoSil_Horror.git (private, git-lfs, 세션 끝마다 commit/push)
- **레퍼런스:** FNAF 1(문/전력), FNAF 2(퍼펫 — 오디오 방치 즉사 느낌), FNAF 3(스프링트랩=엔진A, 오디오 유인, 시스템 리셋, 카메라 에러), Sister Location(브레이커 룸)

### 핵심 개발 철학 (반드시 지킬 것)
1. **메커니즘 먼저, 그래픽은 맨 나중(Phase 8).** 회색 박스로 로직부터 검증. 애니메이션·조명·사운드·저해상도 필터·맵 디테일은 전부 Phase 8.
2. **설계 → 말로 알고리즘 확인 → 유저 이해 확인 → 그다음 코드.** 절대 코드부터 던지지 말 것.
3. **코드는 한글 주석 + 작게 쪼개서.** 통파일 교체를 선호(부분 수정은 유저가 헷갈려함).
4. **문서 우선.** 기획/귀신 행동 관련 제안은 **반드시 기획서·구현노트 먼저 확인 후** 말할 것. 추측으로 답하다 여러 번 틀렸고(창고런·준영 즉사 여부 등) 유저가 교정했다. 문서가 진실의 원천. **단 문서끼리, 문서와 코드가 어긋날 때가 있음**(예: 종 규칙 — 구현노트 §11 vs 코드). 어긋나면 추측하지 말고 유저에게 어느 쪽이 현행인지 물을 것.
5. **모듈화.** 한 파일에 다 넣지 말고 기능별 분리.
6. **최적화 고려.** (특히 Debug.Log 폭주 주의 — 아래 함정 참고)
7. **많은 부분을 수정해야 하면 반드시 유저에게 먼저 물을 것.** 요청이 불명확하면 실행 말고 이해부터 확인.
8. **한 일은 정확히 보고.** 커밋/푸시는 명령 결과를 확인한 뒤에만 "했다"고 말할 것(2026-11-24에 실행 안 한 커밋을 했다고 말한 사고 있었음).

---

## 1. 유저(준현)에 대해 — 협업 방식

- **강력한 독자적 설계 직관.** 시스템의 빈틈을 스스로 잘 찾아냄: 타이머 충돌, 시야 회전 사각, 방심 찌르기, "빼꼼은 벗어날 수 없다", "창문앞부터가 대치다", CCTV ON/OFF 상충이 겹침의 진짜 축, 비상 종 아이디어, "연호가 앞에 있는지 몰라야 짜릿하다" 등 — 전부 유저가 먼저 지적. **단순 검증자가 아니라 대등한 협업자로 대하고, 비판적으로 함께 사고할 것.**
- "간 줄 알았는데 사실 있었다" 류의 **심리전·불확실성을 매우 중시.** 플레이어 친화적 장치(예: 연호 도착 시 CCTV 강제 다운)는 "너무 친절하다"며 거절함.
- 직접 플레이해보고 수치를 조정함(예: 연호 창문앞 시간 6초 → 약 12초). 씬의 Inspector 값이 문서 값과 다르면 의도된 조정일 수 있으니 바로 되돌리지 말 것.
- 짧고 집중된 세션을 선호. 논리적 milestone에서 끝내고 git commit.
- **에디터 세팅(Inspector 값, 노드 배치, roomFeeds 순서 등)은 코드에 없어서 웹 Claude가 반복해서 되물었고 유저가 답답해했다.** → Claude Code는 `Assets/Scenes/MainGame.unity`(YAML, 11-30에 Main → MainGame으로 이름 바뀜)를 직접 grep해서 확인할 것. 참조 필드가 비었는지(`{fileID: 0}` 또는 줄 자체가 없음), 버튼 OnClick이 뭘 부르는지(`m_MethodName`) 다 씬 파일에 있음.

---

## 2. 맵 / 시야 / 방 구조 (씬 세팅 — 코드에 안 나옴, 중요)

### roomFeeds 배열 순서 (MonitorDisplay의 Texture[] — 12-02 맵 확장 때 유저가 CAM 번호대로 다시 매김, 구현노트 §15.40)
```
[0] 세로복도(CAM1)  [1] 창고(CAM2)    [2] 가로복도(CAM3)  [3] 화장실(CAM4)
[4] 공부방1(CAM5)   [5] 공부방2(CAM6) [6] 윗복도(CAM7)    [7] 로비(CAM8)
```
**방 번호 = CAM 번호 − 1** (연호 지도·김욱 자리·모니터 버튼 인자 전부 이 번호). CCTV 8개. **CAM02(창고, `storageRoomIndex` 1)는 항상 화면 없음**(소리만 — 소리는 Phase 8).
맵(유저 그림): 관리실 창문 — 세로복도 — 가로복도(공부방1·2 아래 문, 창고 문, 끝에 화장실 = 막다른 방) / 창고 = 가로복도 문 + 세로복도 뒷문 / 공부방1·2 = 문 2개(가로복도 + 윗복도) / 윗복도 = 공부방1·2·로비, 오른쪽 끝 건물 입구 / 로비 = 윗복도에만. 전기실은 창고 옆(CCTV 없음). ⚠️ 11-30 이전 번호(0 공부방1 … 6 창고)는 옛것.

### 시야 4구역 (ViewController, zoneAngles ≈ {-60, 0, 60, 180})
- **왼쪽(zone 0):** 리셋 패널 (오디오/카메라 리셋, 전체 리셋 — 환기는 나중)
- **가운데(zone 1):** 컴퓨터(CCTV + 종 버튼) / CCTV 내리면 정면 **창문**(육안 실루엣 확인) + 창문 옆 벽 **비상 종**(World 버튼)
- **오른쪽(zone 2):** 환풍구 + 셔터 + 불빛 버튼 (현우 대응)
- **후면(zone 3):** 창고 통로 ("뒤돌아보기" 버튼, 정전 시에만 진입 — 미구현)
- **한 번에 한 구역만.**
- ⭐ **화면 전환의 정의 (ScreenTransitionDetector 코드 기준):** **CCTV 올림/내림 + 리셋 패널 열기/닫기**만 전환. **시야 회전은 전환 아님**(부드러운 연속). 환기 오류 등은 `ForceTransition()`으로 강제 전환. → 환풍구 보다가 고개 돌려 창문 보는 건 안전, 패널에서 나오는 건 위험.
- **구역별 미세추적(microYaw/microPitch) 값을 배열로 다르게** 줌: 왼12/가운데15/환풍구5/후면10. 환풍구를 낮춘 건 셔터 버튼 클릭 안정 위해. **가운데는 낮출 수 없음 — 현승 창문 응시 대응 때문.** (비상 종 World 버튼 클릭은 UIRayCamera로 해결함)

### Script Execution Order
ViewController 100 → CCTV 200 → Panel 300. (GameManager는 기본 순서지만 `Instance`를 Awake에서 세팅하므로 다른 스크립트 Start에서 안전하게 읽힘)

---

## 3. 귀신 로스터 & 위협 매트릭스 (6마리 — 윤진 삭제, 2026-11-26)

> ⚠️ **이름 스왑 이력:** 과거 문서에서 윤진↔현우의 역할 이름표가 뒤바뀌어, 3개 문서에 sed 스왑 적용함. **현재 확정:**
> - **현우 = 환풍구/셔터/3스택 정전** (코드 Hyunwoo.cs)
> - **윤진 = 창고/Ballora 청각 스텔스/창고런** (코드 없음) → ⚠️ **2026-11-26 유저 결정으로 게임에서 완전 삭제**(구현노트 §15.23). 창고런은 전기실(윤석)만.
> 준영·연호·현승·김욱·윤석은 이름 안 바뀜. 프로젝트 문서는 스왑본으로 교체 완료(유저 확인).

| 귀신 | 위치 | 대응 | 결과 | 등장 | 엔진 |
|---|---|---|---|---|---|
| **현승** | 창문 | 육안 응시 | 비즉사(오디오 고장)→방치 시 **즉사**(퍼펫). 1일차는 고장 없음 | 1일~ | B |
| **현우** | 환풍구 | 셔터+라이트 | 비즉사(스택)→3스택 **정전** | 2일~ | B |
| **연호** | 창문(정면) | **종 = 옆방 유인**(CCTV, 원작 오디오) / 최후엔 비상 종(어디서든 → 처음으로, 빼꼼 전까지) | **즉사**(빼꼼에서 올렸다 못 막음 / 관리실 안에서 내림 / 시야 상실) | 2일 맛보기/3일 정식/5일 AI16 | **A** |
| **김욱** | 환풍구 CAM | 카메라에서 벗어나기 | 비즉사(환기 오류) | 3일~ | - |
| **준영** | 관리실 구석 | 카메라 켜기(김욱 반대) | 비즉사(환기 오류), 밤 1회 | 3일~ | - |
| **윤석** | 전기실 | 스파크·달래기 | 즉사(창고런 — 유저: 죽을 수 있게) | 4일~ (3일차 첫 창고런은 브레이커만 + 윤석은 뒤에 서 있기만, 자세한 건 창고런 때) | - |

### ⭐ 겹침의 진짜 축 = CCTV ON/OFF 상충 (위치가 아니라)
- **켜야:** 연호 종, 준영 없애기(어느 CAM이든 CCTV를 다 켜면 됨)
- **꺼야:** 김욱 안전(보면 위험), 현승 창문 육안 응시, (CCTV 과사용 = 카메라 에러 확률)
- 이게 매 순간 "CCTV 켤까 말까" 판단 = 겹침의 핵심 저글링.
- **창고런(윤석)은 정전 freeze라 다른 위협과 격리** → 동시 위협 실질 5마리.
- **즉사는 연호 하나(5마리 중)** → 우선순위 단순(연호 최우선). "연호만 확실히 막으면 나머진 좀 당해도 생존."
- 5일 = 전원 풀가동(제한 안 함). 후반 카오스는 "연호 우선 + 나머지 관리"로 풀림 = 공정.

### 준영 vs 김욱 = CCTV 정반대 (동시 등장 시 딜레마)
준영=CAM 켜야 사라짐 / 김욱=CAM 벗어나야 안전. 둘 다 3일~. 동시 빈도는 AI 곡선으로 조절해 억울하지 않게.

---

## 4. 완성된 시스템 & 코드 (파일별)

> 모든 코드는 씬의 해당 오브젝트에 부착. 아래는 각 스크립트의 역할·핵심 로직·주의점.
> ⭐ **밤 숫자 규칙:** 밤 숫자는 `GameManager.currentNight` 한 곳에만 있다. 다른 스크립트는 **자기 currentNight 필드를 만들지 말고 `GameManager.Night`를 읽을 것.** 테스트할 밤은 GameManager Inspector에서만 바꿈.
> ⭐ **밤별 값 규칙 (구현노트 §15.15):** 밤별 값은 `[0]` 안 쓰는 칸 + `[1]~[5]` 배열, 꺼낼 땐 **`GameManager.ByNight(배열)`만**, 시간대는 **`GameManager.Hour`(0~6, 12시=0)**만. **AI 0 = 비활성**(등장 날짜 칸을 따로 두지 않음). 귀신마다 `testAiOverride`(-1 = 끔)로 밤 상관없이 테스트. 새 귀신·시스템도 이 규칙을 따를 것.
> ⭐ **시간대 규칙 (구현노트 §15.31):** "몇 시부터 나오나" = `startHourByNight`(밤별 시작 시각) + `GameManager.HasStarted()`, "밤이 깊을수록 세짐" = `aiAddByHour`(인덱스 = 시 0~6) + `GameManager.ByHour()`. 귀신 `AI` 속성 = 밤별 AI + 가산, 시작 전 0. 허공 대기처럼 AI와 무관하게 흐르는 건 따로 막을 것(현승처럼). 테스트: 에디터 **F5 = 1시간 건너뛰기**.

### 4.1 현승 (Hyunsoong.cs) — COMPLETE, 엔진B
- 루트 R1/R2/R4/R1'(로비 잠복)/R3(환풍구) + **허공 등장 노드**(fixedNodeCount=3, fixedNodeWaits 배열 [허공10~30, 착석10~20, 기립3~7]). 노드0(허공)은 스태틱 X, index>0만. `fixedNodeCount` = 앞에서 몇 노드를 고정 랜덤 시간으로 기다릴지(그 뒤는 엔진B, 후퇴도 이 구간으론 안 감). ⚠️ 씬 값이 2로 남아 있었음(허공 노드 추가 때 안 바뀐 흔적, §15.21) — 3으로 맞추라고 안내함.
- 루트 해금은 `GameManager.Night`: 1밤 R1 / 2밤~ +R2·R4 / 3밤~ +R1'.
- **12-02 새 맵 루트(§15.40 — 유저 "화장실 더 자주"):** R1 공부방1→가로복도→화장실→화장실 안→가로복도→세로복도→창문 / R2 공부방1→윗복도→공부방2→(R1과 같이 화장실 들름) / R3 공부방1→윗복도→공부방2→환풍구→화장실 안→관리실 환풍구 / R4 가로복도→창고→뒷문 세로복도 / R1' 윗복도→로비 잠복→윗복도→공부방2→가로복도→세로복도. 씬에 채우기 = Hyunsoong ⋮ **"새 맵(12-02)으로 루트 채우기"**(HS_Movepoint 노드를 이름으로, 윗복도 노드는 이름에 Upper).
- **R3 환풍구 루트 (구현노트 §15.21):** 루트 고를 때 `r3ChanceByNight` {0,0,0,0.15,…} 주사위 먼저(3밤~ 15%). 노드 [허공, 착석, 기립, 공부방2, 환풍구(CAM), 화장실 = **R1과 같은 `Hs_Bathroom_Inside`**, 관리실 환풍구]. 마지막 노드 = 관리실 환풍구 → **현우처럼 셔터 판정 A**(숫자는 `vent*` 필드로 따로) → 못 막으면 창문과 같은 armed → STRIKE1. 불빛에만 보임(`VentLightReveal` 자동). 환풍구가 막혔으면(`VentOccupancy`) **기다리지 않고 창문으로 돌아감**(R1 뒷부분으로 갈아탐). 테스트 `testR3ChanceOverride`.
- **STRIKE1 캐스케이드 = 완료**(유저 확인, §15.21): 잔상식, 따로 잠그지 않음 — 행동상세 §1.4의 "~10초 잠금"은 옛 내용.
- 밤별: `aiByNight` {0,3,5,8,11,14}, `cycleTimeByNight` {0,8,7,6,5,4}(기획서), `walkPathTimeByNight` 8초(유저, 밤별 차이는 미정). **1일차 확정 출현:** 3시까지 창문에 안 왔으면 창문으로 보냄(`guaranteeNight/Hour`).
- 엔진B(cycleTime마다 rand<aiLevel 전진) + 행동 굴림(85/10/5) + 창문 워크패스 + GazeBox.
- **STRIKE1**(비즉사, 오디오 고장 — 1일차는 점프스케어만) → **STRIKE2**(즉사, 퍼펫 — AudioSystem이 방치 32초 후 호출). STRIKE2에서 `GameManager.GameOver("현승퍼펫")` + `jumpscare.PlayGameOver()`.
- **armed 발동 = 둘 중 먼저 오는 쪽** (§14 원안 "자동만"을 유저가 변경, 구현노트 §15.10): ① 화면 전환 시 즉시(HandleScreenTransition 구독 유지) ② 안 해도 `armedAutoDelay` 5초 뒤 자동. CCTV/패널 보고 있었으면 jumpscare.Play()가 강제로 닫음. **연호 캐스케이드(§15.24 이후):** 잔상 = 시야 상실 → 연호가 빼꼼·관리실 안이면 잔상 끝나고 이어서 즉사(창문앞이면 상관없음 — 예전엔 빼꼼으로 넘어갔음).
- 창고 노드 도착 시 "와장창" 로그 — 소리는 Phase 8.
- **리깅 모델 + 위치별 자세(12-05, §15.44):** 씬 `Students/HyunSoong` = 믹사모 리깅 모델 + Animator `HyunSoong.controller`(1프레임 자세 상태 Sit·Stand1·Stand2·Bathroom·UpCoridor·VentHang·SitLobby·CoridorDown·Vent(관리실 환풍구 `HW_VEnt` — 현우와 같이 쓰는 지점이라 높이는 Vent.anim에서) + 걷기 Walk). **`nodePoses`(지점 → 상태 이름)**로 도착할 때 `Animator.Play`, 없으면 `defaultPose`, 워크패스 동안 `walkPose`(+ `faceWalkDirection` 걷는 방향 보기, `walkYawOffset` -32° = 걷기 애니 엉덩이 틀어짐 보정). ⋮ "위치별 자세 목록 채우기". ⚠️ 지점 높이가 옛 캡슐 기준(모델 원점 = 발이라 뜨거나 묻힘) → ⋮ **"자세 미리보기: 다음 지점 / 지금 자리를 이 지점에 저장 / 끝"**(편집 모드)으로 맞춤.
- **3D 점프스케어(12-08, §15.45):** STRIKE1 = 덮친 곳별로 `windowJumpscare`(Ghost Id `Hyunsoong_Window`) / `ventJumpscare`(`Hyunsoong_Vent`, R3 관리실 환풍구) — 비즉사라 Lethal은 코드가 끔, 없으면 빨간 화면. STRIKE2 = 퍼펫 `puppetJumpscare`(`Hyunsoong_Puppet`, 다른 모습 — Lethal은 코드가 켬): 게임 속 현승 허공 + 시계 멈춤 → **퍼펫이 창문 워크패스 길(창문 시작 → 끝)을 달려 지나감** → **환풍구식으로**(기본 상태 `VentjumpScare`, 자리 = 환풍구용과 같게)(`puppetRunState` "Run" In Place, `puppetRunSpeed`, 조작 그대로) → 덮침 → 하얗게 → 스태틱 → GAME OVER(`ExpectLethal`로 달리는 동안 GAME OVER 안 뜸). ⋮ "테스트: STRIKE2 (퍼펫 즉사)". ⚠️ 복사본마다 **컨트롤러 따로**(기본 상태 애니를 트니까). 복사본 3개여도 메시·텍스처는 공유라 용량 그대로.

### 4.2 현우 (Hyunwoo.cs) — COMPLETE 완전체, 엔진B + 판정 A + 모델/애니
- 환풍구 루트 노드 [허공, 공부방2 앉음, 환풍구 매달림, 화장실, 관리실 입구]. 스태틱은 index 1·2·3에서만(화장실=사라지는 순간).
- **관리실 환풍구(노드 4, `roomVentNode`)는 불빛에만 보임**(`VentLightReveal`, 자동으로 붙음) — 셔터가 닫혀 가리면(`ShutterController.IsCoveringVent`) 불빛 켜도 안 보임. 도착은 플레이어가 불빛으로 보고 있으면 **끄는 순간**으로 미룸. 5시 퇴장도 같음. 화장실 → 환풍구 이동에도 CCTV 지직. (구현노트 §15.19)
- **환풍구 자리 관리 `VentOccupancy.cs` (구현노트 §15.21, 유저 제안):** 관리실 환풍구는 **한 번에 한 귀신**(`IsVentUsing`). 쓰는 중 = 들어오기로 한 순간(불빛 대기 포함) ~ 사건 끝(격퇴/STRIKE1/갑툭튀/퇴장), **현우 "등 뒤로"도 쓰는 중**. 막히면 현우 = 화장실에서 대기 / 현승 = 창문으로 돌아감. 우선순위 `ventPriority` 현우 2 > 현승 1 — **현우 먼저**(유저): 현승이 쓰는 중에 현우가 오면 현승이 **armed 전까지는 비켜주고 창문으로**(`ShouldYield`, 환풍구 안이면 플레이어가 못 볼 때만). armed면 STRIKE1 그대로. **비운 뒤 `freeGap` 7초**(유저 — 쿵쿵 소리 자리). `TryEnter(귀신, 우선순위, 기다릴지)` / `Release(귀신)`(아무 때나 불러도 안전). 씬에 없으면 자동 생성. 새 환풍구 귀신도 이걸 쓸 것.
- **허공 대기 밤별 배율 `voidWaitScaleByNight`** {0,1,1,0.7,0.45,0.3} × 씬 `fixedNodeWaits[0]`(30~150초, 유저 조정 — 예전 101~164) — 후반일수록 자주 옴.
- **셔터 판정 A** (상태 enum: Moving → AtEntrance → Armed → Behind):
  - **관리실 환풍구 노드 도착 = 즉시 판정 시작**(2026-11-26 수정 — 예전엔 도착 후 주사위 한 번 더 통과해야 시작돼서 그동안 셔터가 무의미했음) → `infiltrationTimer`(침투, 셔터 열린 동안 참, limit 15s) / `holdTimer`(유지, 셔터 닫힌 동안, holdRequired 5s).
  - 셔터 닫고 5초 유지 → **격퇴(Repel)** / 초당 1/10 조기 이탈 굴림.
  - 셔터 열면 holdTimer 리셋 + 침투 재개. 침투 만료 → **BecomeArmed**.
  - **armed:** 아직 환풍구에 있음(셔터 소용없음, 고개 돌려도 안 당함). **화면 전환 또는 `comeBehindTime` 6초**(옛 armedGrace, FormerlySerializedAs) → **Behind(등 뒤로 = 환풍구에서 사라짐)**.
  - **Behind:** 시야 구역이 **환풍구 말고 다른 곳으로 바뀌는 순간** 갑툭튀 → GetHit(스택+1). 환풍구 쪽으로 돌리는 건 안전. `behindAttackTime`(0 = 끔, 유저 설계대로) 켜면 고개 안 돌려도 N초 뒤 갑툭튀.
  - **격퇴와 등 뒤로가 똑같이 보임**(빈 환풍구) = 심리전 — 유저 설계.
- 밤별 `aiByNight` {0,0,5,6,10,13} (1일 비활성). **시작 1시**(12-08 유저 — 씬 `startHourByNight` 전부 1, 1시 전엔 허공 타이머도 안 흐름 → 첫 등장만 늦어짐, §15.45). **5시 퇴장**(`leaveHour`, 이동 중일 때 허공으로). **2일차는 스택 대신 배터리 -15**(`stackFromNight` 3, `earlyNightBatteryCost`).
- **stackCount 후폭풍 (3일차~, 구현노트 §15.18 → 12-01 §15.35):** **스택마다 관리실 퓨즈함 퓨즈 1개씩 사라짐**(`FuseIndicator`, 복구해도 안 돌아옴) / 1 = ~~관리실 조명 깜빡~~(12-01 뺌 — 연호 창문 깜빡임과 헷갈림) / 2 = 조명 나감 / 3 = **배선 고장**(`WiringFailure`, 밤당 1회). 조명은 **단계식**(2가 1을 덮어씀). **+ 1스택부터 시계 분 고장**(쌓이는 효과 — 2스택에도 남음, 배선 복구 때 수리, §15.22). 배선 고장 낸 뒤 또 당하면 배터리 -15(`stacksSpent`). **후폭풍을 잔상(jumpscare.Play)보다 먼저** 부름 — 순서 바꾸면 잔상 중 시야 회전 잠금이 풀림.
- 2스택 효과는 원래 "CCTV 노이즈"였으나 카메라 에러와 겹쳐서 **"조명 나감"으로 변경됨**(구현노트 §12.2). **환풍구 불빛은 배선 고장 때 말고는 안 건드림**(유저 결정 — §12.2의 "불빛 확인 방해"는 안 함).
- 테스트: 플레이 중 Inspector에서 `stackCount`를 0/1/2로 놓고 한 번 당하면 다음 단계 효과가 나옴.
- **Animator PoseNode(Integer)**: 1=Sit, 2=Hanging, 4=InVent(크롤링 변형). AnyState 전환, MoveToNode에서 `SetInteger("PoseNode", index)`.
- 모델: Meshy AI 생성 → 텍스처(URP/Lit, Base Map) → Mixamo 크롤링 포즈 변형(InVent). 캡슐 제거, 모델에 스크립트 직접 부착. **로직/실루엣 통합**.
- 참조: monitor, shutter(isShutterClosed 읽기), viewController(currentZone), jumpscare, animator.

### 4.3 셔터 (ShutterController.cs) — COMPLETE
- 오른쪽 구역(ventZone=2) UI 버튼 토글(closedPos/openPos Lerp, `isShutterClosed` public).
- 라이트 홀드(EventTrigger PointerDown→LightOn / Up→LightOff, ventLight Spot, **배터리 무관 — 유저 결정, 소모 넣지 말 것**). **환풍구 구역 벗어나면 자동으로 꺼짐** → "불빛 켜짐 = 환풍구 보고 있음"(현우가 이걸 믿고 도착·퇴장 판정). 환풍구 불빛은 배선 고장 때 말고는 다른 시스템이 건드리지 않음.
- **ForceLock()**: 점프스케어 시 버튼 숨김 + 라이트 끔.
- **shutterDrainRate**: 닫힌 동안 `BatteryManager.DrainPerSecond` (기본 2는 높음 → 1 권장).

### 4.4 카메라·패널·전환 스크립트
- **CCTVController.cs**: FNAF식 토글(마우스 하단 재진입으로 on/off). 가운데 구역(allowedZone=1)에서만 켜짐. `isCameraDown` public. **`isFullyIn`**: 카메라가 모니터 앞에 다 도착했나(isCameraDown은 켜는 순간 true라 따로 만듦, 준영이 씀). **`PlayerCamera`**: 플레이어 시점 카메라. **"현재 방" 개념 없음** — 위치/회전만 관리. 복귀는 **homeLocalPos**(Start에서 1회 고정). ForceCancel/CancelReturn 상호 처리.
- **PanelController.cs**: 동일하게 homeLocalPos 방식. 왼쪽 구역 가면 자동으로 패널 열림.
  - `ClosePanel()`(Exit 버튼): **오디오든 카메라든 리셋 중이면 못 나감**(손 묶임).
  - `ResetAll()`(전체 리셋 버튼): 오디오+카메라+환기 동시, `resetAllDuration` 8초.
  - **리셋은 한 번에 하나만**(원작 규칙): `IsBusy` = 아무 시스템이나 리셋 중. 진행 중이면 각 시스템 `StartReset()`·`ResetAll()`이 거절. `IsResettingAll` = 전체 리셋으로 시작한 리셋 진행 중(메뉴가 reboot all 옆에만 rebooting 표시).
  - 참조: audioSystem, cameraSystem, ventSystem — 비어 있으면 Start에서 자동으로 찾음(연결 누락으로 잠금·고장 화면이 조용히 안 된 적 있어서 바꿈).
- **ViewController.cs**: 4구역, 구역별 microYaw/microPitch 배열화, SuppressEdgeUntilRelease. `currentZone` public.
- **ScreenTransitionDetector.cs**: CCTV 올림/내림 + 패널 열기/닫기 → `OnScreenTransition` 이벤트(현승·현우 armed가 씀). `ForceTransition()`(환기 오류용 — `OnVisionLost`도 같이). 시야 회전은 전환 아님. **연호용(§15.24):** `PlayerIsUp`(CCTV 켬 또는 패널 엶) / `OnLowered`(올려진 상태 → 내려진 순간, 강제 포함) / `OnVisionLost`(강제 전환 = 시야 상실).

### 4.5 MonitorDisplay.cs — COMPLETE (현재 방 관리 = 여기)
- 상태 enum: Off / Switching / Active. **currentRoom**(지금 보는 방 인덱스, roomFeeds 기준).
- `SwitchRoom(idx)`(버튼 호출), `GhostMoveStatic()`(귀신 이동 시 스태틱), buttonGroup(CanvasGroup, 방 전환 버튼 묶음). **지직(Switching) 중에도 버튼 눌림**(12-01 유저 — 후반 시간 손해) → 누르면 그 방으로 바뀌고 지직 처음부터, 같은 방은 무시.
- **화면 글자(12-01, 유저가 TMP 만듦, 전부 CCTV 켜진 동안만):** `audioFailureLabel`(오디오 고장) / `cameraErrorLabel`(카메라 고장) / `ventErrorLabel`(환기 오류) — **이 셋은 깜빡임**(`labelBlinkOn/Off`) / `audioOnlyLabel`(창고 CAM02 + 카메라 고장 아님 + 전환 노이즈 끝난 뒤, 계속 켜짐). 비우면 이름(Audio Failure / Audio Only / Camera Failure / Vent Error)으로 자동. ⚠️ 배터리 글자를 복사해 만들어서 `BatteryDisplay`가 따라 붙어 있었음(글자가 배터리 %로 덮어써짐) → 시작 때 자동으로 끄고 경고.
- `RingBellCurrentRoom()` → `yeonho.RingBell(currentRoom)`. 종 버튼 OnClick → 이 함수.
- `IsShowingRoom(room)`: 지금 CCTV로 그 방을 보고(듣고) 있나 — CCTV 켜짐 + Active + 그 방 + 카메라 고장 아님 + 전기 들어옴. 연호 창고 부스럭 판정용.
- **좌우로 도는 카메라 (`CctvPan.cs`, 12-02 §15.41):** CCTV 카메라 오브젝트에 붙임(씬: CAM5·6·8 — 유저 의도, 각도 3~8°, 속도 1.3~2°/초). 씬 방향 = 가운데, 왼쪽 끝 → 멈춤 → 오른쪽 끝 → 멈춤 반복(`leftAngle`/`rightAngle`, `turnSpeed` 평균 °/초, `pauseTime` 3초, `randomStart`). 수평으로만 돎. 귀신 서 있는 자리는 끝에서 화면 밖으로 나갈 수 있음(원작식). `CctvPan.ForFeed(화면)` = 그 화면을 찍는 도는 카메라.
- **창고 CAM02(`storageRoomIndex`=1, 12-02 전엔 CAM07·6)는 Active여도 영상 대신 전용 화면** — 거의 검은 바탕 + 드문드문 먼지 점(`storageBase*`/`storageSpeck*`/`storageInterval`로 조절). 전환 스태틱·카메라 고장 스태틱(밝은 TV 노이즈)과 일부러 다르게 함(유저 요청).
- **카메라 고장(`cameraSystem.IsCameraBroken()`) 시 방·상태 무관 전부 스태틱.** 단 상태(버튼 켜짐/꺼짐)는 고장 중에도 CCTV 따라 갱신 — 예전엔 건너뛰어서 고장 중 CCTV 꺼도 버튼이 눌렸음(§15.21).

### 4.6 JumpscareOverlay.cs — COMPLETE
- Play()(빨강 STRIKE1, 1.5s 후 Stop) / PlayGameOver()(보라, 영구 잠금).
- 잠금 방식 = 각 컨트롤러 `enabled=false` 직접(방식 A). **cctv/panel/viewController/shutter 등록 완료**.
- `IsPlaying`(잔상 재생 중) — 연호가 읽음: 잔상 시작 = 시야 상실(빼꼼·관리실 안이면 즉사), 연호 즉사는 잔상이 끝난 뒤 이어서(연속으로 당하기).

### 4.6-1 3D 점프스케어 (JumpscareDirector.cs + JumpscareActor.cs) — 1단계, 현우부터 (구현노트 §15.39)
- 흐름: ① 귀신은 처음부터 씬에 놓은 자리에 서 있음(애니 첫 프레임 멈춤) + 지금 보던 방향 → 귀신 얼굴로 고개 휙 ② 다 돌면 잠깐 멈칫 → 애니 시작 + 얼굴이 시선 줄을 따라 일직선으로 날아옴 + **시야각(FOV) 83° → `zoomFov` 45°로 확 당김**(캡처 직후 복구)(**카메라 고정, 떨림만** — 예전엔 카메라가 얼굴을 따라가서 둥둥 떠 보였음. 패널·CCTV 앞에 나가 있던 카메라도 고개 돌리는 동안 의자 자리로 같이 돌아옴 — 패널 Exit 순간 당할 때 엉뚱한 데를 보던 문제. 렉 프레임이 와도 연출은 한 프레임 1/30초씩만 진행. 고개 위아래는 `maxLookDown` 10°/`maxLookUp` 30°까지만 — 웅크린 현우 때문에 바닥을 보던 문제, 얼굴은 마지막에 화면 가운데로) ③ 덮친 순간 게임 화면(RT)을 복사해 잔상으로 0.3초 → **원작 FNAF3 팬텀처럼 색 반전(네거티브, `Resources/Effects/JumpscareFlash.shader`, 감마 기준) + 그 순간 강제 화면 전환(`ForceTransition` — 현승 armed STRIKE1·연호 시야 상실로 연쇄 갑툭튀)** → 0.3초 멈춤 → 1초 투명해지며 사라짐(유저가 원작 보고 정함)(12-01 유저가 원작 화면 7장으로 확정 — 노이즈·어두워짐·화이트아웃 다 거쳐서). 재생 중에 또 오면 끝난 뒤 이어서(3D는 Director 대기열, 빨간 화면은 `JumpscareOverlay` 대기) ④ **덮친 쪽 시야 구역에 머묾**(원래 보던 곳으로 안 돌아감 — 유저). 즉사는 잔상이 멈춘 채 GAME OVER로.
- 잠금·`IsPlaying`은 `JumpscareOverlay.BeginExternal/EndExternal`을 빌려 씀(빨간 화면 없음) → 연호 연속 즉사·창고런 차단 그대로.
- **숨기기 = 그리기만 끔(12-08, §15.46):** 자식(모델·뼈)은 늘 켜 둠 — `SetActive`로 껐다 켜면 켤 때마다 0.33초 렉이 있었음. 렌더러 `forceRenderingOff` + 조명·충돌체 끔, Play On Awake 소리·파티클은 나타날 때 재생. 애니는 `Rebind` 대신 기본 상태 `Play`로 처음으로. ⚠️ 애니가 모델 루트 자체를 움직이면 코드 이동이 덮어써짐(편집기 경고 `WarnRootCurves`).
- `JumpscareActor` = 점프스케어 **전용 복사본**(게임 속 귀신과 별개)에 붙임: 빈 오브젝트 + 자식 모델(애니메이터, 점프스케어 애니 = 기본 상태). `ghostId`로 귀신이 찾음, **자리·방향 = 씬에 놓은 그대로**(코드가 몸을 안 돌림, `faceCamera`로 켤 수 있음), Head 뼈 자동 조준(`Look Target` = 귀신 얼굴 — 카메라 0.6m 안의 점은 무시, Head 뼈 뿌리는 목 위쪽이라 눈이 위로 보임 → `endHeightOffset`이나 코 위치 Look Target), 끝 자세를 한 프레임 그린 뒤 캡처, 모델 아래 Point Light는 점프스케어 때만 켜짐. ⋮ "테스트: 점프스케어 재생". **받아 온 애니(믹사모)용(12-04):** `removeAnimMove`(애니 속 앞으로 가는 이동을 빼고 제자리 자세만 — Hips 수평 이동 고정) + `animStart`/`animEnd`(쓸 구간) — 구간은 날아오는 시간에 맞춰 재생. **점프로 덮치기(12-04 준영):** `jumpHeight`(솟는 높이, 0 = 일직선)·`jumpPeak`(꼭대기 순간)·`lungeEase`(1 고르게 ~ 2 끝에 확 = 기본).
- 연결된 귀신: **현우**(`PlayJumpscare` — 액터 없으면 예전 빨간 화면) + **준영**(12-04, ghostId `JoonYoung`, 같은 방식 — §15.43). **잔상 규칙(유저 12-04): 비즉사 = 전부 색 반전 / 즉사(연호·윤석) = 덮친 화면 그대로 멈춤 → TV 지직 → GAME OVER**(A안, 구현 예정). 윤석 = 게임 속 윤석 숨기고 점프스케어용 윤석만(얼굴 쪽 Point Light) — **전기실 모드**(`Play(액터, roomView)`: 카메라만 방 자리로 물러나며 고개, 관리실 몸·시야 구역 안 건드림) + `BreakerRoom.Kill` 연결 완료(12-04). **윤석 = `style` PopUp(프레디 1식 갑툭튀: 화면 확 내려짐 `dropTime` → 한 박자 `popDelay` → 정해진 시점 `popView`에서 씬에 놓은 자리에 툭 + 발작 애니)**. **즉사 끝(12-05 유저, 원작식) = 애니 끝나자마자 하얗게 → `whiteFade` 0.18초에 빠지며 → 뒤에 스태틱 영상(`staticVideo` VideoClip — 한 번 재생, **영상이 끝나면 GAME OVER**, GAME OVER 화면에서 `StopMedia`로 영상·소리 멈춤 / 비우면 코드 TV 스태틱 `lethalStatic`초) → `ReadyForGameOver`**(노이즈 덮기·덮친 화면 멈춤은 유저가 맛없다고 해서 삭제) / `NightFlow`는 GAME OVER를 3D 점프스케어가 끝까지 나온 뒤에(최대 `gameOverMaxWait` 8초). 나머지(현승·연호·김욱·준영·윤석)는 아직 빨간/보라 화면. **애니메이션은 유저가 Unity에서 직접** — 현우 = `Assets/Animations/Hyunwoo/HyunwooJumpscare.anim`(모델 Animator 기본 상태). 애니 시간은 감독이 직접 몰고(Loop·렉 무관), 애니 마지막 자세의 얼굴이 카메라 앞에 오도록 날아오는 끝을 계산 → 애니가 몸을 움직여도 됨, 날아오는 시간 = 애니 길이(`matchClipLength`). 현승·연호는 리깅 모델을 유저가 추가 예정, 김욱은 얼굴 확대식(리깅 안 함). 소리는 유저가 나중에.

### 4.7 GameManager.cs — COMPLETE 기초
- static Instance(Awake). **`public static int Night`** — 모든 스크립트가 밤 숫자를 여기서 읽음(GameManager 없으면 1).
- `currentNight` — MainGame을 바로 플레이하면 Inspector 값, Menu에서 들어오면 저장된 밤으로 덮어씀(`GameSession.PendingNight`, Awake). Awake에서 `Time.timeScale = 1` + `NightFlow` 없으면 자동으로 붙임. 6시 이후 `GameOver`는 무시(§15.30). 씬 값 nightDuration **500s** / firstNightDuration **380s**(유저 조정 — 코드 기본 390/240). `isNightOver`/`isGameOver`는 Awake에서 항상 false로 초기화(체크된 채 씬에 저장된 적 있음 → 시작부터 6시 판정 위험).
- gameHour/gameMinute 계산(12시→6시). 6시 → NightClear. GameOver(cause)(isGameOver 시 Update 정지 = 타이머·시계 멈춤).
- 예전엔 GameManager가 귀신 필드에 밤을 넣어주는 방식이었으나 Start 실행 순서 문제로 **제거**(구현노트 §15.8). 귀신 참조 필드도 없음.
- **주의:** 게임오버 시 귀신들은 안 멈춤(점프스케어 오버레이가 화면 덮어서 무관, 씬 전환 예정).

### 4.8 Clock_Digital.cs — COMPLETE
- 에셋 시계 개조. 현실시간 → **GameManager.gameHour/gameMinute**. URP 전용(_BaseMap/_EmissionMap만). 3D 오브젝트 시계(월드), 분도 표시.
- ⚠️ **파일이 CRLF + BOM** (다른 스크립트와 다름) — 고칠 때 줄바꿈 유지.
- **분 꺼짐 (현우 1스택~, §15.22 → 12-01 유저: 멈춤 대신 꺼짐, §15.34):** `MinuteOff()` / `MinuteOn()` / static `MinuteOffAll()`. **분 두 칸만 검게**, 시·콜론은 그대로. **배선 고장 복구 때 수리**(WiringFailure). 색은 처음 색 한 번 저장 + 상태(전기 나감/분 꺼짐)대로 다시 칠함(겹쳐도 안 꼬임). 표시만 고장 — 시간 판정은 전부 GameManager를 읽음.
- `PowerOff()`/`PowerOn()`(방전·배선 고장)은 색만 바꿈 — 분 고장과 별개.

### 4.9 BatteryManager.cs — COMPLETE
- static Instance. battery 100/maxBattery. **naturalDrain**(0.6은 너무 빠름, 0.1). Drain(즉시)/DrainPerSecond(지속). Deplete → **BatteryBlackout.Begin()**(씬에 없으면 자동으로 붙임). 여기서 GameOver 안 함 — 밤 타이머가 흘러야 6시 생존 가능.
- **배터리 방전 = 암전 시퀀스**(4.15). ≠ 현우 배선 고장(창고런).
- 장치별 소모율은 **각 장치가 배터리에 요청**(셔터 shutterDrainRate, 종 bellDrain, 비상 종 batteryCost).

### 4.10 BatteryDisplay.cs — COMPLETE
- **World Space Canvas** 텍스트, 모니터에 부착. `cctv.isCameraDown`일 때만 표시. 글자 = **`Battery: 87%`**(`prefix`, 12-02 유저 — 예전엔 숫자%만). 글자 칸 `BatteyLeft` 폭 200이라 두 줄로 꺾이면 Width 넓히기.
- ⭐ **UI 철학 (유저가 스스로 도출):**
  - **World Space** = 3D 오브젝트에 붙은 정보/장치(배터리, 비상 종).
  - **Screen Overlay** = 플레이어 조작(셔터·라이트 버튼). 패널·CCTV 버튼은 World로 옮김(아래).
  - 씬 구조: 3D 장면은 저해상도 RT → Overlay `Canvas`의 전체화면 `RawImage`로 표시. 같은 `Canvas`에 Vent 버튼 묶음과 JumpscareOverlay가 있음. World 캔버스는 `CCTVWorldCanvas`(CCTV 버튼 + 배터리, CCTV_Screen 자식) / `ResetPanelWorldCanvas` / `EmergencyBellWorldCanvas` — **이벤트 카메라는 전부 `UIRayCamera`**.
  - **CCTV 버튼 (구현노트 §15.20):** `CCTVWorldCanvas`(옛 `WorldCanvas` 재활용, PanelUI 레이어 → 고해상도 글자). `MonitorDisplay.buttonGroup` = `CCTV Swtichs` Canvas Group 그대로. 나중에 UI 이미지는 버튼 `Image`에 스프라이트만 넣으면 됨.
  - **리셋 패널 (구현노트 §15.16):** `ResetPanelWorldCanvas`(World, 이벤트 카메라 UIRayCamera, Canvas Group = PanelController.panelButtons) + **패널 글자만 고해상도** 전용 카메라 `PanelUI_Camera`(PanelUI 레이어만 → `PanelUIRT` 1600×1200 → `RawImageHIgh`, 항상 켜둠, Near 0.1, HDR·MSAA 끔은 씬 파일에서) + `ResetPanelMenu`(>>> 커서 / error·rebooting 깜빡, 이름으로 자동 연결). 태블릿 모델은 에셋 스토어 무료 패키지(스크립트는 불필요, 사용 중단 API 경고 남).

### 4.11 ⭐ 연호 (Yeonho.cs) — 엔진A, 메인 빌런 (이 프로젝트의 핵심)

**엔진A = FNAF3 스프링트랩 로직 (웹검색으로 원본 정확히 확인).**
```
매초: move_counter += 1 (흉포면 2)
매초 임계값 = (10 - AI) - (흉포?1) + Random(1~15) - total_turns
move_counter > 임계값 → 행동 굴림
  굴림: 1=멈춤(total_turns+1) / 2=후퇴 / 3=전진 / 4=급습(원본 vent, 우리는 흉포 전용)
  이동 성공(2,3) → total_turns=0, move_counter 리셋
```
- **핵심:** Random(1~15)이 매초 임계값에 들어가 **예측 불가**. total_turns = 멈출수록 다음 행동 가속.
- ⭐ **2026-11-26 원작식으로 갈아엎음 (구현노트 §15.23~24)** — 고정 루트·"연호 있는 방에 종" 폐기. 유저 소감: "밀어내기 원툴", "루트 정형화", "온지도 모르고 죽음".
- **지도 = `rooms[]` (방 번호 = CCTV 방 번호 = roomFeeds 인덱스 = CAM 번호 − 1).** 각 방 = `standPoint`(서 있을 자리) + `neighbors`(붙은 방, 한쪽만 적어도 양쪽). **12-02 새 맵 8방**(§15.40):
  - 세로복도(0) — 창문앞·창고·가로복도 / 창고(1) — 세로복도 뒷문·가로복도 / 가로복도(2) — 세로복도·창고·화장실·공부방1·공부방2 / 화장실(3) = 가로복도만(막다른 방)
  - 공부방1(4)·공부방2(5) — 가로복도·윗복도(문 2개, 1↔2 직통 없음) / 윗복도(6) — 공부방1·2·로비 / 로비(7) = 윗복도만
  - 창문까지 거리(Start에서 BFS): 세로복도 1 / 가로복도·창고 2 / 공부방·화장실 3 / 윗복도 4 / 로비 5. `spawnRoom` **7(로비 — 연호만 로비 출발)**, `windowRoom` 0(세로복도).
  - 씬 값이 옛 지도면 Yeonho ⋮ **"새 맵(12-02)으로 지도 채우기"**(자리는 같은 이름 방에서 그대로, 윗복도는 Main_MovePoint에서 이름 Upper). 지도 방 수 ≠ CCTV 방 수면 시작 때 에러 로그. 옛 `nodes`/`nodeRoomIndex`(옛 번호로 빈 자리 채우던 것)는 삭제.
  - **자리가 빈 방은 지도에서 빠짐**(못 감, 경고 로그). 시작 로그 `연호 지도: 세로복도 1칸 / ...`로 확인.
- **엔진 속도:** `engineTick` 1.25초(원작 1초 — 유저 11-27 "템포가 빨라서" 약 20% 느리게). 밤별 AI는 그대로.
- **이동(엔진A):** 전진 = 창문에 더 가까운 옆방(세로복도에서 전진 = 창문앞) / 후퇴 = 더 먼 옆방 랜덤 → 없으면 같은 거리 옆방 → 없으면 멈춤으로 침(막다른 방). 굴림 가중치 씬 값 **전진 65 / 후퇴 15 / 멈춤 20**(유저 조정, 코드 기본 60/15/25).
- **등장:** 시간 로직(spawnDelay 10~25)으로 model SetActive. **밤별 AI** `aiByNight` {0,0,2,5,9,16} (1일 비활성).
- **2일차 맛보기:** 4시(`tasteHour`)부터 등장 대기 → 창문앞·빼꼼에서 종으로 끌어내거나 비상 종 쓰면 그날 퇴장.
- **맵의 의미(유저와 정리):** 공부방 = 주차 자리(3칸, 출구 하나) / 화장실·로비 = 위험 구역(일반 종으로 더 못 밀어냄) / 창고 = 도박(안 보임 + 뒷문으로 세로복도에 불쑥). 세로복도에서 유인 정답 = 가로복도.

**창문 쪽 3단계 (상태 enum: Spawning → Moving → WindowFront → Peeking → Inside) — 원작 창문/문간/사무실 안:**
- **창문앞(WindowFront):** 도착 순간 임시 숨소리(`YeonhoSounds`). CCTV엔 안 보이고 창문 너머로만. **화면 전환 상관없음**(내려서 확인해도 안전 — 예전엔 빼꼼으로 넘어갔음). **밤별 `windowFrontTimeByNight` 3일 10 / 4일 9 / 5일 7.6초**(12-24 유저 — 씬 14.6초일 땐 3밤 동안 빼꼼까지 간 적 0번, §15.49) 지나면 빼꼼, 0인 밤(2일차 맛보기)은 `windowFrontTime`(씬 14.6). 랜덤 후퇴 없음.
- **빼꼼(Peeking, 문간):** 가만히 있으면 안 죽음. **CCTV·패널을 올리면 `doorEntryTime`(2.5초) 안에 세로복도 종이 먹혀야 함 → 못 하면 관리실 안.** 내리면 카운트 초기화(유저 OK). CCTV 보는 중에 빼꼼이 되면 그 순간부터 카운트(원작 "모니터에 너무 오래 숨기"). 패널 리셋에 묶여 있으면 그대로 들어옴(원작 "재부팅 틈").
- **관리실 안(Inside):** 모델 숨김. **CCTV 내림·패널 닫음(강제 포함) 순간 즉사.** 6시까지 안 내리면 생존.
- **시야 상실 = 빼꼼·관리실 안 즉사:** 환기 흐려짐(`ForceTransition` → `OnVisionLost`) / **다른 귀신 잔상**(`JumpscareOverlay.IsPlaying` 시작). 잔상이면 **그 잔상이 끝난 뒤 연호 점프스케어**(유저: "연속으로 당하기" — 원작도 팬텀 점프스케어 때 덮침).
- **연호가 창문앞에 와도 CCTV 강제 다운 없음** — "앞에 있는지 몰라야 짜릿하다"(유저). 대신 임시 숨소리.
- **창문 쪽(창문앞·빼꼼·떠나는 반응 텀)에 있는 동안 = 창문앞 복도 조명 깜빡 + 실루엣**(구현노트 §15.25, 유저 요청 11-27). `WindowCorridorLight`(평소 켜짐 → 불규칙 깜빡, 켜고 끄기만, 배선 고장·방전과 아직 안 엮음, 자동 생성됨). **조명 연결 = 연호 Inspector `Corridor Lights` 칸에 Light를 넣음** — 유저가 만든 `Lights/Window Corridor Light`(Point, Realtime). 비우면 연호 뒤 복도 쪽에 임시 역광 조명 자동 생성. ⚠️ 예전 `Window Light` 칸은 스크립트 타입이라 Light가 안 들어갔음(11-27 유저 발견) → Light 칸으로 바꿈 + `Silhouette`(모델 재질을 검은 무광으로 바꿨다 되돌림, 재사용 가능 — 연호 모델에 자동으로 붙음). 떠나면(유인·비상 종·관리실 안·6시·방전) 원래대로. 관리실 안이면 조명이 멀쩡해짐.
- 6시(`isNightOver`)·게임오버면 연호 멈춤.
- **리깅 모델 + 방별 자세(12-09, §15.47):** 모델 `MinJJae.fbx` → `Students/yeono/YeonoModel`(위치·회전 0, 크기 2.39 — 유저. **지점 = 연호 발 자리**, Animator는 `yeono`에 붙음 — 애니 경로 `YeonoModel/…`). ⚠️ 자세 애니에 연호·모델 자체 위치·회전 키 금지(녹화 중 모델 옮기면 생김 → 자리 덮어씀) — ⋮ "자세 애니에서 연호·모델 위치·회전 키 지우기" / 모델이 떨어지면 ⋮ "모델 위치 정리".
- **3D 점프스케어(12-09, §15.48):** 관리실 안(내림·시야 상실) = `insideJumpscare`(`Yeonho_Inside`, 갑툭튀) / 빼꼼 시야 상실 = `peekJumpscare`(`Yeonho_Peek`, 덮치기) / 방전 = `blackoutJumpscare`(`Yeonho_Window`, 프레디 1식 — **검은 배경에 연호만**, `JumpscareActor.blackBackground` = 레이어 31만 그림). 전부 즉사 → 하얗게 → 스태틱 → GAME OVER, 게임 속 연호는 숨김. 갑툭튀는 `popView` 꼭 정하기. **방전은 3D로 확정(12-18 유저)** — 씬 `Yeono_JumpVideo`(PopUp·정면 구역·`BatteryOut.anim`). 영상 갑툭튀 기능(`blackoutJumpscareVideo` → `JumpscareDirector.PlayVideoJumpscare`)은 비워 둔 채 남김. ⋮ "테스트: 2초 뒤 즉사 — 관리실 안 / 빼꼼 / 방전". 지도 각 방 **`Pose`** + `defaultPose`("Stand")·`windowFrontPose`·`peekPose` = 애니메이터 상태 이름(유저 B안). ⋮ "자세 미리보기: 다음 지점 / 저장 / 끝"으로 높이 맞춤.

**흉포 토글 (YeonhoAggression.cs) — COMPLETE 1차 (구현노트 §15.14):**
- 원인: 오디오 고장 중 / 환기 오류 중 / **정전(배선 고장) 중** / 흉포 시간대(`furyHourStart~End` = **5~6시**, 마지막 한 시간 — 문서 §2.5의 4~5시에서 유저가 변경) / 방치(`idleLimit` 씬 값 20초) / 확률(`rollInterval` 15초마다 `rand(0~19) < aiLevel`, 원안 /5는 3일부터 100%라 바꿈).
- **유지:** 원인이 생기면 즉시 ON, **원인이 사라진 뒤 `furyMinDuration` 후 OFF**(코드 기본 8초, 씬 값 10초 — 유저 조정. 확률이면 딱 그만큼). 처음엔 "최소 15초"였는데 유저가 빡세다고 줄임 — 유지 시간과 주사위 간격을 분리함.
- 방치 = **조작 없는 시간**: 시야 구역 변경(+ `roomSwitchCounts` 켜면 CCTV 방 전환, 씬에서 켜져 있음). CCTV·패널 올림/내림은 조작 아님.
- 효과(Yeonho.TickSecond): 카운터 +2/초, 임계값 -1. **급습(굴림 4) 없음**(유저가 뺌).
- 연호가 없으면 자동으로 붙임. 방전 암전 때 정지.

**일반 종 (RingBell) = 유인 (원작 FNAF3 오디오):**
- `RingBell(room)`: room = MonitorDisplay.currentRoom(지금 보는 CCTV 방). 종 버튼 OnClick은 그대로 `MonitorDisplay.RingBellCurrentRoom`.
  - 오디오 고장 중이면 못 침. 쿨(bellCooldown 5.4s) 중 무시. 쿨·배터리(bellDrain, 씬 값 **2**)는 **헛방이어도 소모.** `AudioSystem.TryUseBell()` 횟수 — 초과면 오디오 고장 + 이번 종은 안 먹힘.
  - **돌아다닐 때:** 연호가 친 방의 **옆방**에 있으면 종소리 + 반응 텀 뒤 **그 방으로 걸어옴**(보고 있는 화면으로 들어옴). 같은 방·안 붙은 방 = 헛방. **잘못 치면 창문 쪽으로 끌어옴**(예: 로비에 있는데 세로복도에 침).
  - **창문앞·빼꼼:** 세로복도에 쳐야 세로복도로 돌아옴. 받아들여지는 순간 떠나는 중(빼꼼 카운트·즉사 판정 멈춤). **빼꼼에서 먹히면 바로 창문앞 자리로 물러난 뒤** 반응 텀 후 떠남(유저 11-27 — 창문앞 시간 끝나는 순간 종이 겹치면 "빼꼼했다가 감"처럼 보였음).
  - **관리실 안:** 헛방(이미 늦음).
  - **무시 1/7은 어디서나**(창문앞·빼꼼 포함 — 비상 종이 100%라서, 유저).
- **종 반응 딜레이:** 종소리(`bellSoundDuration` 1.0) + 랜덤 텀(씬 값 **0.5~3초**) 뒤 이동. 반응 중 엔진 멈칫. 끌려온 뒤 moveCounter/secondTimer 리셋(바로 재이동 방지).
- ⚠️ 옛 규칙들(구현노트 §11 "인접 뒤쪽 방", §15.5 "연호 있는 방에 종 / 창문앞은 세로복도 감 종 2칸 후퇴")은 **폐기**. 현행은 위.
- 종 횟수(`bellLimitByNight` 2~5회/리셋)는 유인이 연달아 필요해 빠듯할 수 있음 — 플레이 후 조정 예정.

**비상 종 (EmergencyBell.cs) — 2026-11-26 재정의 (구현노트 §15.24):**
- **역할:** 진짜 최후 수단. 창문 옆 벽 World 버튼(가운데 구역 볼 때만, UIRayCamera로 클릭 판정).
- **효과: 돌아다니는 중(유인 반응 중 포함)이든 창문앞이든 100% 스폰 전으로**(`Yeonho.EmergencyPush()`). **12-01부터 일반 종처럼 종소리 + 반응 텀 뒤에 사라짐**(`lureToSpawn` — 그동안 창문앞 모습 그대로, 창문앞 시간·빼꼼·즉사 판정 멈춤). **등장 전·빼꼼·관리실 안 = 헛방**(유저: "A안 + 창문 상황 아니어도 쓰면 처음으로"). 화장실·로비(위험 구역)에서 쓸 이유가 생김.
- 누르면 효과와 무관하게 **횟수·쿨·배터리 소모.** **하루 2번(usesPerNight), 쿨 60초.**
- **오디오 시스템과 별개:** 오디오 고장 중에도 작동, 소진해도 오디오 고장 안 남(그냥 안 눌림), 리셋으로 안 채워짐.
- **3D 모델 + 빛남·눌림(12-03, §15.42):** 모델 `Office_EmergencyBell`(관리실 책상 쪽, 유저 배치) + `EmergencyBellModel.cs`(자동으로 붙음) — **쓸 수 있을 때(`IsReady` = 남은 횟수 + 쿨 아님 + 방전 아님)만 빨간 버튼이 빛남**(배선 고장 중에도 빛남), 누르면(`OnPressed`) 버튼이 쑥 들어갔다 올라옴. 클릭은 여전히 `EmergencyBellWorldCanvas` 버튼(모델 버튼 위로 옮겨져 있음).

**창고 소리 (YeonhoSounds.cs — 임시, 구현노트 §15.24):** 창고 CAM02는 화면이 없어서 소리가 정보의 전부.
- 들어갈 때 **우당탕**(어디서든 들림) / 안에 있는 동안 **CAM02를 보면 부스럭·숨소리**(`MonitorDisplay.IsShowingRoom`, 반복) / **나갈 땐 조용** → 나갔는지 확인하러 CAM02를 봐야 함.
- 창문앞 도착 **숨소리**도 여기. 각 칸(`windowArriveClip`/`storageEnterClip`/`storageInsideClip`)에 진짜 소리 넣으면 그걸 씀(비우면 코드가 임시 소리 생성). 연호가 없으면 자동으로 붙음. 연호가 꺼지면(방전 암전) 소리 정지.

### 4.12 AudioSystem.cs — COMPLETE (오디오 고장 + 리셋 + 종 횟수)
- **고장 원인:** 현승 STRIKE1, 일반 종 밤당 횟수 초과. (비상 종은 무관)
- **1일차는 고장 자체가 없음**(`noBreakUntilNight`=1) → 1일차 STRIKE1은 점프스케어만, STRIKE2 불가.
- **방치 32초(`breakTimeLimitByNight`, 전부 32 — 기획서 10→5초는 너무 짧아서 유저가 늘림) → 현승 STRIKE2 퍼펫 즉사.** 원인 무관(종 과사용 고장도). 의도됨 — FNAF2 퍼펫 느낌.
- **종 밤당 한도 `bellLimitByNight` = {0, 0, 5, 4, 3, 2}:** 인덱스 = 밤 숫자 그대로([0]은 안 쓰는 칸). **0 이하 = 무제한** → 1일 무제한 / 2일5 / 3일4 / 4일3 / 5일2. Inspector에선 Element 0부터 보여서 헷갈림 주의.
- **리셋:** `StartReset()`(버튼용, 5초) / `StartResetFor(초)`(전체 리셋용). **고장 없어도 예방적으로 가능**, 완료 시 `bellUses = 0`(예방적 리셋 전략, 구현노트 §8.3).
- 고장 알림 = 패널 error 표시만(경보·사이렌은 환기에만 — 원작대로, §15.17).

### 4.13 CameraSystem.cs — COMPLETE (카메라 에러, 구현노트 §12·§15.2 → **§15.33 원작 FNAF3 방식**)
- ⭐ **카메라 수치(12-01, 유저가 원작 수치를 찾아옴):** 0에서 시작 → `errorAt` -10이면 고장(CCTV 완전 스태틱). CCTV를 켜고 있던 시간이 `stepTime` 12초 쌓일 때마다 `stepAmountByNight` {0,0,2,3,4,5}(= 밤 숫자, **1일차 0 = 꺼짐**)만큼 깎임. **CCTV를 꺼도 쌓인 시간은 유지**(원작). 고장까지 CCTV 시간 2일 60초 / 3일 48초 / 4일 36초 / 5일 24초. 고장·리셋 중엔 안 쌓임, 리셋하면 수치 0. (옛 랜덤 `rollInterval`/`breakChance`는 삭제 — 씬에 남은 값은 무시됨)
- 고장 중에도 종은 사용 가능(원작대로).
- 리셋: AudioSystem과 같은 구조(`StartReset()` / `StartResetFor(초)`, 예방적 가능).
- 참조: cctv. MonitorDisplay·PanelController가 cameraSystem을 참조함(비어 있으면 Start에서 자동으로 찾음).

### 4.14 VentilationSystem.cs — COMPLETE 1차 (환기 에러, 구현노트 §15.9 → **§15.33 원작 FNAF3 환기 수치**)
- ⭐ **환기 수치(12-01, 원작 방식):** 0에서 시작 → `errorAt` -10이면 환기 오류. ① **기본 소모** `drainIntervalByNight` {0,0,12,10,9,8}초마다 -1(**1일차 0 = 꺼짐**, 원작 6일 6초는 없음) ② **방치 소모** CCTV·패널(`ScreenTransitionDetector.PlayerIsUp`)을 `idleLimit` 10초 넘게 안 보면 매초 -1 추가 — **창문·환풍구 보는 것도 방치로 침**(원작 그대로, 유저 A), CCTV 올리거나 패널 열면 0부터. **정전 중엔 방치 소모 멈춤**(볼 수가 없으니). 리셋하면 0. 기본 소모만으로도 2일 120초 / 5일 80초마다 오류 → **예방 리셋 관리가 핵심**(원작). 잠깐 넣었던 "저절로 확률"(§15.32)은 이걸로 대체·삭제.
- **원인(그 밖):** 셔터 공기 게이지(우리 고유, 따로 굴러감) — 닫고 5초(`closedGrace`)까지 공짜, 이후 초당 +1, `airLimit`(씬 12)이면 고장. 열면 초당 -1. / 김욱·준영 공격 → `BreakVent(이유)` 즉시.
- **효과:** 셔터 강제 개방 + 못 닫음(`ShutterController.SetForcedOpen`) / 8초 후부터 12초마다 흐려짐 → 가장 어두운 순간 `ForceTransition()` (연호·armed 현승 둘 다 반응).
- 흐려짐 검은 화면은 `blurOverlay` 비어 있으면 자동 생성(Overlay Canvas, sortingOrder 100 — 점프스케어를 잠깐 가릴 수 있음, Phase 8에서 정리).
- **경보(`VentAlarm.cs`, §15.17):** 환기 오류 중 빨간 경고등 깜빡 + 임시 사이렌(환기에만 — 원작대로). **6시·GAME OVER 화면에선 `NightFlow`가 `AudioListener.pause`로 소리 전체를 멈춤**(12-03 — timeScale 0은 반복 소리를 못 멈춰서 사이렌이 6 AM 화면에서도 울렸음), `GameSession`이 씬 열릴 때 다시 풂. 씬에선 `VentSystem`에 붙어 있고 `Lights/Siren` 라이트 연결됨. 깜빡 주기 씬 값 **1.1초**(유저 조정). 배선 고장 중엔 꺼짐.
- 흐려짐 씬 값: `blurInterval` **8초**, `fadeTime` **1.4초**(유저 조정 — 코드 기본값 12/0.5와 다름).
- 리셋: `StartReset()` / `StartResetFor(초)`, 예방적 가능(환기 수치·공기 게이지 초기화). 완료 시 셔터 잠금만 해제.
- 참조(shutter, transitionDetector)는 비어 있으면 자동으로 찾음.

### 4.15 BatteryBlackout.cs — COMPLETE 1차 (배터리 방전 암전, 구현노트 §15.11)
- ⚠️ **"방전" 전용.** 현우 3스택 "배선 고장"(기획서가 "정전"이라 부르는 것, 창고런으로 수리 가능)과 완전히 별개. 이름도 그래서 Outage(정전)가 아니라 Blackout(방전 암전).
- 흐름: **암전(조용한 시간 10~24초 랜덤)** → **오르골 8초**(창문앞에 연호 + 오르골 + 화면 깜빡) → **완전 어둠 3초** → 연호 점프스케어 → GameOver("배터리 방전 — 연호"). 오르골 이후는 고정 길이(유저 결정).
- **6시가 먼저 오면 생존**(`GameManager.isNightOver` 체크). 밤 타이머는 계속 흐르고 시계만 꺼짐.
- **암전 중 시야 회전만 가능.** 잠그는 방식:
  - 입력 잠금 플래그(`inputLocked`): CCTVController, PanelController, ShutterController, EmergencyBell — **컴포넌트를 끄지 않는 이유:** CCTV·패널을 보던 중이면 카메라 복귀 이동을 그 컴포넌트 Update가 해야 해서.
  - 컴포넌트 끄기(enabled=false): 현승·현우·연호, AudioSystem·CameraSystem·VentilationSystem, ScreenTransitionDetector(**먼저 끔** — 안 그러면 CCTV 강제 다운이 화면 전환으로 잡혀 연호 즉사 등 발생).
  - `PowerOff()`: MonitorDisplay(검은 화면), Clock_Digital(숫자 검게), ShutterController(열림+불빛 끔).
  - 패널은 리셋 중이어도 `ForceCloseIgnoringReset()`으로 닫음.
- 연호는 AI 꺼진 채 `AppearAtWindowForBlackout()`로 모습만 드러냄.
- 화면: 검은 덮개(`ScreenOverlayFactory`, sortingOrder 110) — 점프스케어 직전에 치움.
- 오르골 소리: `musicBoxClip` 비우면 코드가 임시 멜로디 생성. 진짜 소리는 Phase 8.

### 4.16 김욱 (KimWook.cs) — 1차 구현 (팬텀 벌룬보이, 구현노트 §15.12)
- **보면 위험** (기획서 §3 — 행동상세 §3의 "응시하면 사라짐"은 옛 내용).
- **원작식 기습형**(봉쇄형은 깜빡 꼼수·만날 일 없음 허점으로 폐기): 20초 고정 간격 주사위 `rand(0~9) < aiLevel`(기본 3) → 등장 + 지직. CCTV 켜져 있으면 `currentCamChance` 50%로 **지금 보는 카메라에 끼어듦**, 아니면 화면 보이는 카메라 중 랜덤(12-02 새 맵: CAM1·3~8 = 7대). 창고 CAM02 제외.
- 그 화면을 `exposureLimit` 2초 보면 → jumpscare.Play()(CCTV 강제 다운 → 연쇄) + `vent.BreakVent("김욱")`.
- **한 번 본 뒤 직접 넘기거나 CCTV 끄면 그 자리에서 사라짐**(`seen` 플래그). 다른 귀신 스태틱·고장 중엔 피한 걸로 안 침(시간만 멈춤). 사라질 때 지직 없음(유저 결정 — "아직 있나?" 불안).
- **카메라 렌즈 앞 실제 모델** 방식(CCTV가 실시간 렌더 텍스처라 CRT·조명을 같이 받음). 스크립트는 KimWook 모델에 직접 붙임 — 숨길 땐 렌더러만 끔.
- **도는 카메라(`CctvPan`)여도 그 자리에 그대로**(12-02 유저 — Claude가 렌즈에 붙여 같이 돌게 했다가 되돌림, §15.41). ⚠️ 카메라 각도를 크게 키우면 김욱이 화면 밖으로 밀려나도 노출 시간은 참 — 지금 3~8°에선 화면 안.
- 위치: 씬 `MovePoints/KW_MovePoint` 자식 7개(창고 빼고). **이름 속 CAM 번호로 자동 정렬**(`camNodes` 비우면, 또는 칸 수 ≠ CCTV 방 수면 경고 후 다시 채움 — 12-02, 칸 수 = CCTV 방 수) — Hierarchy 순서와 roomFeeds 순서가 달라서 이렇게 함. 새 지점은 이름에 `(CAM숫자)`. 김욱은 **카메라 렌즈 바로 앞**(1~2.5m)에 둘 것.
- 밤별 `aiByNight` {0,0,0,3,5,7}(3일~, 숫자 임의), `exposureLimitByNight` 2초(미정). 방전 암전 정지 목록에 추가됨.

### 4.17 준영 (JoonYoung.cs) — 1차 구현 (팬텀 폭시, 구현노트 §15.13)
- **창문 가리기 뺌** → **관리실 구석**(정면 시야 가장자리)에 진짜 모델(`JoonYoung`, 애니메이터 포함). 스크립트는 모델에 직접 붙임, 숨길 땐 렌더러만 끔, 모델은 제자리.
- **CCTV 올릴 때마다 주사위** `chanceByNight` {0,0,0.001,0.02,0.04,0.1}(인덱스 = 밤 숫자). 테스트용 `testChanceOverride`(0~1, 평소 -1).
- **생기고 사라지는 순간이 절대 안 보이게:** `cctv.isFullyIn` + **플레이어 화면에 안 보임**일 때만 렌더러 켜고 끔. 보임 판정 = 몸 안쪽 7개 지점 중 하나라도 "뷰포트 안 + 카메라→점 Raycast가 다른 충돌체에 안 막힘". ⚠️ 시야 범위만 보는 방식(TestPlanesAABB)은 **실패했음** — 플레이어 카메라 FOV 83°(4:3 RT라 좌우 약 99°)라 CCTV 안에서도 범위가 구석까지 덮어서 모니터에 가려진 것도 '보임'이 됨. 가리는 건 `CCTV_Screen`의 BoxCollider. 충돌체 없는 물체(CrtMonitor 몸체 등)는 통과 = '보임'으로 침(안전한 쪽). 보이면 "화면에 보여서 대기 중" 로그.
- 상태: Absent → Pending(주사위 성공) → Hidden(몰래 자리잡음) → Revealed(CCTV 내림, 유예 `graceTime` 5초) → Leaving(피함, `restAfterDodge` 20~30초) / Armed(정면에서 고개 돌림) → Done(공격: jumpscare.Play + BreakVent("준영"), 그날 퇴장).
- CCTV 올린 동안 유예 멈춤, **다 들어가야** 피한 걸로 침. 정면 보는 채로 유예 끝 또는 armed로 정면 복귀 → 공격.
- 방전 암전 정지 목록에 추가됨.

### 4.18 관리실 조명 (RoomLights.cs) + 배선 고장 (WiringFailure.cs) — 1차 (구현노트 §15.18)
- **탁상등(12-03 유저, §15.42):** `SecurityRoom/Desks/TableLamp` + 자식 `Point Light` — 현우 2스택·배선 고장 땐 **켜진 채**, 방전 때만 꺼짐("탁상등 꺼짐 = 방전" — 관리실 불 꺼짐이 방전과 헷갈려서). 코드 없음: `lights`에 안 넣었으니 자동. ⚠️ `Lights`·`keepOnBlackout` 칸에 넣지 말 것.
- **RoomLights:** 단계 0 정상 / 1 깜빡(8~20초마다) / 2 나감. `SetPowerCut`(배선 고장) / `RestoreAfterRepair`(정상으로) / `PowerOff`(방전, 영구). ⭐ **조명 규칙(12-01 유저): 배선 고장 = 관리실 조명(`lights`)만 / 방전 = 씬의 조명 전부**(`PowerOff`, 점프스케어 귀신 조명·`keepOnBlackout` 예외, Light만 든 오브젝트는 오브젝트째).
  - ⭐ **켜고 끄기(enabled)만** — 밝기·범위·색·위치 안 건드림. **라이트 Mode는 Realtime/Mixed**(Baked는 안 꺼짐). `lights` 비우면 임시 천장등 자동 생성 — 지금은 유저가 만든 `Lights/Real Light`가 연결돼 있음. 환풍구 불빛·Siren은 넣지 말 것(Siren은 오브젝트 켜둔 채 Light 컴포넌트만 꺼둠 — 오브젝트를 끄면 VentAlarm 경고등이 안 나옴).
- **WiringFailure:** `Begin(이유)` → 관리실 전기 나감(조명·환풍구 불빛·CCTV·모니터·패널·시계·환기 경보 꺼짐, 셔터 열린 채 멈춤, **비상 종만 살아있음**, 귀신 계속 움직임, 연호 흉포). 밤당 1회.
  - **복구 = 창고런에서 브레이커 전부 수리 → `StorageRun`이 `Repair()`** → 조명 정상 + 시계 분 고장 수리. **20초 자동 복구는 삭제**(11-27 유저 — 창고런 전 임시방편이었음). 안 가면 안 고쳐짐.
  - **3일차 강제 정전:** `forcedOutageByNight` {0,0,0,1,0,0} → 그 밤 3:00~3:59(`forcedHourStart/End`) 중 랜덤 시각에 한 번(그날 이미 났으면 안 남, `forcedAtText`로 예정 시각 확인). 이미 정전이 났는데 현우가 3스택이 되면 배터리 -15.
  - 테스트: `BeginForTest()` — StorageRun 우클릭 메뉴 "테스트: 지금 정전 내기".
  - **5시 컷오프:** `cutoffHour` 5 이후엔 안 남(`CanBegin`) — 현우 3스택이 5시 넘어 나오면 배터리 -15로 대신(§15.23).
  - 복구 시점에 배터리 방전이면 복구 안 함(방전 암전이 우선). 방전 암전이 WiringFailure를 끔.
  - **패널 보던 중 정전(12-05):** 패널 화면은 바로 꺼지고 `panelCloseDelay` 0.4초 꺼진 패널을 보다가 Exit와 똑같이 물러남(`PanelController.PowerCutClose`) — 예전엔 조명 꺼짐과 같은 프레임에 물러나서 뚝 끊긴 느낌.
- 둘 다 static `Instance` + `GetOrCreate()` — 씬에 없으면 현우 Start가 만듦.
- 셔터·모니터·시계에 `PowerOn()` 있음(배선 복구 전용 — 방전 땐 안 부름). `PowerOff()`는 둘이 같이 씀.

### 4.19 창고런 (StorageRun.cs + BreakerRoom.cs + YunseokSounds.cs) — 1·2단계 (구현노트 §15.26~28)
- **흐름:** 배선 고장 → 후면(zone 3)을 볼 때만 통로 "들어가기" 버튼(`passageGroup`/`enterButton`, OnClick은 코드가 연결) — ⚠️ 버튼에 클릭 받을 그래픽(Image/글자)이 없으면 안 눌림 → `ClickArea.Ensure`가 투명 Image로 자동 보완(12-01: Image 끄고 글자 지워서 들어가기·나가기 둘 다 안 눌렸음) → 페이드(0.6초, 코드가 덮개 생성 sortingOrder 120) → **관리실 멈춤** → 카메라를 전기실 `roomView`로 → 브레이커 전부 수리 → "나가기" → 페이드 → 카메라 원래 자리 → `WiringFailure.Repair()` → 멈춤 풀기 → `GameManager.SkipTime(30)`.
- **멈춤 = 컴포넌트 끄기:** 귀신(현승·현우·연호·흉포·김욱·준영), Audio/Camera/VentilationSystem, BatteryManager, GameManager(밤 시계), ScreenTransitionDetector, View/CCTV/Panel/Shutter 컨트롤러, EmergencyBell. **켜져 있던 것만 기억했다가 그것만 다시 켬.** 코루틴·Invoke 쓰는 귀신이 없어서 깔끔하게 멈춤(새 귀신에 코루틴 쓰면 멈춤이 안 되니 주의). 연호는 `OnEnable`에서 창문 깜빡임·실루엣 복구.
- **잔상(점프스케어) 중·방전·6시엔 못 들어감** — 잔상이 끝날 때 조작 컴포넌트를 다시 켜서 전기실 카메라가 엉키기 때문.
- **전기실(BreakerRoom):** 마우스 화면 아래 새로 진입 = 패널 올림/내림(CCTV와 같은 조작, `bottomZone` 0.12) → 카메라 `panelView`↔`roomView` Lerp. 패널이 다 올라왔을 때(`fullyIn`)만 `panelGroup` 눌림. 브레이커: **왼쪽 버튼을 누른 채 마우스가 RESTART 위에 있으면** 오름(`holdTime` 3초 — 원작처럼 어디서 눌렀든 끌어오면 오르고, 누른 채 벗어나면 내려감. 버튼 이벤트 대신 매 프레임 EventSystem 레이캐스트로 직접 확인), 마우스 아래가 아니면 패널 열림·닫힘 상관없이 `decayPerSecond` 8%/초로 깎임. 전부 수리해야 `exitButton` 켜짐. 브레이커 칸 비우면 Canvas Group 아래 이름 `Breaker*` 버튼 자동(이름순), 진행 막대 = 자식 Image `Fill`(Filled/Horizontal로 자동 설정), 나가기 = 이름에 `Exit`.
- **스파크:** 2.5~6초마다 0.06~0.15초 번쩍(40% 두 번), **스파크 조명 여러 개 중 하나를 랜덤으로**(유저 11-30 — 3개, `sparkLights` 칸, 비우면 이름이 spark로 시작하는 자식 Light 자동 + 옛 `sparkLight` 칸 합침, 두 번 연달아 번쩍임은 같은 조명, 평소엔 전부 꺼둠) 켜고 끄기 + **윤석 렌더러는 스파크 때만 켜짐**. **+ 불꽃 파티클**(12-01, `SparkBurst` — 조명마다 자동으로 붙어 번쩍일 때 튐, `sparkParticles`로 끔, §15.37). 1단계 = 윤석은 서 있기만(3일차판).
- **방 시선(유저 11-27 — 양끝 회전이 불편해서 바꿈):** 패널 내린 동안 **경비실처럼 시선이 마우스를 따라감** — `gazeYawRange` 35°(좌우) / `gazePitchRange` 8°(위아래) / `gazeFollowSpeed` 8. **패널은 패널 쪽을 볼 때만 열림**: `panelYaw`(Room View 정면 기준 좌우 각도) ± `panelOpenTolerance` 12° — 윤석 쪽을 보는 중엔 못 엶. 닫는 건 언제나. Inspector `Current Gaze Yaw`(확인용)로 패널 각도 찾기.
- **전기실 어둠(StorageRun `darkenOutsideLight`):** 전기실에 있는 동안만 **방향광(Directional Light) 끄기 + 환경광(ambientProbe) 0 + 환경 반사(reflectionIntensity) 0**, 나오면 원래대로. 이유: 유저가 "철 벽에 방향광이 반사돼 보임" → 방향광은 맵 전체 기본 조명(0.24, 그림자 켜짐)이라 지우면 관리실·CCTV까지 어두워짐 → 전기실에 있을 때만 끔. 원작처럼 "거의 안 보이다 스파크 때만 보임".
- **2단계 = 윤석 (구현, 구현노트 §15.28):** `yunseokActiveByNight` {0,0,0,0,1,1}(3일차 = 서 있기만, `testYunseokOverride`). **위험도(0~100, 숨겨진 값)**: 수리 중 `riseHolding` 7/10 · 올려만 둠 `riseIdle` 2/3 · **패널 내려도 `riseClosed` 1/1.5로 천천히 오름**(초당, 밤별 4/5 — 원작 DANGER LV 1, 유저 11-30 "A안 원작처럼") → **내려가는 건 달래기뿐**. **윤석 자리**: 무대(0칸 = 처음 위치) → `approachPoints` 1~N(N = 바로 앞), **따라오기**(유저 11-30 — 주사위는 너무 예측 불가): 위험도마다 목표 칸(칸 N개면 100/(N+1)마다 한 칸 — 5칸이면 17·33·50·67·83), `moveInterval` 2.5/2초(± `moveJitter` 0.5)마다 목표 쪽으로 한 칸씩 → "한 만큼 다가오고 달랜 만큼 물러남", 한 칸씩 늦어서 위치는 스파크로 확인. 다가올 때 키득(가까울수록 큼, `YunseokSounds` 임시). **달래기** 스페이스(패널 내렸을 때만) −15, 쿨 1.5초. **즉사** ① 바로 앞(N칸)인데 패널 내림 ② 위험도 100이 `stallLimit` 3초 이어짐(**패널 상관없이** — A안에선 내려도 오르니 안 달래고 버티면 끝없이 멈춘 상태가 생겨서) → GameOver("윤석"). DANGER LV 100 경고 깜빡도 패널 상관없이. 스파크 간격 5일차 ×1.6(드묾).
- **브레이커 글자·깎임(유저 11-27):** 꾹 누르는 동안 버튼 글자 RESTART → 퍼센트(0~99%)로 올라감(버튼 자식 TMP 자동, 다 고치면 `completeText` "Complete" + 흐림). 누르고 있지 않으면 패널 열림·닫힘 상관없이 `decayPerSecond` 8%/초로 깎이고 글자도 실시간으로 내려감. 윤석 깨어 있음은 매 프레임 확인(`Test Yunseok Override`를 플레이 중 바꿔도 바로 반영). 테스트로 3일차에 강제로 깨우면 밤별 값은 첫 활성 밤(4일차) 숫자를 씀(`ValueNight`). ⚠️ StorageRun `Passage Group`은 **들어가기 버튼이 든 관리실 쪽 그룹**이어야 함 — 전기실 나가기 그룹을 넣으면 나가기가 숨겨짐(11-27 실제로 겪음, 지금은 코드가 자동으로 바로잡고 경고).
- **패널 UI 훅(비워도 됨, 원작 SL 패널처럼):** `dangerBlocks`(원작 DANGER LV = 지금 오르는 정도: 내림 1 / 올림 2 / 수리 중 3, 100이면 빨갛게 깜빡) / `dangerFill`(0~100 막대 — 원작엔 없음, 테스트용) / `breakerIcons`(지도 위 아이콘, 고장 동안 빙글, 수리하면 사라짐) / `numberColumn`(계속 바뀌는 숫자 열 TMP). CRT 느낌·모니터 틀은 Phase 8.
- **씬:** MainGame.unity 안 회색 박스(새 씬 X — 씬을 바꾸면 관리실 상태가 날아감). StorageRun은 씬에 직접 붙여야 함.
- **테스트:** 플레이 중 StorageRun 컴포넌트 ⋮ → "테스트: 지금 정전 내기".

---

## 5. ⚠️ 함정 / 하지 말 것 (실제로 겪은 것들)

- **버튼 OnClick용 함수에 매개변수(기본값 포함)를 붙이지 말 것.** `StartReset()`을 `StartReset(float x = -1f)`로 바꿨더니 Unity 버튼이 함수를 못 찾아 아무 반응이 없었음(C# 기본값 매개변수는 Unity엔 그냥 "float 받는 함수"). 시간 지정이 필요하면 `StartResetFor(float)`처럼 **별도 함수**로.
- **새 참조 필드를 추가하면 씬에서 연결해야 함.** 안 하면 null이라 `if (x != null && ...)` 가드가 조용히 통과 → 기능이 그냥 안 되는 것처럼 보임. 씬 YAML에서 필드 줄이 있는지 확인.
- **씬에 저장된 Inspector 값이 코드 기본값보다 우선.** 코드 기본값을 바꿔도 이미 씬에 있는 컴포넌트엔 반영 안 됨 → 유저에게 Inspector 수정 요청하거나 씬 값 확인.
- **밤 숫자 필드를 스크립트마다 만들지 말 것.** `GameManager.Night`만 읽기(4번 머리말 참고).
- **테스트할 밤은 플레이 누르기 전에 바꿀 것.** 플레이 중에 `currentNight`를 바꾸면 밤 길이(Start에서 1회)·현승 첫 루트·현우 첫 허공 대기가 이전 밤 기준으로 남음 → 방문 횟수가 적게 나옴(2026-11-26 "3일차인데 현승·현우가 한 번씩만" 원인, §15.22). 로그 `=== 밤 N 시작` 줄로 확인.
- **`MovePoints` 부모를 옮기면 귀신 지점이 전부 같이 끌려감(12-04 실제로 겪음 — 약 59m 밀려서 연호·현우·김욱이 맵 밖으로).** 지점 하나를 옮길 땐 자식을 잡았는지 확인. Hierarchy에서 `MovePoints` 왼쪽 손 모양(Scene Picking)을 **Alt+클릭**하면 부모만 Scene 뷰에서 안 잡힘. Claude는 씬을 커밋하기 전에 무브포인트 위치를 이전 커밋과 비교할 것.
- **Debug.Log 폭주 = 렉.** 매 틱 로그 빼고 ★ 상태 전환 로그만.
- **⋮ 메뉴 테스트 직후 한 프레임이 0.33초쯤 길어짐 = 편집기 탓(게임 렉 아님, 12-08 확인).** 점프스케어 렉·달리기 끝 프레임처럼 타이밍을 볼 땐 "테스트: 2초 뒤 …" 메뉴로(그 사이 게임 화면 클릭). 감독이 0.1초 넘는 프레임마다 `렉 프레임 … 직전 프레임: …` 로그를 찍음.
- **카메라 복귀 버그(해결됨):** 어중간한 위치를 home으로 저장하면 이상한 데로 복귀. → homeLocalPos를 Start에서 1회 고정.
- **World Space Canvas 스케일:** 처음 만들면 거대함. Scale 0.001부터.
- **World UI 클릭 안 될 때:** GraphicRaycaster IgnoreReversedGraphics, 전체화면 RawImage의 Raycast Target, 저해상도 RT(4:3)와 화면(16:9) 종횡비 불일치 — UIRayCamera로 해결함(커밋 9f84e4e).
- **World 캔버스 Event Camera는 항상 `UIRayCamera`.** `PanelUI_Camera`(RT에 그리는 카메라)를 넣으면 마우스 좌표가 RT 픽셀 기준이 돼서 클릭이 어긋남. 또 **카메라에서 Near보다 가까운 버튼은 클릭 판정에서 무시됨**(IgnoreReversedGraphics) — CCTV 볼 때 모니터까지 약 30cm라 `UIRayCamera`·`PanelUI_Camera` Near 0.1로 해둠(§15.20).
- **TMP 글자는 가로·세로 크기가 같아야 안 깨짐.** 늘린 큐브(`CCTV_Screen` 등 비균일 스케일)의 자식이거나 Scale X≠Y면 세로획이 깨짐(TMP는 선명도를 세로 크기로만 계산).
- **URP 셰이더:** 외부 모델이 분홍/하양이면 URP/Lit로 바꾸고 Base Map 연결.
- **엔진A 5개 임계값은 문서 오해였음.** 원본은 임계값 하나 + Random(1~15).
- **테스트값 되돌리기:** aiLevel↑, naturalDrain↑, spawnDelay↓, bellLimitByNight 등으로 테스트함. 커밋 전 원래값 복구. 단 유저가 플레이해보고 의도적으로 바꾼 값(예: windowFrontTime 12초)은 되돌리지 말 것 — 애매하면 물어보기.
- **`.gitignore`:** `.DS_Store` 무시 추가함. `.claude/`(로컬 설정)는 커밋 안 함.

---

## 6. 남은 작업 (우선순위 순)

### 바로 할 수 있는 것
1. ~~배터리 방전 → 연호 점프스케어~~ → 완료(4.15 방전 암전 시퀀스).
2. ~~현승 §14 자동 발동~~ → 완료(화면 전환 즉시 OR 5초 자동, 구현노트 §15.10). 알려진 모서리: 패널 리셋 중 STRIKE1이면 패널이 안 닫힌 채 점프스케어 종료 — 테스트 때 확인.
3. ~~고장 알림~~ → 완료: 패널 FNAF3식 메뉴(§15.16) + **환기 오류 경보**(`VentAlarm` 빨간 경고등 + 임시 사이렌, 환기에만 — §15.17).
3-1. ~~CCTV UI도 World 캔버스로~~ → 완료(구현노트 §15.20). 모니터 World 캔버스 + PanelUI 고해상도 글자. UI 이미지 교체는 Phase 8(버튼 Image에 스프라이트만).
3-2. **⭐ CCTV UI 만들기 (12-24 유저 — 할 일에 추가):** 지금 CCTV 화면은 임시 버튼·글자. 실제 화면 디자인(지도식 카메라 버튼 배치, 카메라 이름, 배터리·고장 글자 등). 구조는 이미 World 캔버스(`CCTVWorldCanvas`, 버튼 Image에 스프라이트만 넣으면 됨 — §15.20), 글자는 `MonitorDisplay` 칸들.

### 밸런스
4. **밤 곡선 튜닝 — 진행 중(11-30~)** — ⭐ **12-24 첫 3·4·5일차 플레이(§15.49):** 셋 다 생존·0번 사망 → 3일차 현승·김욱 12시부터, 연호 창문앞 밤별 10/9/7.6초, 현우 더 자주(cycleTime 6·대기 줄임·4·5일 12시부터)·현승 R3 0.3/0.4/0.5(유저 Inspector — 씬 반영 확인 필요), 환기 오류 빈도는 그대로(유저). 그다음 다시 플레이. — 구조(밤별 배열)와 기획서 AI는 넣음(4·§15.15). ~~시간대(몇 시부터 + 밤이 깊을수록)~~ → 완료(§15.31, 가산 숫자는 초안). 남은 것: 숫자 미정인 배열 채우기(현승 워크패스, 김욱 노출, 준영 유예, 오디오 퍼펫 시간), windowFrontTime(약 12s), 비상 종(2회/60s), 현승 fixedNodeWaits, 카메라 에러 확률 — 직접 플레이하며 조정. 1일차 "12~1시 정적·4~6시 잔잔" 시퀀스도 아직.

### 귀신 마무리
5. ~~현우 스택별 효과~~ → 1차 완료(4.2·4.18, §15.18). 3스택 배선 고장은 **임시 20초 자동 복구** — 창고런 만들 때 `WiringFailure.Repair()` 연결. 관리실 진짜 조명 세팅(Realtime)은 유저가.
6. ~~현승 R3(환풍구)~~ → 1차 완료(4.1·4.2, §15.21 — 환풍구 자리 관리 포함). 씬 `routeR3` 노드 연결은 유저가. ~~STRIKE1 캐스케이드~~ → 완료(잔상식 = 현행 코드, 유저 확인).
7. ~~연호 흉포 토글~~ → 완료(4.11 흉포 토글, 정전 조건까지 연결).

### 시스템 (등뼈)
8. ~~창고런 = 전기실(윤석)만~~ → **완료**(1단계 54b79e8, 2단계 146037f, 유저 테스트 OK — 4.19, 구현노트 §15.26~29). 전기실 모델(주름관·큰 장비·빨간 램프 패널·천장 등)도 들어감.
   - **⭐ 남은 것 = 태블릿 UI 추가**(유저 11-30 — 할 일 목록에 적어두라고 함): 전기실 브레이커 패널 화면을 태블릿 UI로(원작 SL 패널처럼). `BreakerRoom`의 UI 훅(`dangerBlocks`·`dangerFill`·`breakerIcons`·`numberColumn`)에 연결 + 브레이커 버튼 초록(Pressed) 색을 우리 코드가 직접 칠하기(§15.28 — 유니티 버튼 색이 누른 채 나갔다 오면 꺼지는 문제).
   - ~~창고런 환풍구 모델링~~ → **완료(12-01, §15.38)**: `Office_StorageVent`(자식 `Vent_Cover`) + **`StorageVentCover.cs`** — 정전 중(창고 갈 수 있을 때)만 덮개가 방 쪽으로 툭 떨어져 열림, 복구되면 닫힘. 모델만 놓으면 `StorageRun`이 시작할 때 자동으로 붙임(12-01 — 안 붙여서 안 열렸음, 부모 이름 `Office_StorageVent…`만 — 이름만 보다가 Vents에 붙어 현우 환풍구 불빛을 켠 적 있음). **열려 있는 동안 조명 켜짐** — 모델 자식 Light 또는 이름 `StorageVentLight…`인 Light 자동. (옛 메모: 후면(zone 3) 창고 통로 환풍구를 Blender로. **창고에 갈 수 있을 때만 열려 있는 모델** — 평소엔 닫힘, 정전 중 통로 "들어가기" 버튼이 보이는 조건(`StorageRun`)일 때만 열림. 뚜껑(덮개)을 따로 떼어 만들어야 열고 닫기 가능.)
   - 그 밖엔 Phase 8(윤석 점프스케어 애니·진짜 키득/달래기 소리·램프 Bloom/빨간 조명)과 밸런스 숫자뿐.
9. ~~환기 에러~~ → 완료(4.14). 김욱·준영 원인, 연호 흉포, 경보까지 연결됨.

### 남은 귀신 (4마리)
10. ~~김욱~~ → 1차 완료(4.16). ~~준영~~ → 1차 완료(4.17). ~~윤진~~ → 삭제(§15.23). ~~윤석~~ → 완료(4.19 — 태블릿 UI만 남음, 위 8번).
11-1. ~~연호 원작식 재설계~~ → 완료(4.11, §15.24). 볼 것: 빼꼼 2.5초가 손에 맞는지, 종 횟수, 임시 소리 볼륨.
11-2. **맵 확장 (12-02, §15.40) — 코드·씬 완료(씬 파일로 확인), 플레이 테스트 대기.** + CCTV 좌우 회전(§15.41, 씬 CAM5·6·8). ⭐ 첫 플레이: 5일차 연호 여전히 빠름(시뮬 v2 평균 32초 — 원인 = AI 9 → 16 점프, §15.40 끝) → 12-03 유저 결정: **5일차 AI 12**. 3·4일차 플레이(§15.42): 3일차 연호 창문앞 0번(2시 시작 + AI 5) → **3일차 시작 1시**(유저), 김욱 AI 4일 5→4·5일 7→6(제안, 유저가 Inspector에서 — 씬 반영 확인 필요). 4일차는 창문앞 3번·비상 종 다 씀(OK), 김욱 공격 6·환기 오류 9로 바빴음. 그 밖에, 현승 루트 길어진 만큼 cycleTime/AI.

### 밤 진행 / 저장
11. **밤 진행 구조 — 코드 완료(11-30), 유저 씬 작업·테스트 대기**(구현노트 §15.30): `GameSession`(저장·씬 이동, static) / `TitleMenu`(Menu 씬 — 버튼 → 노이즈 → 유저가 만든 밤 카드 `LoadingGruop` → Loading) / `LoadingScreen`(Loading 씬 — MainGame 미리 불러오기) / `NightFlow`(MainGame 시작 밝아짐·6시·게임오버·엔딩, GameManager 오브젝트) / `MenuUI`(임시 화면 도구). 6시 생존 → Menu 카드 모드 → Loading → 다음 밤. 밤마다 MainGame을 새로 불러옴. 죽음 → 자동 타이틀, 6시 → 바로 다음 밤, 엔딩 = 임시 사진, ESC = 종료. **MainGame을 바로 플레이하면 Inspector `currentNight` 그대로**(테스트 방식 유지). ⭐ **씬 이름 = `Menu`(타이틀, 빌드 0) / `Loading`(로딩, 유저가 만들 예정) / `MainGame`(게임)** — 유저가 정함, `GameSession` 상수와 같아야 함(처음 Title/Main으로 짜서 "빌드 목록에 없음" 오류 났었음). 임시 글자는 영어(한글 TMP 폰트 없음). 남은 것: 1일차 포스트잇·3일차 통로 메모(UI).

### Phase 8 (그래픽·사운드 — 전부 맨 나중)
12. **환기 흐려짐 연출 교체** — 지금은 `VentilationSystem`이 검은 화면을 자동 생성(`blurOverlay` 칸은 **일부러 비워둔 것** — 유저가 칸을 숨기지 말고 남겨두라고 함). Phase 8에서: 직접 만든 연출(Canvas + CanvasGroup — 노이즈/비네트 등 여러 장 얹어도 alpha 하나로 같이 페이드)을 그 칸에 연결 / 이름 blur → fade 정리(실제론 어두워짐) / sortingOrder 100이라 점프스케어를 잠깐 가리는 문제 정리.
13. **방전 암전 연출 교체** — 진짜 오르골 소리(`BatteryBlackout.musicBoxClip`, 창문 쪽 3D 소리로), 덮개 깜빡임 대신 진짜 조명 끄기·창문 쪽 불빛 깜빡임, 연호 방전 암전 전용 점프스케어 애니.
14. 조명·저해상도 필터·3D 점프스케어 애니(죽음마다 고유 애니·사운드·카메라워크)·종소리/비상 종소리/거부음·CAM02 창고 소리(현승 와장창 등)·환풍구 앰비언스·ProBuilder 맵·에러 패널 UI(FNAF3 시스템 리셋 메뉴, 에러 항목 빨간 점멸)·리셋 진행 바·JumpscareManager(즉사>비즉사 우선순위)·개발 로그 정리.

---

## 7. 문서 위치 (`Assets/Mds/`)
- 기획서: `독서실_경비_기획서_이름스왑.md` (스왑본)
- 귀신 행동상세: `귀신_행동상세_이름스왑.md`
- 구현노트: `구현_노트_이름스왑.md` (§8~14: 리셋 패널, 점프스케어, 맵 방식, 연호 종, 카메라 에러, 준영 재설계, 현승 자동 트리거 / **§15: 2026-11-24 결정 정리**)
- **기획/귀신 관련 판단은 반드시 이 문서들 먼저 확인 후.** 문서 간 충돌 시 더 최근 결정(구현노트 > 기획서, §15 > 이전 절)이 우선이지만, 애매하면 유저에게 확인.
- 비상 종은 기획서에 없고 구현노트 §15.6에만 있음.

---

## 8. 한 줄 요약 (스타일)
한국어로, 따뜻하고 격려하며, 설계 규율과 좋은 발견을 칭찬하되, **대등한 협업자로서 비판적으로 함께 사고**한다. 알고리즘을 말로 먼저 확인 → 유저 이해 확인 → 한글 주석 코드(작게 쪼개거나 통파일 교체). 클릭 단위 Unity 안내. 문서 없이 추측 금지. 메커니즘 먼저, 그래픽은 Phase 8. 한 일은 확인한 것만 했다고 말한다.
