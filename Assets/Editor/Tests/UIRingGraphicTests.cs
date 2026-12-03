using System.Collections.Generic;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UIRingGraphic(두께 고정 고리) EditMode 확인: 정점 반지름 = 반지름 ± 두께 ÷ 2 (+ 안 · 밖 1px 번짐 띠 알파 0),
/// 조각 수 (둘레 8px당 1, 최소 64), 같은 값이면 메시를 다시 만들지 않음, 레이캐스트 끔.
/// </summary>
public class UIRingGraphicTests
{
    private GameObject root;

    [TearDown]
    public void TearDown()
    {
        if (root != null) Object.DestroyImmediate(root);
    }

    private UIRingGraphic CreateRing()
    {
        root = new GameObject("Canvas_RingTest", typeof(RectTransform), typeof(Canvas));
        GameObject go = new GameObject("Img_RingTest", typeof(RectTransform), typeof(CanvasRenderer), typeof(UIRingGraphic));
        go.transform.SetParent(root.transform, false);
        return go.GetComponent<UIRingGraphic>();
    }

    /// <summary>OnPopulateMesh를 불러 정점을 받는다 (메시 내용 확인용)</summary>
    private static List<UIVertex> Vertices(UIRingGraphic ring, out int triangles)
    {
        VertexHelper vh = new VertexHelper();
        MethodInfo populate = typeof(UIRingGraphic).GetMethod("OnPopulateMesh", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(VertexHelper) }, null);
        populate.Invoke(ring, new object[] { vh });
        List<UIVertex> verts = new List<UIVertex>();
        for (int i = 0; i < vh.currentVertCount; i++)
        {
            UIVertex v = new UIVertex();
            vh.PopulateUIVertex(ref v, i);
            verts.Add(v);
        }
        triangles = vh.currentIndexCount / 3;
        vh.Dispose();
        return verts;
    }

    [Test]
    public void Mesh_RadiiSegmentsFeather()
    {
        UIRingGraphic ring = CreateRing();
        StringBuilder sb = new StringBuilder("[UIRingGraphicTest] 반지름 | 두께 | 조각 수 | 정점 반지름 (번짐 끝 · 안 · 밖 · 번짐 끝) | 알파 (안 → 밖) | 삼각형\n");
        float[][] cases = { new[] { 170f, 5f }, new[] { 320f, 5f }, new[] { 160f, 2f }, new[] { 310f, 2f }, new[] { 20f, 2f }, new[] { 170f, 3f }, new[] { 320f, 1f } };
        foreach (float[] c in cases)
        {
            float radius = c[0], thickness = c[1];
            ring.color = new Color(1f, 0.89f, 0.64f, 0.85f);
            ring.SetRing(radius, thickness);
            List<UIVertex> verts = Vertices(ring, out int triangles);
            int segments = UIRingGraphic.SegmentCount(radius);
            Assert.AreEqual(Mathf.Max(64, Mathf.CeilToInt(2f * Mathf.PI * radius / 8f)), segments, "둘레 8px당 1조각, 최소 64");
            Assert.AreEqual(segments, ring.LastSegmentCount);
            Assert.AreEqual((segments + 1) * UIRingGraphic.VerticesPerSpoke, verts.Count);
            Assert.AreEqual(segments * 3 * 2, triangles, "조각마다 띠 3개 × 삼각형 2");

            float[] expected = { radius - thickness / 2f - 1f, radius - thickness / 2f, radius + thickness / 2f, radius + thickness / 2f + 1f };
            byte[] alpha = { 0, 217, 217, 0 };
            float maxErr = 0f;
            for (int i = 0; i < verts.Count; i++)
            {
                int k = i % UIRingGraphic.VerticesPerSpoke;
                float r = ((Vector2)verts[i].position).magnitude;
                maxErr = Mathf.Max(maxErr, Mathf.Abs(r - expected[k]));
                Assert.AreEqual(alpha[k], verts[i].color.a, 1, $"정점 {k} 알파 (번짐 띠는 0)");
            }
            Assert.Less(maxErr, 1e-3f, "정점 반지름 = 반지름 ± 두께 ÷ 2 (± 1px 번짐)");
            sb.AppendLine($"{radius} | {thickness} | {segments} | {expected[0]:0.0} · {expected[1]:0.0} · {expected[2]:0.0} · {expected[3]:0.0} (최대 오차 {maxErr:0.0000}) | 0 · 217 · 217 · 0 | {triangles}");
        }

        // 두께 = 안 · 밖 선 차이 (반지름과 상관없이 고정)
        UIRingGraphic.EdgeRadii(170f, 5f, out _, out float in170, out float out170, out _);
        UIRingGraphic.EdgeRadii(320f, 5f, out _, out float in320, out float out320, out _);
        Assert.AreEqual(5f, out170 - in170, 1e-5f);
        Assert.AreEqual(5f, out320 - in320, 1e-5f, "반지름이 커져도 두께 5");
        UIRingGraphic.EdgeRadii(0.5f, 2f, out float feather0, out float inner0, out _, out _);
        Assert.AreEqual(0f, inner0, "안쪽은 0 아래로 내려가지 않음");
        Assert.AreEqual(0f, feather0);

        ring.SetRing(0f, 5f);
        Assert.AreEqual(0, Vertices(ring, out _).Count, "반지름 0이면 그리지 않음");

        // 두께 1 (파문 끝): 알파 1 띠 1px + 안 · 밖 1px 번짐 (정점 알파 0). 단단한 띠가 흐려지지 않는지
        ring.color = new Color(1f, 0.89f, 0.64f, 1f);
        ring.SetRing(320f, 1f);
        List<UIVertex> thin = Vertices(ring, out _);
        int solid = 0, clear = 0;
        for (int i = 0; i < thin.Count; i++)
        {
            int k = i % UIRingGraphic.VerticesPerSpoke;
            bool core = k == 1 || k == 2;
            Assert.AreEqual(core ? 255 : 0, thin[i].color.a, $"두께 1: 정점 {k} 알파 (가운데 255 · 번짐 0)");
            if (core) solid++; else clear++;
        }
        UIRingGraphic.EdgeRadii(320f, 1f, out float tf0, out float ti, out float to, out float tf1);
        Assert.AreEqual(1f, to - ti, 1e-5f, "단단한 띠 1px");
        Assert.AreEqual(3f, tf1 - tf0, 1e-5f, "번짐 포함 전체 폭 3px");
        sb.AppendLine($"두께 1 정점 알파: 단단한 띠 {solid}개 = 255 (100%) · 번짐 끝 {clear}개 = 0, 반지름 {tf0:0.0} · {ti:0.0} · {to:0.0} · {tf1:0.0} " +
                      "→ 100% 띠 1px + 양쪽 0 → 100% 1px 경사 (평균 밝기로 보면 약 2px 굵기)");
        Debug.Log(sb.ToString());
    }

    [Test]
    public void SameValues_NoRebuild_RaycastOff()
    {
        UIRingGraphic ring = CreateRing();
        ring.SetRing(170f, 5f);
        Canvas.ForceUpdateCanvases();
        int first = ring.RebuildCount;
        Assert.Greater(first, 0, "처음 한 번 만듦");

        for (int i = 0; i < 5; i++)
        {
            ring.SetRing(170f, 5f);
            ring.color = ring.color;
            Canvas.ForceUpdateCanvases();
        }
        int same = ring.RebuildCount;
        Assert.AreEqual(first, same, "같은 반지름 · 두께 · 색이면 다시 만들지 않음");

        ring.SetRing(200f, 5f);
        Canvas.ForceUpdateCanvases();
        Assert.AreEqual(same + 1, ring.RebuildCount, "반지름이 바뀌면 한 번");
        ring.SetRing(200f, 2f);
        Canvas.ForceUpdateCanvases();
        Assert.AreEqual(same + 2, ring.RebuildCount, "두께가 바뀌면 한 번");

        // 레이캐스트: 새로 붙이면(Reset) 꺼진다
        GameObject go = new GameObject("Img_RingReset", typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(root.transform, false);
        UIRingGraphic added = UnityEditor.Undo.AddComponent<UIRingGraphic>(go);
        Assert.IsFalse(added.raycastTarget, "레이캐스트 끔 (Reset)");
        Debug.Log($"[UIRingGraphicTest] 메시 만든 횟수: 처음 {first} → 같은 값 5번 {same} → 반지름 변경 {same + 1} → 두께 변경 {ring.RebuildCount}");
    }
}
