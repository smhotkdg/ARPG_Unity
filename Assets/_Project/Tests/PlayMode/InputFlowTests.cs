// u0.13.0 PlayMode 입력 테스트 — InputTestFixture의 가상 키보드·마우스로 실제 Game 씬을 조작한다.
// 세이브는 메모리(GameRunner.MemorySaves), 튜토리얼은 꺼 둔다(튜토리얼 테스트만 켠다).
// 확인하는 것: 가방 키 · ESC 순서(패널 → 일시정지) · 레벨업 숫자 키 · UI 위 클릭은 월드로 안 감 · 월드 클릭 · 우클릭 누르기/떼기 · 키 다시 지정 · 튜토리얼(멈춤 + ESC로 닫기)
using System.Collections;
using Game.Runtime;
using Game.Runtime.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.PlayMode.Tests
{
    public class InputFlowTests : InputTestFixture
    {
        const string SCENE = "Assets/_Project/Scenes/Game.unity";
        Keyboard kb; Mouse mouse;
        GameRunner G => GameRunner.Instance;

        public override void Setup()
        {
            base.Setup();
            kb = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            GameRunner.MemorySaves = true;
            TutorialsPresenter.Disabled = true;
        }
        public override void TearDown()
        {
            GameRunner.MemorySaves = false;
            TutorialsPresenter.Disabled = false;
            base.TearDown();
        }

        /// <summary>Game 씬을 열고 원정을 시작한다 (튜토리얼·일시정지 없이)</summary>
        IEnumerator StartRun()
        {
#if UNITY_EDITOR
            var op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(SCENE, new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
#else
            Assert.Ignore("에디터에서만");
#endif
            for (int i = 0; i < 300 && (G == null || G.Ui == null || !G.Ui.Ready); i++) yield return null;
            Assert.IsNotNull(G, "GameRunner가 없다");
            G.Depart();
            for (int i = 0; i < 10; i++) yield return null;
            TutorialsPresenter.ClearQueue();
            Assert.IsNotNull(G.Session, "원정이 시작되지 않았다");
            G.Session.Paused = false;
            Point(Screen.width / 2f, Screen.height / 2f);
            yield return null;
        }

        void Point(float x, float y) => Set(mouse.position, new Vector2(x, y), queueEventOnly: true);
        IEnumerator Tap(UnityEngine.InputSystem.Controls.ButtonControl b, int hold = 1)
        {
            Press(b, queueEventOnly: true); for (int i = 0; i < hold; i++) yield return null;
            Release(b, queueEventOnly: true); yield return null; yield return null;
        }

        [UnityTest]
        public IEnumerator 가방_키와_ESC_순서()
        {
            yield return StartRun();
            yield return Tap(kb.iKey);
            Assert.IsTrue(G.Ui.Inventory.IsOpen, "I로 가방이 열려야 한다");
            yield return Tap(kb.escapeKey);
            Assert.IsFalse(G.Ui.Inventory.IsOpen, "ESC는 먼저 맨 위 패널(가방)을 닫는다");
            Assert.IsNull(G.Ui.Pause, "패널을 닫은 ESC가 일시정지까지 열면 안 된다");
            yield return Tap(kb.escapeKey);
            Assert.IsNotNull(G.Ui.Pause, "열린 패널이 없으면 ESC = 일시정지");
            Assert.IsTrue(G.Session.Paused);
            yield return Tap(kb.escapeKey);
            Assert.IsNull(G.Ui.Pause, "ESC로 일시정지를 닫는다");
            Assert.IsFalse(G.Session.Paused);
        }

        [UnityTest]
        public IEnumerator 레벨업_카드를_숫자_키로_고른다()
        {
            yield return StartRun();
            new DevConsole(() => G).Execute("levelup");
            for (int i = 0; i < 60 && !G.Ui.LevelUp.Open; i++) yield return null;
            Assert.IsTrue(G.Ui.LevelUp.Open, "레벨업 창이 떠야 한다");
            yield return Tap(kb.escapeKey);
            Assert.IsTrue(G.Ui.LevelUp.Open, "레벨업은 ESC로 닫히지 않는다");
            Assert.IsNull(G.Ui.Pause);
            yield return new WaitForSecondsRealtime(1.5f);   // 잘못 누름 방지: 창이 뜬 뒤 잠깐은 고를 수 없다 (ChoiceGuard)
            yield return Tap(kb.digit1Key);
            for (int i = 0; i < 30 && G.Ui.LevelUp.Open; i++) yield return null;
            Assert.IsFalse(G.Ui.LevelUp.Open, "1 키로 첫 카드를 고르면 닫힌다");
            Assert.IsTrue(G.PendingChoices == null || G.PendingChoices.Count == 0, "고른 뒤에는 남은 선택지가 없다");
        }

        [UnityTest]
        public IEnumerator 월드_클릭은_이동_UI_위_클릭은_막힌다()
        {
            yield return StartRun();
            Point(Screen.width * 0.6f, Screen.height * 0.6f); yield return null;
            Assert.IsFalse(G.PointerOverUi, "화면 가운데 근처는 UI가 아니어야 한다");
            Press(mouse.leftButton, queueEventOnly: true); yield return null; yield return null;
            Assert.IsTrue(G.Session.Ctrl.PointerDown, "월드 클릭 → 이동 누르기");
            Release(mouse.leftButton, queueEventOnly: true); yield return null; yield return null;
            Assert.IsFalse(G.Session.Ctrl.PointerDown);

            // 아래 가운데 = 스킬 막대 (HUD)
            Point(Screen.width / 2f, Screen.height * 0.05f); yield return null; yield return null;
            if (!G.PointerOverUi) Assert.Inconclusive("이 해상도에서 스킬 막대 위치를 찾지 못했다");
            Press(mouse.leftButton, queueEventOnly: true); yield return null; yield return null;
            Assert.IsFalse(G.Session.Ctrl.PointerDown, "UI 위 클릭은 월드로 가지 않는다");
            Release(mouse.leftButton, queueEventOnly: true); yield return null;
        }

        [UnityTest]
        public IEnumerator 우클릭_누르고_떼기()
        {
            yield return StartRun();
            Point(Screen.width * 0.6f, Screen.height * 0.6f); yield return null;
            Press(mouse.rightButton, queueEventOnly: true); yield return null; yield return null;
            Assert.IsTrue(G.Session.Rc.Held, "우클릭을 누르면 우클릭 행동이 잡힌다");
            Release(mouse.rightButton, queueEventOnly: true); yield return null; yield return null;
            Assert.IsFalse(G.Session.Rc.Held);
        }

        [UnityTest]
        public IEnumerator 키_다시_지정()
        {
            yield return StartRun();
            var st = G.Profile.Settings;
            var r = Game.Core.Keybinds.Rebind(st.Keybinds, st.ControlMode ?? "action", "inventory", "B");
            Assert.IsTrue(r.Ok, r.Reason);
            G.Input.Build(st); yield return null;
            yield return Tap(kb.iKey);
            Assert.IsFalse(G.Ui.Inventory.IsOpen, "옛 키(I)는 더 이상 가방이 아니다");
            yield return Tap(kb.bKey);
            Assert.IsTrue(G.Ui.Inventory.IsOpen, "새 키(B)로 가방이 열린다");
            Game.Core.Keybinds.ResetKeybinds(st.Keybinds, st.ControlMode ?? "action");
            G.Input.Build(st);
        }

        [UnityTest]
        public IEnumerator 튜토리얼은_멈추고_ESC로_닫힌다()
        {
            yield return StartRun();
            TutorialsPresenter.Disabled = false;
            Assert.IsTrue(TutorialsPresenter.Show("boss_choice", true), "튜토리얼 boss_choice가 있어야 한다");
            yield return null;
            Assert.IsTrue(TutorialsPresenter.Active);
            Assert.IsTrue(G.Session.Paused, "튜토리얼이 뜨면 게임이 멈춘다");
            yield return Tap(kb.escapeKey);
            Assert.IsFalse(TutorialsPresenter.Active, "ESC로 튜토리얼을 닫는다");
            Assert.IsFalse(G.Session.Paused);
            Assert.IsNull(G.Ui.Pause, "튜토리얼을 닫은 ESC가 일시정지를 열면 안 된다");
        }
    }
}
