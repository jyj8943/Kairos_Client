using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 두께가 늘 같은 고리를 코드로 그리는 Graphic (이미지 없음). 크기를 키워 쓰는 고리 이미지는 선 두께가 반지름에 비례해 굵어지므로 대신 쓴다.
/// 반지름(선 가운데)과 두께는 Canvas 단위(px)라 Canvas Scaler(1920×1080 기준)를 따라 화면 해상도에서도 같은 비율로 보인다.
/// 고리는 RectTransform 가운데를 중심으로 그리고, 크기(sizeDelta)와 상관없다.
/// 메시: 각도를 SegmentCount 조각으로 나눠 반지름 4개(안쪽 번짐 끝 · 안쪽 선 · 바깥 선 · 바깥 번짐 끝)의 띠 3개를 만든다.
/// 가운데 띠는 알파 1, 안 · 밖 1px 띠는 알파 1 → 0으로 줄여 가장자리 계단을 없앤다 (안티에일리어싱).
/// 색은 Graphic.color (정점 색). 반지름 · 두께가 같으면 SetRing이 메시를 다시 만들지 않는다. 레이캐스트는 받지 않는다.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class UIRingGraphic : MaskableGraphic
{
    /// <summary>둘레 몇 px마다 한 조각으로 나누는지</summary>
    public const float SegmentLengthPx = 8f;
    /// <summary>가장 적은 조각 수 (작은 고리도 둥글게)</summary>
    public const int MinSegments = 64;
    /// <summary>안 · 밖 가장자리에 더하는 알파 0으로 줄어드는 띠 폭 (px)</summary>
    public const float FeatherPx = 1f;
    /// <summary>한 각도에 놓는 정점 수 (안쪽 번짐 끝 · 안쪽 선 · 바깥 선 · 바깥 번짐 끝)</summary>
    public const int VerticesPerSpoke = 4;

    [Tooltip("선 가운데 반지름 (px, Canvas 단위)")]
    [SerializeField] private float radius = 100f;
    [Tooltip("선 두께 (px, Canvas 단위)")]
    [SerializeField] private float thickness = 2f;

    /// <summary>선 가운데 반지름 (px)</summary>
    public float Radius => radius;

    /// <summary>선 두께 (px)</summary>
    public float Thickness => thickness;

    /// <summary>메시를 만든 횟수 (확인용: 같은 값이면 늘지 않아야 한다)</summary>
    public int RebuildCount { get; private set; }

    /// <summary>마지막으로 만든 메시의 조각 수 (확인용)</summary>
    public int LastSegmentCount { get; private set; }

    /// <summary>
    /// 반지름 · 두께를 바꾼다. 둘 다 그대로면 아무것도 하지 않는다 (메시를 다시 만들지 않음).
    /// </summary>
    public void SetRing(float newRadius, float newThickness)
    {
        newRadius = Mathf.Max(0f, newRadius);
        newThickness = Mathf.Max(0f, newThickness);
        if (Mathf.Approximately(radius, newRadius) && Mathf.Approximately(thickness, newThickness)) return;
        radius = newRadius;
        thickness = newThickness;
        SetVerticesDirty();
    }

    /// <summary>반지름에 맞는 조각 수 = max(64, 둘레 ÷ 8px 올림)</summary>
    public static int SegmentCount(float ringRadius)
    {
        float circumference = 2f * Mathf.PI * Mathf.Max(0f, ringRadius);
        return Mathf.Max(MinSegments, Mathf.CeilToInt(circumference / SegmentLengthPx));
    }

    /// <summary>
    /// 정점 반지름 4개 (작은 순): 안쪽 번짐 끝 = 안쪽 선 − 1, 안쪽 선 = 반지름 − 두께 ÷ 2, 바깥 선 = 반지름 + 두께 ÷ 2, 바깥 번짐 끝 = 바깥 선 + 1.
    /// 안쪽은 0 아래로 내려가지 않는다.
    /// </summary>
    public static void EdgeRadii(float ringRadius, float ringThickness, out float innerFeather, out float inner, out float outer, out float outerFeather)
    {
        float half = Mathf.Max(0f, ringThickness) * 0.5f;
        inner = Mathf.Max(0f, ringRadius - half);
        outer = Mathf.Max(inner, ringRadius + half);
        innerFeather = Mathf.Max(0f, inner - FeatherPx);
        outerFeather = outer + FeatherPx;
    }

#if UNITY_EDITOR
    /// <summary>
    /// 컴포넌트를 붙이거나 Reset할 때 raycastTarget을 끈다.
    /// Graphic.Reset()은 에디터 전용이라 플레이어 빌드에서는 override할 메서드가 없다 (CS0115) → UNITY_EDITOR 안에만 둔다.
    /// </summary>
    protected override void Reset()
    {
        base.Reset();
        raycastTarget = false;
    }
#endif

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        RebuildCount++;
        LastSegmentCount = 0;
        if (radius <= 0f || thickness <= 0f) return;

        EdgeRadii(radius, thickness, out float innerFeather, out float inner, out float outer, out float outerFeather);
        float[] radii = { innerFeather, inner, outer, outerFeather };
        Color32 solid = color;
        Color32 clear = solid;
        clear.a = 0;
        Color32[] colors = { clear, solid, solid, clear };
        Vector2 center = rectTransform.rect.center;

        int segments = SegmentCount(radius);
        LastSegmentCount = segments;
        for (int i = 0; i <= segments; i++)
        {
            float angle = 2f * Mathf.PI * i / segments;
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            for (int k = 0; k < VerticesPerSpoke; k++)
                vh.AddVert(center + dir * radii[k], colors[k], Vector4.zero);
        }
        for (int i = 0; i < segments; i++)
        {
            int a = i * VerticesPerSpoke;
            int b = a + VerticesPerSpoke;
            for (int k = 0; k < VerticesPerSpoke - 1; k++)
            {
                vh.AddTriangle(a + k, b + k, b + k + 1);
                vh.AddTriangle(a + k, b + k + 1, a + k + 1);
            }
        }
    }
}
