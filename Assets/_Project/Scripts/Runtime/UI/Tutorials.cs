// web ui/Tutorial.ts(스포트라이트 + 단계 카드, 처음 한 번) · ui/Jackpot.ts(금색 섬광 + 큰 글씨)
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Sim;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Runtime.UI
{
    public static class Tutorials
    {
        class Step { public string Target, Text; }
        class Tut { public string Title; public List<Step> Steps; }
        static Dictionary<string, Tut> data;
        static Dictionary<string, Tut> Data => data ??= ((JObject)Db.Raw("tutorials")["tutorials"]).Properties()
            .ToDictionary(p => p.Name, p => new Tut { Title = (string)p.Value["title"], Steps = ((JArray)p.Value["steps"]).Select(s => new Step { Target = (string)s["target"], Text = (string)s["text"] }).ToList() });

        public static UiRoot Root; public static Profile Profile; public static Action Persist; public static Action<string> Sfx = _ => { };
        /// <summary>판 중 일시정지 훅</summary>
        public static Action OnOpen, OnClose;
        /// <summary>자동화용: true면 처음 보기 튜토리얼을 띄우지 않는다 (web ?notut)</summary>
        public static bool Disabled;
        static string activeId; static Action activeClose;
        static readonly List<(string id, bool force)> queue = new List<(string, bool)>();
        public static bool Active => activeId != null;

        public static bool Seen(string id) => Profile.Settings.TutorialsSeen.Contains(id);
        public static void Reset() { Profile.Settings.TutorialsSeen.Clear(); Persist(); }
        public static bool Show(string id, bool force = false)
        {
            if (Root == null || Profile == null) return false;
            if (!force && Disabled) return false;
            if (!Data.ContainsKey(id) || (!force && Seen(id))) return false;
            if (activeId != null) { if (activeId != id && !queue.Any(q => q.id == id)) queue.Add((id, force)); return true; }
            Open(id);
            return true;
        }
        public static void Close() => activeClose?.Invoke();
        public static void ClearQueue() { queue.Clear(); activeClose?.Invoke(); }

        /// <summary>CSS 선택자(.a .b.c, [속성] 무시)를 UI Toolkit 클래스 조회로</summary>
        static VisualElement Find(string sel)
        {
            if (string.IsNullOrEmpty(sel)) return null;
            VisualElement cur = Root.Root;
            foreach (var part0 in sel.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var part = part0; var br = part.IndexOf('['); if (br >= 0) part = part.Substring(0, br);
                var classes = part.Split('.', StringSplitOptions.RemoveEmptyEntries);
                if (classes.Length == 0) continue;
                cur = cur.Query<VisualElement>().Where(e => e != cur && classes.All(e.ClassListContains) && e.resolvedStyle.display != DisplayStyle.None).First();
                if (cur == null) return null;
            }
            return cur == Root.Root ? null : cur;
        }

        static void Open(string id)
        {
            var t = Data[id];
            var o = El.Div("tutorial", Root.NotifyLayer, PickingMode.Position);
            var dims = new VisualElement[4]; for (int k = 0; k < 4; k++) dims[k] = El.Div("tut-dim", o);
            var spot = El.Div("tut-spot", o);
            var card = El.Div("tut-card", o, PickingMode.Position);
            int i = 0; bool dontShow = true;
            OnOpen?.Invoke();
            void Finish(bool mark)
            {
                if (activeId != id) return;
                if (mark && !Seen(id)) { Profile.Settings.TutorialsSeen.Add(id); Persist(); }
                o.RemoveFromHierarchy(); UiStack.Instance.Remove("tutorial"); activeId = null; activeClose = null;
                OnClose?.Invoke();
                if (queue.Count > 0) { var nx = queue[0]; queue.RemoveAt(0); Root.Root.schedule.Execute(() => Show(nx.id, nx.force)).StartingIn(150); }
            }
            void SetDim(VisualElement d, float l, float tp, float w, float h) { d.style.left = l; d.style.top = tp; d.style.width = Mathf.Max(0, w); d.style.height = Mathf.Max(0, h); }
            void Place()
            {
                var target = Find(t.Steps[i].Target);
                var r = target?.worldBound ?? Rect.zero;
                if (target != null && r.width > 0)
                {
                    float x0 = r.xMin - 6, y0 = r.yMin - 6, x1 = r.xMax + 6, y1 = r.yMax + 6;
                    spot.style.display = DisplayStyle.Flex; spot.style.left = x0; spot.style.top = y0; spot.style.width = x1 - x0; spot.style.height = y1 - y0;
                    SetDim(dims[0], 0, 0, 1280, y0); SetDim(dims[1], 0, y1, 1280, 720 - y1); SetDim(dims[2], 0, y0, x0, y1 - y0); SetDim(dims[3], x1, y0, 1280 - x1, y1 - y0);
                    var ch = card.resolvedStyle.height; if (float.IsNaN(ch) || ch <= 0) ch = 150;
                    var below = y1 + 10 + 150 < 720;
                    card.style.left = Mathf.Max(16, Mathf.Min(1280 - 400, (x0 + x1) / 2 - 190));
                    card.style.top = below ? y1 + 10 : Mathf.Max(16, y0 - 10 - ch);
                }
                else
                {
                    spot.style.display = DisplayStyle.None;
                    SetDim(dims[0], 0, 0, 1280, 720); for (int k = 1; k < 4; k++) SetDim(dims[k], 0, 0, 0, 0);
                    card.style.left = 640 - 190; card.style.top = 250;
                }
            }
            void Render()
            {
                card.Clear();
                El.Text("tut-title", card, $"{t.Title} <color=#9a917e><size=11>{i + 1}/{t.Steps.Count}</size></color>");
                El.Text("tut-text", card, t.Steps[i].Text);
                var row = El.Div("tut-row", card);
                var last = i == t.Steps.Count - 1;
                if (last) { var tg = new Toggle(" 다시 보지 않기") { value = dontShow }; tg.AddToClassList("tut-check"); tg.RegisterValueChangedCallback(e => dontShow = e.newValue); row.Add(tg); }
                else El.Btn("small", row, "건너뛰기", () => Finish(true));
                El.Btn("small go", row, last ? "알겠다" : "다음 ▶", () => { Sfx("ui"); if (last) Finish(dontShow); else { i++; Render(); } });
                o.schedule.Execute(Place).StartingIn(16);
            }
            activeId = id; activeClose = () => Finish(true);
            UiStack.Instance.Push(new UiEntry { Id = "tutorial", Close = () => Finish(true) });
            Render();
        }

        /// <summary>제목 옆 ? 버튼</summary>
        public static Label HelpButton(VisualElement parent, string id)
        {
            var b = El.Text("tut-help", parent, "?", PickingMode.Position);
            b.tooltip = "이 화면 설명 다시 보기"; El.HoverTip(b);
            b.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); Sfx("ui"); Show(id, true); });
            return b;
        }

        /// <summary>잭팟: 금색 섬광 + 흔들림 + 큰 글씨</summary>
        public static void Jackpot(string title, string sub = "")
        {
            if (Root == null) return;
            Sfx("jackpot");
            var flash = El.Div("jp-flash", Root.NotifyLayer);
            var text = El.Div("jp-text", Root.NotifyLayer);
            El.Text("jp-big", text, title); if (!string.IsNullOrEmpty(sub)) El.Text("jp-sub", text, sub);
            var t0 = Time.unscaledTime; var root = Root.Root;
            IVisualElementScheduledItem job = null;
            job = text.schedule.Execute(() =>
            {
                var t = Time.unscaledTime - t0;
                flash.style.opacity = Mathf.Clamp01(1 - t / 0.7f);
                var shake = t < 0.5f ? (1 - t / 0.5f) * 8 : 0;
                root.style.translate = new Translate(UnityEngine.Random.Range(-shake, shake), UnityEngine.Random.Range(-shake, shake));
                text.style.scale = new Scale(Vector2.one * (t < 0.25f ? Mathf.Lerp(1.6f, 1, t / 0.25f) : 1));
                text.style.opacity = t > 1.8f ? Mathf.Clamp01((2.2f - t) / 0.4f) : 1;
                if (t > 0.7f) flash.RemoveFromHierarchy();
                if (t > 2.2f) { text.RemoveFromHierarchy(); root.style.translate = new Translate(0, 0); job.Pause(); }
            }).Every(16);
        }
    }
}
