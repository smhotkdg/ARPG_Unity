# UI 고치는 법 (u0.11.0~)

UI는 **프리팹이 원본**이다. 모양(위치·크기·색·글꼴·장식)은 프리팹에서 고치고, 코드는 값만 넣는다.

| 무엇 | 어디 |
|---|---|
| 화면 | `Assets/_Project/UI/Prefabs/Screens/*.prefab` |
| 공용 위젯 (버튼·칸·줄·카드…) | `Assets/_Project/UI/Prefabs/Widgets/*.prefab` |
| 화면 ID → 프리팹·층 | `Assets/_Project/UI/UiScreens.asset` |
| 희귀도·원소 색, 커서 | `Assets/_Project/UI/UiColors.asset` |
| 미리보기 샘플 | `Assets/_Project/UI/Samples/*.asset` |
| 캔버스·EventSystem | `Assets/_Project/Resources/UiRoot.prefab` (씬에는 이것만) |

미리 보기: `Scenes/UI_Gallery.unity`를 열고 플레이한다.
- 왼쪽 목록에서 화면이나 위젯을 고른다.
- 위쪽 버튼으로 샘플을 바꾼다(가방 가득·긴 이름·빈 상태…).
- 프리팹 편집 중에는 루트를 선택하고 Inspector의 **Preview Sample**이나 샘플 이름 버튼을 누른다. 넣은 샘플 값은 저장할 때 원래대로 돌아간다.

---

## 1. 위치·크기만 바꾸기
1. 프리팹을 연다(Project 창에서 더블클릭).
2. 옮기거나 크기를 바꾼다. 레이아웃 그룹 안에 있는 것은 `Layout Element` 값을 바꾼다.
3. 저장(Ctrl+S). 끝.

## 2. 모든 버튼 모양 바꾸기
1. `Widgets/Button.prefab`을 연다.
2. 배경(`UiBox`의 채움·테두리), 글자(`Label`), 눌림·호버 모양(`On`·`Hover` 자식)을 고친다.
3. 저장하면 모든 화면의 버튼이 바뀐다. 변형(`Button_Primary`·`Button_Danger`·`Button_Small`)은 바꾼 부분만 덮어쓰고 나머지는 따라간다.

## 3. 슬롯의 "잠김" 모양 바꾸기
1. `Widgets/Slot.prefab`(또는 `EquipSlot`·`ItemCell`)을 연다.
2. 루트의 `UiStateSwitch`를 보면 상태 이름(`Normal`·`Locked`·…)과 그때 켜지는 자식이 적혀 있다.
3. `Locked` 상태에서 켜지는 자식을 꾸민다(그림·색·자물쇠 아이콘 추가 등). 상태 자식 안의 `UiStateLook`은 켜질 때 색·투명도를 바꾼다.

## 4. 화면 하나를 통째로 새로 만들기
1. 기존 화면 프리팹을 복제한다(Ctrl+D). 예: `Screens/Town.prefab` → `Town_New.prefab`.
2. 마음대로 꾸민다. View가 쓰는 오브젝트(아래 6번)만 남겨 두면 된다.
3. 루트의 View 컴포넌트에서 **Auto Bind**를 누른다. 이름이 같은 자식을 찾아 연결한다. 빈 칸은 Inspector에 빨갛게 나온다.
4. `UiScreens.asset`에서 그 화면 ID(예: `town`)의 Prefab 칸을 새 프리팹으로 바꾼다. 코드는 고치지 않는다.
5. `Tools/UI/Validate` → 0건인지 확인한다.

## 5. 장식 추가
- 아무 자식이나 추가하면 된다(그림·글자·테두리). 코드와 상관없다.
- 장식 글자는 TextMeshPro의 **Raycast Target을 끈다**(클릭을 가로채지 않게). 검사기가 확인한다.

## 6. 하면 안 되는 것
- **View가 참조하는 오브젝트를 지우지 않는다.** 화면 루트를 선택하면 Hierarchy에 그 오브젝트들이 굵은 주황 글씨로 "← View 참조 (지우지 마세요)"로 표시된다.
  - 지워도 게임은 멈추지 않는다. 그 기능만 꺼지고 콘솔에 경고가 한 번 나온다.
- **위젯 프리팹 연결을 끊지 않는다(Unpack 금지).** 끊으면 2번처럼 한 곳에서 바꾸는 것이 그 화면에는 적용되지 않는다.
- 이름은 PascalCase(`CloseButton`), 기본 이름(`GameObject`·`Image`·`Text`) 금지, 계층 깊이 6 이하. 검사기가 확인한다.
- 레거시 `Text` 컴포넌트 대신 TextMeshPro를 쓴다(한글 글꼴·대체 글꼴이 연결돼 있다).

---

## 검사·확인 도구
| 메뉴 | 하는 일 |
|---|---|
| `Tools/UI/Validate` | 아래 항목을 콘솔에 적는다. 줄을 클릭하면 그 오브젝트가 표시된다. 0건이어야 한다. |
| `Tools/UI/Gallery Scene` | 갤러리 씬의 화면·위젯·샘플 목록을 새로 채운다(없으면 만든다) |
| `Tools/UI/Capture Gallery` | `docs/screenshots/u0.11.0/<해상도>/`에 화면·샘플별 PNG(1280·1920·2560) |
| `Tools/UI/Make Missing Samples` | 기본 샘플 에셋 중 없는 것만 만든다(고친 샘플은 그대로) |
| `Tools/UI/Setup/1~3` | 1회용: TMP Essentials, 글꼴 에셋, 기본 스프라이트 |

`Tools/UI/Validate`가 보는 것:
- 비어 있는 필수 참조
- Missing Script
- 깊이 초과, 이름 규칙
- 레거시 Text, 장식 글자의 Raycast Target, 투명 글자
- 한글(대체) 글꼴이 없는 TMP 글꼴
- `UiScreens` 항목
- View 스크립트 줄 수와 금지 코드

EditMode 테스트 `UiPrefabTests`도 같은 규칙을 확인한다. 거기에 더해 모든 화면에 샘플을 넣어 본다.

## 샘플 에셋 만들기
Project 창 → Create → Game → UI Sample.
- `View`: 받을 View 이름(`TooltipView` 등)
- `Lines`: 한 줄에 하나씩 쓴다.
  - `스타일|글자`: 예 `Section|능력치`, `Mod|+12% 피해`
  - `키=값`: 표 줄
  - `[버튼]`
  - `-`: 빈 줄
- `Count`: 반복 요소 수. 0이면 빈 상태다.
- `Value`: 0~1 비율
- `Number`: 큰 수
