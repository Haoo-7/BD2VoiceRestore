<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="./assets/readme/hero-dark.ko.webp">
    <img src="./assets/readme/hero-light.ko.webp" width="100%" alt="BD2VoiceRestore — 브라운더스트2 3.5주년 스탠드얼론 PC 클라이언트 구 음성 복구 모드, 인게임 기본 설정 화면에서 바로 전환 가능">
  </picture>
</p>

<p align="center">
  <a href="./README.md">中文</a> ·
  <a href="./README.en.md">English</a> ·
  <a href="./README.ja.md">日本語</a> ·
  <b>한국어</b>
</p>

<p align="center">
  <a href="https://github.com/Haoo-7/BD2VoiceRestore/releases"><img src="https://img.shields.io/github/v/release/Haoo-7/BD2VoiceRestore?label=%EB%8B%A4%EC%9A%B4%EB%A1%9C%EB%93%9C&color=075985&labelColor=454545&style=flat" alt="다운로드"></a> <img src="https://img.shields.io/badge/%EA%B2%8C%EC%9E%84%20%EB%B2%84%EC%A0%84-3.5%EC%A3%BC%EB%85%84%20PC%20v2.40.15-075985?style=flat&labelColor=454545" alt="게임 버전: 3.5주년 PC v2.40.15"> <img src="https://img.shields.io/badge/%EC%A7%80%EC%9B%90%20%ED%99%98%EA%B2%BD-Windows%20%28x64%29-075985?style=flat&labelColor=454545" alt="지원 환경: Windows (x64)">
  <br>
  <img src="https://img.shields.io/badge/%ED%95%84%EC%88%98%20%ED%94%84%EB%A0%88%EC%9E%84%EC%9B%8C%ED%81%AC-BepInEx%205%20%28x64%29-075985?style=flat&labelColor=454545" alt="필수 프레임워크: BepInEx 5 (x64)"> <img src="https://img.shields.io/badge/%EC%A0%84%ED%99%98%20%EB%AA%A8%EB%93%9C-%EC%98%A4%EB%A6%AC%EC%A7%80%EB%84%90%20%7C%20%ED%95%98%EC%9D%B4%EB%B8%8C%EB%A6%AC%EB%93%9C%20%7C%20%EA%B3%B5%EC%8B%9D-075985?style=flat&labelColor=454545" alt="전환 모드: 오리지널 | 하이브리드 | 공식"> <a href="https://github.com/Haoo-7/BD2VoiceRestore/blob/main/LICENSE"><img src="https://img.shields.io/badge/MIT-075985?style=flat" alt="MIT"></a>
</p>

**《브라운더스트2》 3.5주년 스탠드얼론 PC 클라이언트**에서는 88개의 일본어 캐릭터 보이스 팩 중 80개가 `1.4 KB` 빈 껍데기(더미) 파일로 교체되었습니다. 이 모드를 설치하면 기존 성우들의 음성을 모두 되돌릴 수 있습니다.
<sub>대응 게임 버전 v2.40.15 · Mod v1.2.5</sub>

<p align="center">
  <img src="./assets/readme/settings.webp" width="100%" alt="인게임 스크린샷: 기본 설정 메뉴의 언어 탭, 파란색 박스로 표시된 '보이스 팩(语音包)' 항목이 추가되어 오리지널 / 하이브리드 / 공식 전환 가능">
</p>

<p align="center"><sub>인게임 스크린샷 · 파란색 박스 줄만 모드가 추가한 항목이며 나머지는 게임 기본 UI입니다 (현재 인게임 모드 버튼은 중국어 원문으로 표시됨: 原版 / 混搭 / 官方)</sub></p>

## 주요 기능

구버전 클라이언트의 오디오를 옮겨 오거나, 리패킹하거나, 게임 파일을 덮어쓰지 않습니다——런타임에 번들 경로만 공식 CDN의 오리지널 보이스 팩으로 리다이렉트할 뿐입니다.

따라서 기존 성우의 음성을 다시 들으면서도 **스탠드얼론 PC 클라이언트 전용 R18 일러스트와 연출 수위를 그대로 유지**할 수 있습니다. 시크릿 이벤트 / 상호작용(心契之约)의 일본어 음성도 온전히 보존되며, 코드 단에서 음소거되었던 스토리 팩 대사 역시 다시 소리가 나게 됩니다.

## 설치 방법

**① BepInEx 5 (x64) 설치**

[BepInEx Releases](https://github.com/BepInEx/BepInEx/releases)에서 `BepInEx_win_x64_5.4.23.x.zip`을 다운로드한 뒤 게임 루트 폴더(`BrownDust II.exe`와 같은 위치)에 압축을 풉니다 (`winhttp.dll`과 `BepInEx` 폴더가 있는지 확인하세요).

게임을 한 번 실행해 설정 파일을 생성한 뒤, `BepInEx\config\BepInEx.cfg`를 열어 `[Chainloader]` 아래의 이 항목을 `true`로 변경합니다:

```ini
[Chainloader]
HideManagerGameObject = true
```

> [!IMPORTANT]
> 이 옵션은 **반드시 켜야 합니다**. Unity 2022는 씬 전환 시 플러그인 매니저 GameObject를 파괴하므로, 켜지 않으면 씬이 바뀐 뒤 플러그인이 작동을 멈춥니다.

**② 플러그인 넣기**

[Releases](https://github.com/Haoo-7/BD2VoiceRestore/releases)에서 `BD2VoiceRestore.dll`을 다운로드하여 아래 경로에 넣습니다:

```text
<게임 루트>\BepInEx\plugins\BD2VoiceRestore\BD2VoiceRestore.dll
```

**③ 게임 실행**

처음 로드하거나 일본어 음성으로 다시 전환할 때, 게임 내장 Addressables가 아직 캐시되지 않은 오리지널 보이스 팩을 공식 CDN에서 자동으로 내려받습니다. **최초 1회만 몇 초 정도 걸릴 수 있으며**, 이후에는 로컬 캐시로 즉시 재생됩니다.

**삭제 방법**: `BepInEx\plugins\BD2VoiceRestore` 폴더 전체를 지우기만 하면 게임이 즉시 원래 상태로 돌아갑니다 (플러그인은 어떤 게임 파일도 수정하거나 덮어쓰지 않습니다).

### 간편 설치: AI 에이전트에게 맡기기

로컬 명령 실행이 가능한 AI 에이전트(Antigravity, Claude Code, Codex, Cursor 등)를 사용 중이라면 저장소 링크와 아래 문구를 그대로 전달해 게임 폴더 탐색부터 다운로드 및 설정까지 자동으로 처리할 수 있습니다:

```text
이 저장소의 안내에 따라 《브라운더스트2》 스탠드얼론 PC 클라이언트용 구 음성 복구 플러그인 BD2VoiceRestore를 설치해 주세요:
https://github.com/Haoo-7/BD2VoiceRestore

요구 사항:
1. 이 PC에서 게임 설치 폴더(BrownDust II.exe가 있는 경로)를 찾고, 현재 게임이 실행 중이 아닌지 확인합니다.
2. 게임 폴더에 BepInEx 5 (win_x64)가 아직 설치되어 있지 않다면 BepInEx Releases에서 다운로드해 게임 루트에 압축을 풉니다.
3. 이 저장소의 Releases에서 최신 BD2VoiceRestore.dll을 다운로드하거나(또는 소스를 받아 scripts/build.ps1로 빌드) <게임 루트>\BepInEx\plugins\BD2VoiceRestore\BD2VoiceRestore.dll 경로에 배치합니다.
4. <게임 루트>\BepInEx\config\BepInEx.cfg의 [Chainloader] 아래에서 HideManagerGameObject = true로 설정되어 있는지 확인합니다(파일이 아직 생성되지 않았다면 게임을 한 번 실행하도록 안내하거나 설정을 미리 생성합니다).
5. 설치가 완료되면 확인 결과와 수행한 단계를 알려주세요.
```

## 인게임 전환 (3가지 모드)

전환 옵션이 공식 UI와 동일한 스타일로 게임 기본 설정 화면 안에 자연스럽게 들어가 있어 단축키를 외우거나 별도 창을 띄울 필요가 없습니다.

**설정 → 언어** 화면의「음성 언어」아래에 **보이스 팩**(`语音包`) 항목이 추가됩니다:

| 모드 | 동작 방식 | 추천 상황 |
| --- | --- | --- |
| **오리지널 (`原版`)** `FullOriginal` | 오리지널 팩이 존재하는 모든 캐릭터·인연 손님·NPC·스토리에 구버전 성우 적용. 오리지널 팩이 없는 완전 신규 캐릭터(예: `021001`)는 자동으로 신버전 사용 | 예전 감성 그대로 듣고 싶을 때 (기본값) |
| **하이브리드 (`混搭`)** `HybridFallback` | `1.4 KB` 빈 파일로 대체된 팩만 구버전으로 복구. 공식에서 실제 신버전 재녹음 팩이 적용된 캐릭터는 새 성우 유지 | 공식 신규 녹음도 함께 유지하고 싶을 때 |
| **공식 (`官方`)** `OfficialR18` | 3.5주년 공식 기본 음성을 그대로 사용 | 즉석 A/B 비교용 |

옆의 **`?`** 버튼을 누르면 언제든 3가지 모드 설명 팝업을 볼 수 있습니다. 전환 시 **캐릭터 음성은 즉시 핫 리로드**되며, 스토리와 인연 손님은 나갔다가 다시 입장하면 적용됩니다.

## 적용 범위

| 콘텐츠 | 공식 스토어 버전 | 스탠드얼론 PC 기본 상태 | 본 플러그인 적용 후 |
| --- | --- | --- | --- |
| **캐릭터 음성** | 기존 음성 | 순차 재녹음 중 (일본어 팩 88개 중 80개가 빈 더미) | 전체 구 음성 복구 (완전 신규 캐릭터는 자동 폴백) |
| **스토리 / 팩 음성** | 기존 음성 | 미제공 (코드에서 `VoiceVersion == 1`로 음소거) | 대화 및 컷신 Timeline의 음소거 차단 해제 |
| **인연 손님 음성** | 기존 음성 | 순차 재녹음 중 (일본어 팩 16개 모두 빈 더미) | 구 음성 복구 (하이브리드 시 적용 여부에 따라 보완) |
| **시크릿 이벤트 (心契之约)** | 일본어 음성 미제공 | 일본어 음성 제공 | 전용 패스스루 보호로 온전하게 유지 |
| **R18 일러스트** | 일반 수위 | R18 수위 | 스탠드얼론 PC판 R18 화면과 연출 그대로 유지 |

## 동작 원리

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="./assets/readme/how-it-works-dark.ko.svg">
    <img src="./assets/readme/how-it-works.ko.svg" width="100%" alt="동작 흐름도: Addressables의 file.json을 읽어 팩 이름과 바이트 크기 인덱스를 만들고, 선택한 모드에 따라 번들 경로를 오리지널 팩으로 리다이렉트한 뒤 FMOD로 전달하며 언로드 시에도 동일한 매핑 사용">
  </picture>
</p>

플러그인 시작 시 `persistentDataPath\com.unity.addressables\file.json`을 한 번 읽어 **팩 이름 → 바이트 크기** 인덱스를 구축합니다 (읽기 전용, 수정 시간 캐시 포함). 이후 Harmony로 `SoundManager`의 로드 및 언로드 진입점을 후킹해, 요청 경로를 `오리지널` / `_R18` 두 후보로 정규화한 뒤 현재 모드에 맞는 쪽을 반환합니다.

의도적인 설계 포인트:

- **로드와 언로드가 동일한 매핑을 사용**합니다. 그렇지 않으면 언로드 시 한 번도 로드한 적 없는 경로를 해제하려 하여 뱅크 누수나 오작동이 발생합니다.
- **`VoiceVersion`을 강제로 `0`으로 반환**해 스토리 팩의 음소거 판정을 해제하면서도, `IsCanPlayVoiceSound` 내부에서 깊이 카운터(depth counter) 기반 패스스루를 적용해 **시크릿 이벤트(心契之约)의 일본어 음성이 실수로 꺼지지 않도록 보호**합니다.
- **`OfficialR18` 모드는 경로에 전혀 개입하지 않아** 깔끔한 비교 대조군 역할을 합니다.

## 설정 항목

최초 실행 후 `BepInEx\config\com.bd2.voicerestore.cfg` 파일이 생성됩니다:

| 설정 항목 | 기본값 | 설명 |
| --- | --- | --- |
| `Mode` | `FullOriginal` | `FullOriginal` / `HybridFallback` / `OfficialR18` |
| `StubThresholdBytes` | `51200` | 하이브리드 모드에서 빈 더미 팩을 판별하는 용량 임계값 (기본 50 KB, 더미 팩은 약 1.4 KB) |
| `EnableDebugLogs` | `true` | 경로 리다이렉트 내역을 `BepInEx\LogOutput.log`에 기록할지 여부 |
| `ShowFloatingButton` | `false` | 화면 독립 플로팅 바 표시 여부 (기본 꺼짐, 인게임 설정 UI 사용) |
| `ToggleHotkey` | `F8` | `ShowFloatingButton = true`일 때 플로팅 바 표시/숨김 단축키 |

## 자주 묻는 질문 (FAQ)

<details>
<summary><b>설치했는데 소리가 전혀 나오지 않나요?</b></summary>

순서대로 확인해 주세요: ① `BepInEx.cfg`의 `HideManagerGameObject`가 `true`인지, ② `LogOutput.log`에 `[BD2 Voice Restore] Loaded` 문구가 있는지, ③ DLL을 `plugins\` 루트가 아니라 `plugins\BD2VoiceRestore\` 하위 폴더에 넣었는지 확인하세요.
</details>

<details>
<summary><b>게임 업데이트 후 플러그인이 작동하지 않으면 어떻게 하나요?</b></summary>

플러그인이 `SoundManager`와 Addressables의 내부 구조를 후킹하기 때문에 메이저 업데이트 후 시그니처가 어긋날 수 있습니다. 먼저 [Releases](https://github.com/Haoo-7/BD2VoiceRestore/releases)에 새 버전 대응 빌드가 올라왔는지 확인해 DLL만 교체하세요. **BepInEx를 재설치할 필요가 없으며**, 보이스 팩을 다시 다운로드할 필요도 없습니다 (로컬 캐시가 그대로 유지됩니다). 로그에 `Target method not found, skipping patch`가 뜬다면 바로 이 경우입니다.
</details>

<details>
<summary><b>모드를 바꿨는데 반응이 없나요?</b></summary>

캐릭터 음성은 즉시 핫 리로드되지만, **스토리와 인연 손님은 나갔다가 해당 콘텐츠에 다시 진입해야** 보이스 팩이 새로 로드됩니다. 또한 특정 모드로 처음 전환할 때는 게임이 CDN에서 미캐시 번들을 내려받는 중일 수 있으니 잠시 후 다시 시도해 보세요.
</details>

<details>
<summary><b>로그는 어디에서 확인하나요?</b></summary>

`<게임 루트>\BepInEx\LogOutput.log`입니다. `EnableDebugLogs`가 켜져 있으면 모든 경로 리다이렉트가 `[AddOrLoadBank] (FullOriginal) 기존 경로 -> 새 경로` 형태로 기록되므로 문제 해결 시 `->`로 검색하면 됩니다.
</details>

## 개발자 안내: 로컬 빌드

전체 .NET SDK 없이도 PowerShell 7에 내장된 Roslyn으로 게임 폴더를 대상으로 바로 컴파일할 수 있습니다:

```powershell
# 1. 빌드 (게임 폴더 자동 탐색, $env:BD2_GAME_DIR 또는 -GameDir로 지정 가능)
pwsh -NoProfile -File .\scripts\build.ps1

# 2. 로컬 실제 file.json 및 Assembly-CSharp.dll 기반 자동화 테스트 실행
pwsh -NoProfile -File .\scripts\test.ps1

# 3. 게임 폴더에 배포 (BepInEx 5 설치 필요, 또는 -BepInExSource <경로> 전달)
pwsh -NoProfile -File .\scripts\install.ps1

# 플러그인만 제거 (BepInEx 유지)
pwsh -NoProfile -File .\scripts\install.ps1 -Uninstall

# 플러그인 및 BepInEx 완전 제거
pwsh -NoProfile -File .\scripts\install.ps1 -Uninstall -RemoveBepInEx

# (선택) 공식 CDN에서 오리지널 보이스 팩 오프라인 백업
pwsh -NoProfile -File .\scripts\backup-voices.ps1 -OutDir .\BD2_VoiceBackup -Language JP
```

코드 구조:

| 파일 | 역할 |
| --- | --- |
| `Plugin.cs` | 진입점, 설정 바인딩, Harmony 초기화 |
| `VoiceBundleIndex.cs` | `file.json` 파싱 및 3가지 모드별 팩 선택 로직 |
| `VoiceRestorePatches.cs` | 경로 리다이렉트, 음소거 해제, 핫 리로드 |
| `NativeSettingUIIntegration.cs` | 기본 설정 화면 UI 주입 |
| `VoiceSwitcherUI.cs` | 선택적 플로팅 바 (`ShowFloatingButton`) |

## 로드맵

- [x] 오리지널 / 하이브리드 / 공식 3가지 보이스 팩 모드 전환 및 즉시 핫 리로드
- [x] 스탠드얼론 PC 클라이언트 스토리 팩 음소거 해제, 시크릿 이벤트 일본어 음성 및 R18 일러스트 유지
- [x] 게임 기본 설정 화면 통합 (`설정 → 언어 → 보이스 팩 [?]`) 및 공식 스타일 툴팁
- [x] 공식 CDN 오리지널 보이스 팩 무손실 오프라인 추출 백업 스크립트 (`scripts/backup-voices.ps1`)
- [ ] **`LocalVoiceBackupDir` 로컬 오프라인 직접 로드**: 향후 공식 서비스 종료나 CDN에서 구 보이스 팩이 내려가는 상황에 대비해 로컬 백업 폴더 우선 로드 로직 추가 예정——`FMODUnity.RuntimeManager.LoadBankFile`로 로컬 `.bytes` 파일을 직접 불러오고 CDN 다운로드를 건너뛰어 오프라인 백업을 영구적으로 사용할 수 있게 합니다.

## 범위 및 면책 조항

- 로컬 FMOD 음성 경로 라우팅, 스토리 음소거 차단 및 설정 화면 UI만 수정하며, **어떠한 네트워크 통신·수치·전투 로직도 건드리지 않습니다**.
- 온라인 게임 클라이언트에 대한 모든 인젝션은 이론상 공식 서비스 이용약관(ToS)에 위배될 수 있으므로, 사용자 본인의 판단하에 이용해 주세요.
- 본 프로젝트의 소스 코드는 [MIT License](./LICENSE)로 공개되어 있습니다.
