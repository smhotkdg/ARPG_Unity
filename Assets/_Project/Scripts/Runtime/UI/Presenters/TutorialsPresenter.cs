// web ui/Tutorial.ts(스포트라이트 + 단계 카드, 처음 한 번) · ui/Jackpot.ts(금색 섬광 + 큰 글씨).
// 대상은 TutorialTarget 컴포넌트의 Key(= tutorials.json 선택자)로 찾는다.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Sim;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Game.Runtime.UI
{
    public static class TutorialsPresenter
    {
        public const string ID = "tutorial", JACKPOT = "jackpot";
        class Step { public string Target, Text; }
        class Tut { public string Title; public List<Step> Steps; }
        static Dictionary<string, Tut> data;
        static Dictionary<string, Tut> Data => data ??= ((JObject)Db.Raw("tutorials")["tutorials"]).Properties()
            .ToDictionary(p => p.Name, p => new Tut { Title = (string)p.Value["title"], Steps = ((JArray)p.Value["steps"]).Select(s => new Step { Target = (string)s["target"], Text = (string)s["text"] }).ToList() });

        [ResetOnPlay] public static UiRoot Root; [ResetOnPlay] public static Profile Profile; [ResetOnPlay] public static Action Persist; [ResetOnPlay] public static Action<string> Sfx = _ => { };
        /// <summary>판 중 일시정지 훅</summary>
        [ResetOnPlay] public static Action OnOpen; [ResetOnPlay] public static Action OnClose;
        /// <summary>자동화용: true면 처음 보기 튜토리얼을 띄우지 않는다 (web ?notut)</summary>
        public static bool Disabled;
        static string activeId; static Tut active; static int step; static bool dontShow = true, wired;
        [ResetOnPlay] static TutorialView v;
        /// <summary>u0.17.1 플레이 시작: 진행 중 튜토리얼·대기열을 비운다 (GameUi가 Root·Profile·훅을 다시 넣는다)</summary>
        [ResetOnPlay] static void ResetOnPlay() { Sfx = _ => { }; activeId = null; active = null; step = 0; dontShow = true; wired = false; queue.Clear(); queueAt = 0; Disabled = false; }
        static readonly List<(string id, bool force)> queue = new List<(string, bool)>();
        static float queueAt;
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
        public static void Close() { if (activeId != null) Finish(true); }
        public static void ClearQueue() { queue.Clear(); Close(); }

        static void Open(string id)
        {
            v = Root.Show<TutorialView>(ID); if (!v) return;
            if (!wired)
            {
                wired = true;
                v.Skip.Clicked += () => Finish(true);
                v.Next.Clicked += () => { Sfx("ui"); if (step >= active.Steps.Count - 1) Finish(dontShow); else { step++; Render(); } };
                if (v.DontShow) v.DontShow.Changed += b => dontShow = b;
            }
            activeId = id; active = Data[id]; step = 0; dontShow = true;
            OnOpen?.Invoke();
            UiStack.Instance.Remove(ID);
            UiStack.Instance.Push(new UiEntry { Id = ID, Close = () => Finish(true) });
            Render();
        }
        static void Finish(bool mark)
        {
            if (activeId == null) return;
            var id = activeId;
            if (mark && !Seen(id)) { Profile.Settings.TutorialsSeen.Add(id); Persist(); }
            Root.Hide(ID); UiStack.Instance.Remove(ID); activeId = null; active = null;
            OnClose?.Invoke();
            if (queue.Count > 0) queueAt = Time.unscaledTime + 0.15f;
        }
        static void Render()
        {
            var last = step == active.Steps.Count - 1;
            v.SetText($"{active.Title} <color=#9a917e><size=11>{step + 1}/{active.Steps.Count}</size></color>", active.Steps[step].Text, last, dontShow);
            Place();
        }
        static void Place()
        {
            var rt = TutorialTarget.Find(active.Steps[step].Target);
            Rect? r = null;
            if (rt) { var pr = Root.PanelRect(rt); if (pr.width > 0) r = pr; }
            v.Place(r, Root.PanelSize);
        }

        /// <summary>매 프레임: 대상 위치 따라가기 · 대기열</summary>
        public static void Update()
        {
            if (activeId != null && v) Place();
            else if (queue.Count > 0 && Time.unscaledTime >= queueAt) { var nx = queue[0]; queue.RemoveAt(0); Show(nx.id, nx.force); }
        }

        /// <summary>제목 옆 ? 버튼이 부른다</summary>
        public static void Help(string id) { Sfx("ui"); Show(id, true); }

        /// <summary>잭팟: 금색 섬광 + 흔들림 + 큰 글씨</summary>
        public static void Jackpot(string title, string sub = "")
        {
            if (Root == null) return;
            Sfx("jackpot");
            var j = Root.Show<JackpotView>(JACKPOT);
            if (j) j.Play(title, sub);
        }
    }
}
