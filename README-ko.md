# Athletic Game

[English](README-en.md) | [日本語](README-ja.md) | [한국어](README-ko.md) | [简体中文](README-zh-CN.md) | [繁體中文](README-zh-TW.md)

닌텐도 스위치 프로 컨트롤러(키보드도 가능)로 즐기는 Windows용 6단계 장애물 코스 게임입니다. 한 번도 떨어지지 않고 모든 스테이지를 돌파해 완전 제패에 도전하세요. Unity로 제작했습니다.

> 이 게임은 비공식 팬 제작 작품이며, 특정 TV 프로그램이나 방송사와 아무런 관련이 없습니다.

## 다운로드 및 설치

1. [Releases](../../releases)에서 설치 프로그램을 다운로드합니다.
   - `Athletic_Game-v1.0.2-installer-64bit.exe` — 64비트 Windows용(대부분의 PC)
   - `Athletic_Game-v1.0.2-installer-32bit.exe` — 32비트 Windows용
2. 실행합니다. 설치 언어는 Windows 표시 언어에 자동으로 맞춰지며(지원하지 않으면 일본어) 첫 화면에서 바꿀 수 있습니다(日本語 / English / 한국어 / 简体中文 / 繁體中文).
3. 기본값: **모든 사용자에게 설치** = 켜짐, **바탕 화면 바로 가기 만들기** = 꺼짐, 설치 위치 = `<시스템 드라이브>:\Program Files\Athletic-Game\`(변경 가능).
   - 모든 사용자용 설치나 Program Files 같은 보호된 폴더에 설치하려면 관리자 권한이 필요합니다. 이 경우 설치 버튼에 UAC 방패 아이콘이 표시되고 Windows 확인 창이 나타납니다. "모든 사용자에게 설치"를 끄고 직접 쓸 수 있는 폴더(기본 `%LOCALAPPDATA%\Programs\Athletic-Game`)를 선택하면 관리자 권한 없이 설치할 수 있습니다.
4. 프로 컨트롤러를 연결(USB 또는 블루투스)하고 시작 메뉴에서 **Athletic Game**을 실행합니다.

사양: Windows 10/11. v1.0에는 기존 zip 버전(`AthleticGame-v1.0-win64.zip`)도 남아 있습니다.

## 스테이지

| # | 스테이지 | 플레이 방법 |
|---|---|---|
| 1 | 퀸튜플 스텝 | 버튼을 길게 눌러 파워를 모으고 떼면 점프. 가라앉는 발판을 건너기 |
| 2 | 통나무 균형 | 기울어진 방향으로 왼쪽 스틱을 눕혀 14초간 균형 유지 |
| 3 | 새먼 래더 | 왼쪽 스틱을 아래→위로 튕겨 8단 오르기 |
| 4 | 점프 행 | 진자가 앞쪽 정점에 왔을 때 버튼 누르기 |
| 5 | 워프드 월 | L/R을 번갈아 연타해 가속하고 초록 구역에서 점프, 마지막은 연타로 기어오르기 |
| 6 | 로프 클라임 | L/R을 번갈아 연타해 오르기. 같은 쪽 연타는 악력 감소 |

실패하면 해당 스테이지 처음부터 다시 시작합니다. 최고 기록은 컨티뉴 없이 클리어한 경우에만 저장됩니다.

## 조작

| 동작 | 프로 컨트롤러 | 키보드 |
|---|---|---|
| 결정 / 점프 | B / A / Y / X | Space, Enter, Z |
| 균형 / 래더 | 왼쪽 스틱(십자 버튼 가능) | 방향키 |
| 연타 | L / ZL 과 R / ZR | A 와 D |
| 타이틀로 돌아가기 | + 버튼 | Esc |

성공·실패 시 컨트롤러가 진동합니다.

## 소스에서 빌드

1. Unity 6000.0.62f1을 설치합니다(Unity 2022.3 LTS 이상에서도 동작할 것으로 예상됩니다).
2. 이 저장소를 Unity 프로젝트로 엽니다(Input System 패키지는 자동으로 설치됩니다).
3. 재생 버튼으로 실행하거나 `Unity -batchmode -quit -projectPath . -executeMethod BuildScript.BuildWindows64` 로 `Build/win64/`에 빌드합니다.

이미지 소재는 `Assets/Resources/Sprites/`에 있으며 같은 이름의 파일로 교체할 수 있습니다. `python Tools/make_assets.py`(Pillow 필요)로 다시 생성할 수도 있습니다.
