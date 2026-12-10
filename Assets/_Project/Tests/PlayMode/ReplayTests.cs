// u0.17.1 다시 플레이 버그: Domain Reload를 끄면 플레이를 멈춰 사라진 텍스처·스프라이트를 정적 캐시가 계속 쥐어
// 맵(바닥·벽·종이)이 안 보이고 몸통이 대체 그림(옛 칩)으로 떨어졌다.
// 여기서는 "플레이 정지"를 캐시 안 실행 중 오브젝트를 지우는 것으로 흉내 내고, PlaySession.ResetAll 뒤 맵을 다시 만들어 같은지 본다.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Core;
using Game.Runtime;
using Game.Runtime.UI;
using Game.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.PlayMode.Tests
{
    public class ReplayTests
    {
        const string SCENE = "Assets/_Project/Scenes/Game.unity";
        GameRunner G => GameRunner.Instance;

        [SetUp] public void Setup() { GameRunner.MemorySaves = true; TutorialsPresenter.Disabled = true; }
        [TearDown] public void TearDown() { GameRunner.MemorySaves = false; TutorialsPresenter.Disabled = false; GameSession.NextSeed = null; }

        struct Snap { public int Floor, Wall, Paper, DeadSprites; public string BodyTex; public override string ToString() => $"바닥 {Floor} · 벽 {Wall} · 종이 {Paper} · 빈 스프라이트 {DeadSprites} · 몸통 {BodyTex}"; }

        IEnumerator Run(System.Action<Snap> done)
        {
#if UNITY_EDITOR
            var op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(SCENE, new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
#else
            Assert.Ignore("에디터에서만"); yield break;
#endif
            for (int i = 0; i < 300 && (G == null || G.Ui == null || !G.Ui.Ready); i++) yield return null;
            Assert.IsNotNull(G, "GameRunner가 없다");
            GameSession.NextSeed = 4242;
            G.Depart();
            for (int i = 0; i < 10; i++) yield return null;
            Assert.IsNotNull(G.Map, "맵이 없다");
            var body = G.PlayerView.Body.sprite;
            done(new Snap { Floor = G.Map.FloorCount, Wall = G.Map.WallCount, Paper = G.Map.PaperCount, DeadSprites = CountDead(G.Map.Root), BodyTex = body == null ? "없음" : body.texture == null ? "사라짐" : System.Text.RegularExpressions.Regex.Replace(body.texture.name, @"_\d+$", "") });   // 프레임 번호는 빼고 (대기 애니메이션 시점 차이)
        }

        /// <summary>그림이 붙어 있어야 하는데 사라진(또는 비어 있는) 렌더러 수</summary>
        static int CountDead(GameObject root) => root.GetComponentsInChildren<SpriteRenderer>(true).Count(sr => sr.enabled && !UnityCache.Alive(sr.sprite));

        /// <summary>플레이 정지 흉내: [ResetOnPlay] 캐시가 쥔 실행 중 텍스처·스프라이트를 지운다 (에셋은 건드리지 않음)</summary>
        static int DestroyCachedRuntimeObjects()
        {
            const BindingFlags SF = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            var kill = new HashSet<Object>();
            void Add(object o)
            {
                if (o is Sprite sp) { if (IsRuntime(sp)) kill.Add(sp); if (sp && IsRuntime(sp.texture)) kill.Add(sp.texture); }
                else if (o is Texture2D t) { if (IsRuntime(t)) kill.Add(t); }
                else if (o is Material m) { if (IsRuntime(m)) kill.Add(m); }
                else if (o is ArtLib.CartoonWeaponArt a) Add(a.Sprite);
                else if (o is Sprite[] arr) foreach (var x in arr) Add(x);
            }
            foreach (var t in PlaySession.GameTypes())
                foreach (var f in t.GetFields(SF))
                {
                    if (!f.IsDefined(typeof(ResetOnPlayAttribute), false)) continue;
                    var v = f.GetValue(null);
                    if (v is System.Collections.IDictionary d) { foreach (var k in d.Keys) Add(k); foreach (var x in d.Values) Add(x); }
                    else Add(v);
                }
            foreach (var o in kill) if (o) Object.DestroyImmediate(o);
            return kill.Count;
        }
        static bool IsRuntime(Object o)
        {
#if UNITY_EDITOR
            return o && !UnityEditor.AssetDatabase.Contains(o);
#else
            return o;
#endif
        }

        [UnityTest]
        public IEnumerator 다시_플레이해도_맵과_몸통이_같다()
        {
            Snap a = default, b = default, c = default;
            yield return Run(s => a = s);
            Assert.Greater(a.Floor, 0); Assert.Greater(a.Wall, 0);

            // 1) 정지 흉내 → 되돌림 → 다시 플레이
            var killed = DestroyCachedRuntimeObjects();
            Assert.Greater(killed, 0, "지울 캐시 오브젝트가 없다 (흉내가 안 됨)");
            PlaySession.ResetAll();
            yield return Run(s => b = s);
            Debug.Log($"[ReplayTests] 1회 {a} → 2회 {b} (지운 오브젝트 {killed})");
            Assert.AreEqual(a.Floor, b.Floor, "바닥 수"); Assert.AreEqual(a.Wall, b.Wall, "벽 수"); Assert.AreEqual(a.Paper, b.Paper, "종이 수");
            Assert.AreEqual(a.DeadSprites, b.DeadSprites, "그림이 사라진 렌더러 수"); Assert.AreEqual(a.BodyTex, b.BodyTex, "몸통 그림");

            // 2) 되돌림 없이도(안전장치 CacheGet만으로) 다시 그려진다
            DestroyCachedRuntimeObjects();
            yield return Run(s => c = s);
            Debug.Log($"[ReplayTests] 되돌림 없이 3회 {c}");
            Assert.AreEqual(a.DeadSprites, c.DeadSprites, "CacheGet만으로도 맵이 다시 그려져야 한다"); Assert.AreEqual(a.BodyTex, c.BodyTex, "몸통 그림 (CacheGet)");
        }

        [UnityTest]
        public IEnumerator 사라진_텍스처는_CacheGet이_다시_만든다()
        {
            var s1 = ArtLib.Code("spark");
            Assert.IsTrue(UnityCache.Alive(s1));
            Object.DestroyImmediate(s1.texture); Object.DestroyImmediate(s1);
            yield return null;
            var s2 = ArtLib.Code("spark");
            Assert.IsTrue(UnityCache.Alive(s2), "다시 만든 그림");
        }
    }
}
