# Dynamic Production

[English](README.md) · [Paradox Mods](https://mods.paradoxplaza.com/mods/170618/Windows)

Dynamic Production 1.2.0 adjusts local production to city demand in Cities: Skylines II. Open the production button to select automatic or manual multipliers. The panel follows the game language and displays English for locales other than Korean.

Cities: Skylines II에서 도시의 생산·소비에 따라 생산 배율을 조절하는 모드입니다. 게임 왼쪽 위의 생산 아이콘을 누르면 **동적 생산 현황**에서 자원별 일일 생산량과 소비량, 실제 적용 배율을 볼 수 있습니다.

## 게임에서 배율 바꾸기

채취 자원 10종과 일반 산업의 배율을 각각 정할 수 있습니다. **배율 설정** 열에서 원하는 항목의 **자동** 버튼을 누르고 1~5배 사이의 값을 0.25배 단위로 선택하세요. 일시정지 중에도 바로 반영됩니다. 예를 들어 면화에서 **2배**를 선택하면 버튼이 **수동 2배**로 바뀌고 나머지 항목은 각자의 설정을 따릅니다.

**자동**으로 돌아가면 마지막으로 지정한 배율에서 다음 수급 판단을 이어갑니다. 자동·수동 선택과 배율은 도시를 저장할 때 함께 기록됩니다.

키보드로 배율 선택기를 열면 현재 설정에 초점이 놓입니다. 좌우 방향키로 값을 고르거나 Home과 End로 처음·마지막 값으로 이동합니다. Enter 또는 Space로 적용하고 Esc로 선택기를 닫을 수 있습니다.

## 생산 조절

게임이 집계한 일일 생산량·소비량을 게임 시간 45분마다 읽고, 여덟 차례의 합계로 다음 배율을 결정합니다.

| 최근 6시간의 관측 | 다음 배율 |
| --- | --- |
| 현지 생산이 있고 생산량이 소비량의 90% 미만 | 0.25배 올림 |
| 생산량이 소비량의 90% 이상, 120% 미만 | 유지 |
| 생산량이 소비량의 120% 이상이거나 현지 생산 또는 소비가 0 | 0.25배 내림 |

범위는 1~5배입니다. 광석·석탄·석재·원유·곡물·채소·가축·면화·생선·원목은 각 채취 레시피를 조절합니다. 일반 산업은 현지 생산과 소비가 모두 있는 가공품·사무 생산품을 합산해 게임의 공통 산업 효율을 조절합니다. 소비량은 게임 생산 패널과 같은 집계 기준을 사용합니다. 거래가 성사되지 않은 잠재 수요는 이 수치에 잡히지 않습니다.

처음 여는 도시는 1배에서 시작합니다. 다음 판단까지 쌓인 관측값도 도시 세이브에 저장합니다. 다른 도시로 이동하거나 모드를 종료할 때는 직접 바꾼 값을 복원합니다. Production Master가 함께 로드된 경우 배율 변경을 중단합니다.

## 수정과 빌드

Dynamic Production 1.2.0은 Windows용 Cities: Skylines II 1.7.0f1의 게임 DLL로 빌드하고 검증했습니다. 배율 범위, 조절 폭, 수급 판정은 `src/ProductionPolicy.cs`에 있습니다. 게임이 설치된 PC에서 PowerShell 7로 저장소 폴더를 열어 실행하세요.

```powershell
.\build.ps1
.\verify.ps1
```

Node.js에서 `node verify-ui.mjs`를 실행하면 언어 전환과 키보드 배율 선택을 게임 실행 없이 검사할 수 있습니다.

기본 Steam 라이브러리 이외의 위치에 게임을 설치했다면 두 명령에 모두 `-GamePath`로 게임 폴더를 지정하세요. 검증 스크립트는 자동 배율의 경곗값, 수동 설정 후 자동 재개, 이전 저장 형식과의 호환성을 검사합니다.

게임을 종료한 뒤 빌드로 생성된 `dist/DynamicProduction` 폴더를 `%USERPROFILE%\AppData\LocalLow\Colossal Order\Cities Skylines II\Mods` 아래에 복사하고 게임을 시작합니다.
