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
| game/World.ts | Sim/World.cs (로직) · Runtime/MapView·EntityViews·GameRunner.SyncPlayer (renderMap·syncViews·syncRig·fadeWalls) | ✅ |
| game/PlayerController.ts | Sim/PlayerController.cs · 입력은 Runtime/GameRunner + InputBridge | ✅ |
| game/SkillRunner.ts | Sim/SkillRunner.cs | ✅ |
| game/MonsterAI.ts · BossAI.ts | Sim/MonsterAI.cs | ✅ |
| game/Procs.ts | Sim/Procs.cs | ✅ |
| game/Loot.ts | Sim/Loot.cs (LootModel) · Runtime/EntityViews (그림·라벨) | ✅ 아이콘은 U3 |
| game/RunState.ts · passives.ts | Sim/RunState.cs | ✅ |
| game/spawner.ts | Sim/Spawner.cs | ✅ |
| game/Breakables.ts · Traps.ts · Dig.ts · RightClick.ts | 순수 부분 Core/*.cs, 장면 연결은 Sim | U2b |
| game/profile.ts | Runtime/GameRunner (Profile + FileSaveStore) | ✅ |
| game/keys.ts | Runtime/InputBridge.cs | ✅ |
| scenes/GameScene.ts | Sim/GameSession.cs (흐름) · Runtime/GameRunner.cs (화면) | ✅ UI는 U3 |
| scenes/TownScene.ts | Runtime/UI/TownView.cs + GameRunner.GoTown·Depart | ✅ (배경 그림은 U4) |
| view/textures.ts | Art/Textures.cs + Art/Raster.cs (같은 그리기 명령) → Runtime/ArtLib | ✅ |
| view/ActorView.ts | Runtime/ActorView.cs | ✅ |
| view/HandRig.ts · handAnims.ts · rigTypes.ts | Runtime/HandRigView.cs (+ Core/HandAnims.cs) | ✅ |
| view/PlayerRig.ts (예전 몸체 프레임 리그) | — 설정 playerArt=legacy일 때 코드 그림 "warrior"로 대체 | 범위 밖 |
| view/animRules.ts | Sim/AnimRules.cs | ✅ |
| view/chibiSprites.ts · playerSprites.ts | Runtime/ArtLib.cs (PNG+JSON을 직접 잘라 Sprite로) | ✅ |
| view/fx.ts | Runtime/FxView.cs | ✅ (ADD 블렌드 → 일반 알파, 줌 펀치는 blocked #4) |
| view/icons.ts | Art/Icons.cs (+ Art/Ctx2D.cs Canvas2D 흉내) → Runtime/UI/ItemIcons.cs | ✅ |
| audio/zzfx.ts | Art/Zzfx.cs | ✅ (blocked #5) |
| audio/sfx.ts | Runtime/AudioBank.cs | ✅ 효과음. 환경음은 U2b |
| ui/UiStack.ts | Sim/UiStack.cs | ✅ |
| ui/Hud.ts | UI/Hud/Hud.uxml·uss + Runtime/UI/HudView.cs | ✅ |
| ui/Notify.ts | Runtime/UI/NotifyView.cs + UI/Notify/Notify.uss | ✅ |
| ui/Overlays.ts · scenes/ResultScene.ts | Runtime/UI/OverlayViews.cs + UI/Overlays/Overlays.uss | ✅ (감정·일괄 정리 버튼 포함) |
| ui/Minimap.ts | Sim/MinimapModel.cs (로직) + Runtime/UI/MinimapView.cs (그리기) | ✅ |
| ui/dom.ts | Runtime/UI/UiRoot.cs (El 헬퍼) | ✅ |
| ui/ItemBoard.ts | Sim/ItemActions.cs (EquipRules) + Runtime/UI/ItemBoard.cs | ✅ |
| ui/Tooltip.ts | Runtime/UI/ItemTooltip.cs | ✅ |
| ui/InventoryPanel.ts | Runtime/UI/InventoryPanel.cs (+ GameSession.NearbyRows 등) | ✅ |
| ui/ContextMenu.ts | Runtime/UI/InventoryPanel.cs `Menus` | ✅ |
| ui/SocketOverlay.ts | Runtime/UI/ItemIcons.cs `SocketLayer`·`SocketDots` | ✅ |
| ui/Identify.ts · BulkCleanup.ts | Runtime/UI/ItemScreens.cs | ✅ |
| ui/HideoutPanels.ts | Runtime/UI/HideoutPanels.cs | ✅ |
| ui/PauseMenu.ts | Runtime/UI/PauseMenu.cs | ✅ |
| ui/CodexPanel.ts · SkillInfo.ts | Runtime/UI/InfoPanels.cs | ✅ |
| ui/Tutorial.ts · Jackpot.ts | Runtime/UI/Tutorials.cs | ✅ |
| ui/cursors.ts (커서 모양) | Runtime/CursorArt.cs (+ Art/SvgPath.cs) | ✅ u0.8.0 |
| GameScene clickResolver·interactAt·연속 줍기·updateCursor | Runtime/GameRunner.cs (ResolveClick·InteractAt·UpdateDragPickup·UpdateCursor) | ✅ u0.8.0 |
| GameScene updateGateLabels·updateTargetRing | Runtime/EntityViews.cs SyncPortals | ✅ u0.8.0 |
| TownScene drawBackdrop | Runtime/TownBackdrop.cs | ✅ u0.8.0 |
| (빌드) | Editor/BuildScript.cs · Runtime/SmokeTest.cs | ✅ u0.8.0 |
| (Steam 준비) | Runtime/Platform/PlatformServices.cs | 스텁 u0.8.0 |
| (풀링) | Runtime/FxPool.cs | ✅ u0.8.0 |
| (봇) scripts/bot-combat.mjs | Sim/Bot.cs · BotRunner.cs · tools/simcheck | ✅ |
| (디버그 훅) | Runtime/Debug/DebugHud.cs | ✅ |
