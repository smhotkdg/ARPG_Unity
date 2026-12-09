# 웹 게임 계층 ↔ Unity 대응표 (U2~)

Core(`src/core`) 대응은 [core-map.md](core-map.md). 이 문서는 그 위 계층(`src/game`, `src/view`, `src/audio`, `src/scenes`, `src/ui`)을 다룬다.

규칙:
- **Sim**(`Scripts/Sim`, asmdef Game.Sim, 엔진 비의존)에는 게임 로직만 둔다.
- **Runtime**(`Scripts/Runtime`, Game.Runtime)에는 그리기·입력·소리를 둔다.
- **Art**(`Scripts/Art`, Game.Art, 엔진 비의존)에는 코드로 만드는 그림과 소리 생성기를 둔다.
- Sim은 그리지 않는다. 연출과 소리는 `SimFx` 이벤트로 쌓이고, Runtime이 매 프레임 꺼내 그린다.

| 웹 파일 | Unity | 상태 |
|---|---|---|
| game/actors.ts | Sim/Actors.cs | ✅ (뷰 메서드 → `ActorViewState` + `SimFx`) |
| game/World.ts | Sim/World*.cs (로직, partial: Spawn·Movement·Combat·CombatFeel·Resonance·Placeables) · Runtime/MapView·EntityViews·GameRunner.SyncPlayer (renderMap·syncViews·syncRig·fadeWalls) | ✅ |
| game/PlayerController.ts | Sim/PlayerController.cs · 입력은 Runtime/GameRunner + InputBridge | ✅ |
| game/SkillRunner.ts | Sim/SkillRunner*.cs (partial: Primary·Common·ActiveMelee·ActiveRanged·OnKill) | ✅ |
| game/MonsterAI.ts · BossAI.ts | Sim/MonsterAI.cs | ✅ |
| game/Procs.ts | Sim/Procs.cs | ✅ |
| game/Loot.ts | Sim/Loot.cs (LootModel) · Runtime/EntityViews (그림·라벨) | ✅ 아이콘은 U3 |
| game/RunState.ts · passives.ts | Sim/RunState.cs | ✅ |
| game/spawner.ts | Sim/Spawner.cs | ✅ |
| game/Breakables.ts · Traps.ts · Dig.ts · RightClick.ts | 순수 부분 Core/*.cs, 장면 연결은 Sim | U2b |
| game/profile.ts | Runtime/GameRunner (Profile + FileSaveStore) | ✅ |
| game/keys.ts | Runtime/InputBridge.cs | ✅ |
| scenes/GameScene.ts | Sim/GameSession.cs (흐름) · Runtime/GameRunner.cs (화면) | ✅ UI는 U3 |
| scenes/TownScene.ts | Screens/Town.prefab + Views/TownView.cs · Presenters/TownPresenter.cs + GameRunner.GoTown·Depart | ✅ u0.10 uGUI |
| view/textures.ts | Art/Textures.cs + Art/Raster.cs (같은 그리기 명령) → Runtime/ArtLib | ✅ |
| view/ActorView.ts | Runtime/ActorView.cs | ✅ |
| view/HandRig.ts · handAnims.ts · rigTypes.ts | Runtime/HandRigView.cs (+ Core/HandAnims.cs) | ✅ |
| view/PlayerRig.ts (예전 몸체 프레임 리그) | — 설정 playerArt=legacy일 때 코드 그림 "warrior"로 대체 | 범위 밖 |
| view/animRules.ts | Sim/AnimRules.cs | ✅ |
| view/chibiSprites.ts · playerSprites.ts | Runtime/ArtLib.cs (PNG+JSON을 직접 잘라 Sprite로) | ✅ |
| view/fx.ts | Runtime/FxView.cs | ✅ (ADD 블렌드 → 일반 알파, 줌 펀치는 blocked #4) |
| view/icons.ts | Art/Icons.cs (+ Art/Ctx2D.cs Canvas2D 흉내) → Presenters/ItemArt.cs (ItemCellData) | ✅ |
| audio/zzfx.ts | Art/Zzfx.cs | ✅ (blocked #5) |
| audio/sfx.ts | Runtime/AudioBank.cs | ✅ 효과음. 환경음은 U2b |
| ui/UiStack.ts | Sim/UiStack.cs | ✅ |
| ui/Hud.ts | Screens/Hud.prefab(+ 자주 바뀌는 부분은 안쪽 Dynamic 캔버스) · Views/HudView.cs · Presenters/HudPresenter.cs | ✅ u0.10 |
| ui/Notify.ts | Screens/Notify.prefab · Views/NotifyView.cs · Presenters/NotifyPresenter.cs | ✅ u0.10 |
| ui/Overlays.ts · scenes/ResultScene.ts | Screens/LevelUp·Gate·Result·Confirm.prefab · Views/LevelUpView·GateView·DocScreenView · Presenters/LevelUp·Gate·Result·MenusPresenter | ✅ u0.10 |
| ui/Minimap.ts | Sim/MinimapModel.cs (로직) + Screens/Minimap·BigMap.prefab · Views/MinimapView·BigMapView · Presenters/MinimapPresenter | ✅ u0.10 |
| ui/dom.ts | UI/Core/UiRoot.cs (캔버스 층·화면 열기) · Presenters/UiDoc.cs (문서 블록) + Widgets/DocView.cs | ✅ u0.10 |
| ui/ItemBoard.ts | Sim/ItemActions.cs (EquipRules) + Presenters/ItemBoardPresenter.cs · Widgets/ItemGridView·ItemCellView·EquipBoxView | ✅ u0.10 |
| ui/Tooltip.ts | Presenters/ItemTooltip.cs (줄 만들기) · TooltipPresenter · Screens/Tooltip.prefab | ✅ u0.10 |
| ui/InventoryPanel.ts | Screens/Inventory.prefab · Views/InventoryView · Presenters/InventoryPresenter (+ GameSession.NearbyRows 등) | ✅ u0.10 |
| ui/ContextMenu.ts | Screens/ContextMenu.prefab · Views/ContextMenuView · Presenters/MenusPresenter | ✅ u0.10 |
| ui/SocketOverlay.ts | Widgets/ItemCellView (소켓 층) · SocketHoleView · Presenters/ItemArt | ✅ u0.10 |
| ui/Identify.ts · BulkCleanup.ts | Screens/Identify·Bulk.prefab · Views/IdentifyView·DocScreenView · Presenters/IdentifyPresenter·BulkPresenter | ✅ u0.10 |
| ui/HideoutPanels.ts | Presenters/HideoutPanels.cs (시설 문서) → Town.prefab 시설 패널(DocView) | ✅ u0.10 |
| ui/PauseMenu.ts | Screens/Pause.prefab · Presenters/PausePresenter.cs | ✅ u0.10 |
| ui/CodexPanel.ts · SkillInfo.ts | Screens/Codex·SkillInfo.prefab · Presenters/InfoPresenters.cs (Codex·SkillInfo) | ✅ u0.10 |
| ui/Tutorial.ts · Jackpot.ts | Screens/Tutorial·Jackpot.prefab · Views/TutorialView·JackpotView · Presenters/TutorialsPresenter (대상 = TutorialTarget 키) | ✅ u0.10 |
| ui/cursors.ts (커서 모양) | Runtime/CursorArt.cs (+ Art/SvgPath.cs) | ✅ u0.8.0 |
| GameScene clickResolver·interactAt·연속 줍기·updateCursor | Runtime/GameRunner.cs (ResolveClick·InteractAt·UpdateDragPickup·UpdateCursor) | ✅ u0.8.0 |
| GameScene updateGateLabels·updateTargetRing | Runtime/EntityViews.cs SyncPortals | ✅ u0.8.0 |
| TownScene drawBackdrop | Runtime/TownBackdrop.cs | ✅ u0.8.0 |
| (빌드) | Editor/BuildScript.cs · Runtime/SmokeTest.cs | ✅ u0.8.0 |
| (Steam 준비) | Runtime/Platform/PlatformServices.cs | 스텁 u0.8.0 |
| (풀링) | Runtime/FxPool.cs | ✅ u0.8.0 |
| (봇) scripts/bot-combat.mjs | Sim/Bot.cs · BotRunner.cs · tools/simcheck | ✅ |
| (디버그 훅) | Runtime/Debug/DebugHud.cs(호스트) · DevConsole.cs · PerfMeter.cs · UI/Presenters/DebugPresenter.cs · UI/Views/DebugPanelView.cs (u0.13.0 uGUI) | ✅ |
| (UI 공통) | UI/Core: UiRoot · UiScreens(화면 ID → 프리팹·층) · UiColors(희귀도·원소 색·커서) · ViewBase · UiPool · UiStateSwitch · UiBox · UiPointer · UiSample | ✅ u0.10·u0.11 |
| (UI 공용 위젯) | UI/Prefabs/Widgets/*.prefab + Runtime/UI/Widgets/*View.cs | ✅ u0.11 |
| (UI 검사·갤러리) | Editor/UiValidator.cs (Tools/UI/Validate) · Editor/UiGalleryTools.cs · Runtime/UI/UiGallery.cs · Scenes/UI_Gallery.unity · Tests/EditMode/UiPrefabTests.cs | ✅ u0.11 |
| (월드 글자) | Runtime/WorldText.cs (TextMeshPro) · FxPool(피해 숫자 풀) | ✅ u0.10 |
| (월드 프리팹) | World/Prefabs/*.prefab · World/WorldPrefabs.asset · Runtime/World/WorldPrefabs.cs · WorldConfig.cs · PoolItem.cs · Parts/*Parts.cs | ✅ u0.12 |
| (손맛 튜닝) | Settings/Feel/{FeelSettings,AudioMix,HandRigFeel}.asset · Runtime/Feel/*.cs (`Tune.Feel/Audio/Rig`) | ✅ u0.12 |
| (타일) | Art/Tiles/*.asset · TileSet.asset · Palette.prefab · Runtime/World/TileSet.cs | ✅ u0.12 |
| (그림 교체) | ArtLib.Code: Art/Overrides → Generated/Textures → 코드 · Editor/ArtTools.cs (Export Placeholders) · PixelArtImporter(피벗 .json) | ✅ u0.12 |
| (데이터 원본·검사) | Core/DataReload.cs · Core/DataCheck.cs · Runtime/DataTools.cs (F5) · Tools/Data/{Reload,Check} · Tests/GoldenData/ | ✅ u0.12 |
| (월드 갤러리) | Runtime/World/WorldGallery.cs · Scenes/World_Gallery.unity · Editor/WorldTools.cs | ✅ u0.12 |
| (봇 기준) | Editor/BotSetTools.cs · docs/reports/bot/baseline.json | ✅ u0.12 |
| (연쇄·조합, Unity 새 기능) | Core/CascadeData.cs · Sim/Cascade/{CascadeEngine,CascadeText}.cs · Data/{cascade,combos}.json · Editor/CascadeBalanceTools.cs · Tests/Sim/CascadeTests.cs | ✅ u0.16 |

> 경로의 `Screens/`·`Widgets/`는 `Assets/_Project/UI/Prefabs/` 아래, `Views/`·`Widgets/*.cs`·`Presenters/`·`UI/Core/`는 `Assets/_Project/Scripts/Runtime/UI/` 아래.
