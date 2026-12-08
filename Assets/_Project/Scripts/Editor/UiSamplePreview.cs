// Preview Sample (프리팹 편집 모드): 샘플을 넣기 전 상태를 저장해 두고, 프리팹을 저장할 때 되돌린 뒤 저장한다.
// → 샘플 글자·풀에서 만든 줄이 프리팹에 남지 않는다. (샘플을 넣은 뒤 같은 오브젝트를 손으로 고쳤다면 그 수정도 되돌아간다 — 먼저 저장하거나 Ctrl+Z)
// + Hierarchy: 선택한 View가 참조하는 오브젝트를 굵은 글씨로 (지우면 안 되는 것 표시)
using System.Collections.Generic;
using System.Linq;
using Game.Runtime.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    [InitializeOnLoad]
    public static class UiSamplePreview
    {
        class Snapshot { public HashSet<GameObject> Objects; public List<(Object obj, string json)> State; public Dictionary<GameObject, bool> Active; }
        static readonly Dictionary<GameObject, Snapshot> snaps = new Dictionary<GameObject, Snapshot>();
        static readonly HashSet<EntityId> refIds = new HashSet<EntityId>();
        static GUIStyle bold;

        static UiSamplePreview()
        {
            ViewBase.EditorPreview = Apply;
            PrefabStage.prefabSaving += Restore;
            PrefabStage.prefabStageClosing += st => snaps.Remove(st.prefabContentsRoot);
            Selection.selectionChanged += CollectRefs;
            EditorApplication.hierarchyWindowItemByEntityIdOnGUI += DrawHierarchy;
        }

        /// <summary>샘플 넣기 (s = null이면 View의 기본 샘플)</summary>
        public static void Apply(ViewBase v, UiSample s)
        {
            var stage = PrefabStageUtility.GetPrefabStage(v.gameObject);
            if (stage != null && !snaps.ContainsKey(stage.prefabContentsRoot)) snaps[stage.prefabContentsRoot] = Take(stage.prefabContentsRoot);
            Undo.RegisterFullObjectHierarchyUndo(v.gameObject, "Preview Sample");
            if (s) v.ApplySample(s); else v.PreviewSample();
            Canvas.ForceUpdateCanvases();
            if (stage != null) { EditorUtility.SetDirty(v); Debug.Log("[UI] 샘플을 넣었습니다 — 프리팹을 저장하면 샘플 값은 원래대로 되돌아갑니다"); }
        }

        static Snapshot Take(GameObject root)
        {
            var sn = new Snapshot { Objects = new HashSet<GameObject>(), State = new List<(Object, string)>(), Active = new Dictionary<GameObject, bool>() };
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                sn.Objects.Add(t.gameObject); sn.Active[t.gameObject] = t.gameObject.activeSelf;
                foreach (var c in t.GetComponents<Component>()) if (c && !(c is Transform)) sn.State.Add((c, EditorJsonUtility.ToJson(c)));
                sn.State.Add((t, EditorJsonUtility.ToJson(t)));
            }
            return sn;
        }
        static void Restore(GameObject root)
        {
            if (!snaps.TryGetValue(root, out var sn)) return;
            snaps.Remove(root);
            // 샘플이 풀에서 만든 오브젝트 지우기 → 값·켜짐 되돌리기
            foreach (var t in root.GetComponentsInChildren<Transform>(true).Reverse())
                if (t && !sn.Objects.Contains(t.gameObject)) Object.DestroyImmediate(t.gameObject);
            foreach (var (obj, json) in sn.State) if (obj) EditorJsonUtility.FromJsonOverwrite(json, obj);
            foreach (var kv in sn.Active) if (kv.Key) kv.Key.SetActive(kv.Value);
        }

        // ---------- Hierarchy 굵게 ----------
        static void CollectRefs()
        {
            refIds.Clear();
            var go = Selection.activeGameObject; if (!go) return;
            foreach (var v in go.GetComponents<ViewBase>())
                foreach (var o in v.References())
                    refIds.Add(o is Component c ? c.gameObject.GetEntityId() : o.GetEntityId());
            EditorApplication.RepaintHierarchyWindow();
        }
        static void DrawHierarchy(EntityId id, Rect r)
        {
            if (refIds.Count == 0 || !refIds.Contains(id)) return;
            var go = EditorUtility.EntityIdToObject(id) as GameObject; if (!go) return;
            bold ??= new GUIStyle(EditorStyles.boldLabel) { normal = { textColor = new Color(1f, 0.8f, 0.35f) } };
            var bg = new Rect(r.x + 18, r.y, r.width - 18, r.height);
            EditorGUI.DrawRect(bg, EditorGUIUtility.isProSkin ? new Color(0.22f, 0.22f, 0.22f) : new Color(0.78f, 0.78f, 0.78f));
            GUI.Label(bg, go.name + "  ← View 참조 (지우지 마세요)", bold);
        }
    }
}
