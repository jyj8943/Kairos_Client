using TMPro;
using UnityEngine;

/// <summary>
/// 4라인 기어 표시 (SpriteRenderer 월드 오브젝트). InGameScene.unity의 "Gear"에 붙이고, InGameScene이 Init()을 호출한다.
/// 기획서 3-4 「인게임 리디자인 (12/3)」: G1 남보라 기어 + F1 양옆 틀 + K4 키 칸.
/// - 라인 위치·판정선 높이·화면 위아래 끝(월드 y)을 노트 표시에 알려준다.
/// - 바탕 #1E1A2C 98%, 라인 구분선 · 마디선 라벤더. 양옆 테두리(흰 2px)는 라인 바깥 끝에 딱 붙이고(GearLayoutRules.BorderCenterX = ±2.009259),
///   안쪽 14px에 라벤더 빛 번짐(LaneGlowGradient를 옆으로 눕힘)을 깐다. 테두리 바깥에는 양옆 틀(Gear_SideFrame, 폭 18, 화면 높이 전체, 오른쪽 flipX)을 둔다.
/// - 판정선은 이미지(Resources/Images/InGame/JudgeLine, 분홍 → 보라)를 그대로 보여 준다: 색은 흰색(덧칠 없음), Draw Mode Sliced(좌우 9-slice),
///   크기 = 기어 폭 × 두께(GameConstants.Play.JudgeLineThicknessPx = 18). 세로 중심(JudgeLineY)은 씬 위치 그대로라 노트가 닿는 높이 · 판정 타이밍은 바뀌지 않는다.
///   판정선 높이 양옆 틀 위에 마름모(Gear_JudgeDiamond, 반대각 16, 가운데 x = 테두리 ∓ 10)를 둔다.
/// - 키 칸(K4, 화면 아래 120px): 받침 Key_Plate(테두리 −18 ~ +18, 키 칸 위 6px부터 화면 끝) + 라인 사이 칸막이 /
///   라인마다 칸 Key_Slot(라인 양옆 6 · 위아래 8 띄움) + Key_SlotFrame / 가운데 마름모(y 1004) / 아래 글자판 Key_LabelPlate + 키 이름(y 1048, 늘 보임).
///   누르면 칸 = 라인 색 + Key_SlotShine(흰 그라데이션), 테두리 흰색, 마름모 흰 채움, 키 이름 라인 색, 라인 빛 = 라인 색.
///   노트보다 위에 그려(sortingOrder) 놓친 노트가 판정선 아래를 지나 키 칸 뒤로 사라진다.
/// - 크기 · 위치는 Init에서 카메라 높이로 계산한다 (1080 화면 기준 px → 월드, 해상도가 바뀌어도 같은 비율). 그리는 순서는 GameConstants.InGameSort.
/// - 스프라이트(Key_* · Gear_*)는 Resources에서 Init 때 읽는다. 색은 모두 UITheme 인게임 묶음에서 Init 때 읽어 칠한다 (씬에 색을 직렬화하지 않는다).
/// </summary>
public class GearView : MonoBehaviour
{
    [Tooltip("라인 한 칸의 폭 (월드 단위)")]
    [Min(0.1f)] [SerializeField] private float laneWidth = 1f;
    [Tooltip("판정선 (Gear 아래 자식, SpriteRenderer Sliced, JudgeLine 이미지). 세로 중심에 노트가 닿는 순간이 노트 시간이다")]
    [SerializeField] private Transform judgeLine;
    [Tooltip("라인별 빛남 (A · S · ; · ' 순서). 키를 누르는 동안 켠다. 스프라이트는 아래가 진하고 위로 갈수록 투명한 LaneGlowGradient")]
    [SerializeField] private SpriteRenderer[] laneGlows;
    [Tooltip("화면 위아래 끝 계산에 쓰는 카메라")]
    [SerializeField] private Camera viewCamera;

    [Header("기어 바탕·선 (색은 UITheme)")]
    [Tooltip("기어 바탕 (LaneBackground)")]
    [SerializeField] private SpriteRenderer laneBackground;
    [Tooltip("양옆 테두리 (Border_Left, Border_Right 순서, Square)")]
    [SerializeField] private SpriteRenderer[] borders;
    [Tooltip("테두리 안쪽 빛 번짐 (Border_LeftGlow, Border_RightGlow 순서, LaneGlowGradient)")]
    [SerializeField] private SpriteRenderer[] borderGlows;
    [Tooltip("라인 구분선 (LaneDivider_1 ~ 3)")]
    [SerializeField] private SpriteRenderer[] laneDividers;
    [Tooltip("양옆 바깥 틀 (SideFrame_Left, SideFrame_Right 순서, Gear_SideFrame)")]
    [SerializeField] private SpriteRenderer[] sideFrames;
    [Tooltip("판정선 높이 마름모 (JudgeDiamond_Left, JudgeDiamond_Right 순서, Gear_JudgeDiamond)")]
    [SerializeField] private SpriteRenderer[] judgeDiamonds;

    [Header("키 칸 (KeyCells)")]
    [Tooltip("받침 (KeyCells/KeyPlate, Key_Plate Sliced)")]
    [SerializeField] private SpriteRenderer keyPlate;
    [Tooltip("받침 위 라인 사이 칸막이 (KeyCells/KeyPlateDivider_1 ~ 3, Square)")]
    [SerializeField] private SpriteRenderer[] keyPlateDividers;
    [Tooltip("키 칸 (KeyCell_0 ~ 3, Key_Slot Sliced). 라인 순서")]
    [SerializeField] private SpriteRenderer[] keyCells;
    [Tooltip("누를 때 겹치는 흰 그라데이션 (KeyCell_n/Shine, Key_SlotShine Sliced)")]
    [SerializeField] private SpriteRenderer[] keySlotShines;
    [Tooltip("키 칸 테두리 (KeyCell_n/Frame, Key_SlotFrame Sliced)")]
    [SerializeField] private SpriteRenderer[] keyCellFrames;
    [Tooltip("키 이름 (KeyCell_n/Label, TextMeshPro). 늘 보인다")]
    [SerializeField] private TMP_Text[] keyLabels;
    [Tooltip("키 이름 글자판 (KeyCell_n/LabelPlate, Key_LabelPlate Sliced)")]
    [SerializeField] private SpriteRenderer[] keyLabelPlates;
    [Tooltip("키 칸 마름모 테두리 (KeyCell_n/KeyDiamondLine_n, Key_DiamondLine 스프라이트)")]
    [SerializeField] private SpriteRenderer[] keyDiamondLines;
    [Tooltip("키 칸 가운데 마름모 (KeyCell_n/KeyDiamond_n, Key_Diamond 스프라이트). 평소 0.375배 라인 색, 누를 때 1배 흰색")]
    [SerializeField] private SpriteRenderer[] keyDiamonds;

    [Header("입장 연출 · 메트로놈 펄스 (12/3)")]
    [Tooltip("키 칸 묶음 (KeyCells). 입장 연출 때 받침 · 칸 · 글자판을 함께 아래에서 올린다")]
    [SerializeField] private Transform keyCellsRoot;
    [Tooltip("메트로놈 펄스 흰 테두리 마름모 (JudgeDiamondRing_Left, JudgeDiamondRing_Right 순서, Key_DiamondLine). 판정선 마름모 위에 겹쳐 퍼지며 사라진다")]
    [SerializeField] private SpriteRenderer[] judgeDiamondRings;

    public float LaneWidth => laneWidth;

    /// <summary>판정선 높이 (Gear 기준 로컬 y)</summary>
    public float JudgeLineY => judgeLine != null ? judgeLine.localPosition.y : 0f;

    /// <summary>화면 위 끝 (Gear 기준 로컬 y)</summary>
    public float ScreenTopY { get; private set; }

    /// <summary>화면 아래 끝 (Gear 기준 로컬 y)</summary>
    public float ScreenBottomY { get; private set; }

    /// <summary>키 칸 영역 위 끝 (Gear 기준 로컬 y). 키 칸 영역 아래 끝 = ScreenBottomY</summary>
    public float KeyCellTopY { get; private set; }

    /// <summary>1080 화면 기준 1px의 월드 길이 (카메라 높이 ÷ 1080)</summary>
    public float UnitsPerReferencePx { get; private set; }

    /// <summary>키 칸 받침 Key_Plate 위 끝 y (Gear 로컬). 라인 빛 기둥 아래 끝이 여기까지 내려온다</summary>
    public float KeyPlateTopY { get; private set; }

    /// <summary>판정선 그림 (확인용)</summary>
    public SpriteRenderer JudgeLineRenderer => judgeLine != null ? judgeLine.GetComponent<SpriteRenderer>() : null;

    /// <summary>오른쪽 테두리 가운데 x (확인용, 왼쪽은 부호만 반대)</summary>
    public float BorderCenterX => GearLayoutRules.BorderCenterX(laneWidth, GameConstants.Editor.LaneCount, GameConstants.Play.GearBorderWidthPx * UnitsPerReferencePx);

    /// <summary>양옆 테두리 (확인용: 0 왼쪽, 1 오른쪽)</summary>
    public SpriteRenderer GetBorder(int side) => Pick(borders, side);

    /// <summary>양옆 바깥 틀 (확인용: 0 왼쪽, 1 오른쪽)</summary>
    public SpriteRenderer GetSideFrame(int side) => Pick(sideFrames, side);

    /// <summary>판정선 높이 마름모 (확인용: 0 왼쪽, 1 오른쪽)</summary>
    public SpriteRenderer GetJudgeDiamond(int side) => Pick(judgeDiamonds, side);

    /// <summary>키 칸 받침 (확인용)</summary>
    public SpriteRenderer KeyPlate => keyPlate;

    /// <summary>라인 키 칸의 지금 채움 색 (확인용, 없으면 투명)</summary>
    public Color GetKeyCellColor(int lane) => Pick(keyCells, lane) != null ? keyCells[lane].color : Color.clear;

    /// <summary>라인 키 칸 테두리 (확인용)</summary>
    public SpriteRenderer GetKeyCellFrame(int lane) => Pick(keyCellFrames, lane);

    /// <summary>라인 키 칸 흰 그라데이션 (확인용)</summary>
    public SpriteRenderer GetKeySlotShine(int lane) => Pick(keySlotShines, lane);

    /// <summary>라인 빛 (확인용)</summary>
    public SpriteRenderer GetLaneGlow(int lane) => Pick(laneGlows, lane);

    /// <summary>라인 키가 눌려 보이는지 (확인용)</summary>
    public bool IsKeyCellPressed(int lane) => keyPressed != null && lane >= 0 && lane < keyPressed.Length && keyPressed[lane];

    private bool[] keyPressed;

    /// <summary>키 칸 마름모 (확인용)</summary>
    public SpriteRenderer GetKeyDiamond(int lane) => Pick(keyDiamonds, lane);

    /// <summary>키 칸 마름모 테두리 (확인용)</summary>
    public SpriteRenderer GetKeyDiamondLine(int lane) => Pick(keyDiamondLines, lane);

    /// <summary>키 이름 (확인용)</summary>
    public TMP_Text GetKeyLabel(int lane) => keyLabels != null && lane >= 0 && lane < keyLabels.Length ? keyLabels[lane] : null;

    /// <summary>키 이름 글자판 (확인용)</summary>
    public SpriteRenderer GetKeyLabelPlate(int lane) => Pick(keyLabelPlates, lane);

    private static SpriteRenderer Pick(SpriteRenderer[] renderers, int index) => renderers != null && index >= 0 && index < renderers.Length ? renderers[index] : null;

    /// <summary>
    /// 화면 끝을 계산하고 테두리 · 양옆 틀 · 판정선 · 키 칸 받침 · 라인 빛 기둥 · 키 칸을 배치한 뒤, UITheme 색을 입히고 라인 빛과 키 칸 눌림을 끈다.
    /// </summary>
    public void Init()
    {
        if (viewCamera == null) viewCamera = Camera.main;

        float halfHeight = viewCamera != null && viewCamera.orthographic ? viewCamera.orthographicSize : 5f;
        float cameraY = viewCamera != null ? viewCamera.transform.position.y : 0f;
        ScreenTopY = cameraY + halfHeight - transform.position.y;
        ScreenBottomY = cameraY - halfHeight - transform.position.y;
        UnitsPerReferencePx = halfHeight * 2f / GameConstants.Play.KeyCellReferenceHeightPx;
        KeyCellTopY = ScreenBottomY + GameConstants.Play.KeyCellHeightPx * UnitsPerReferencePx;
        KeyPlateTopY = GearLayoutRules.KeyPlateTopY(KeyCellTopY, GameConstants.Play.KeyCellVerticalPaddingPx * UnitsPerReferencePx,
            GameConstants.Play.KeyPlateTopAbovePx * UnitsPerReferencePx);
        if (keyPressed == null || keyPressed.Length != GameConstants.Editor.LaneCount) keyPressed = new bool[GameConstants.Editor.LaneCount];

        LayoutEdges();
        LayoutJudgeLine();
        LayoutKeyPlate();
        LayoutLaneGlows();
        LayoutKeyCells();
        LayoutKeyMarks();

        LayoutPulseRings();

        ApplyTheme(UITheme.Current);
        for (int lane = 0; lane < GameConstants.Editor.LaneCount; lane++)
            SetPressed(lane, false);

        CaptureIntroBase();
    }

    // ───── 입장 연출 · 메트로놈 펄스 (12/3, 기획서 3-4 「입장 연출」) ─────

    /// <summary>입장 연출이 움직이는 그림 하나의 최종 상태 (Init 끝에 저장, 연출은 여기에 오프셋 · 배율 · 알파만 곱한다)</summary>
    private struct IntroBase
    {
        public Transform Transform;
        public Renderer Renderer;
        public SpriteRenderer Sprite;
        public TMP_Text Text;
        public Vector3 Position;
        public Vector3 Scale;
        public Color Color;
        public Vector2 Size;
        /// <summary>옆으로 눕힌 그림(테두리 빛 번짐)이면 true: 화면 세로 = localScale.x</summary>
        public bool Rotated;
    }

    private IntroBase[] introGearBack = new IntroBase[0];
    private IntroBase[] introSideFrames = new IntroBase[0];
    private IntroBase[] introJudgeDiamonds = new IntroBase[0];
    private IntroBase[] introKeyFade = new IntroBase[0];
    private IntroBase[][] introKeyDiamonds = new IntroBase[0][];
    private IntroBase introJudgeLine;
    private Vector3 introKeyRootPosition;

    /// <summary>판정선 마름모 반대각 16px에 맞춘 메트로놈 펄스 테두리 마름모 배율 (Key_DiamondLine 원본 반대각 32px)</summary>
    private float pulseRingBaseScale;

    /// <summary>입장 연출로 숨긴 상태면 true (확인용, ApplyIntro(끝)에서 false)</summary>
    public bool IsIntroHidden { get; private set; }

    /// <summary>
    /// 판정선 마름모 위에 겹칠 메트로놈 펄스 흰 테두리 마름모(Key_DiamondLine)를 놓고 숨긴다. 색은 UITheme.judgeDiamondPulse.
    /// </summary>
    private void LayoutPulseRings()
    {
        if (judgeDiamondRings == null) return;
        Sprite line = LoadSprite(GameConstants.Play.KeyCellSpriteFolder, "Key_DiamondLine");
        pulseRingBaseScale = DiamondScale(line, GameConstants.Play.KeyDiamondSourceHalfDiagonalPx, GameConstants.Play.GearJudgeDiamondHalfDiagonalPx);
        for (int side = 0; side < judgeDiamondRings.Length; side++)
        {
            SpriteRenderer ring = judgeDiamondRings[side];
            SpriteRenderer mark = Pick(judgeDiamonds, side);
            if (ring == null) continue;
            ring.sprite = line;
            ring.drawMode = SpriteDrawMode.Simple;
            if (mark != null) ring.transform.localPosition = mark.transform.localPosition;
            ring.transform.localScale = new Vector3(pulseRingBaseScale, pulseRingBaseScale, 1f);
            ring.sortingOrder = GameConstants.InGameSort.JudgeDiamondPulseRing;
            ring.color = UITheme.Current.judgeDiamondPulse;
            ring.enabled = false;
        }
    }

    /// <summary>입장 연출이 움직이는 그림들의 최종 상태를 저장한다 (Init 끝, 배치 · 색이 끝난 뒤)</summary>
    private void CaptureIntroBase()
    {
        System.Collections.Generic.List<IntroBase> back = new System.Collections.Generic.List<IntroBase>();
        AddBase(back, laneBackground);
        AddBases(back, borders);
        AddBases(back, borderGlows);
        AddBases(back, laneDividers);
        introGearBack = back.ToArray();
        introSideFrames = Bases(sideFrames);
        introJudgeDiamonds = Bases(judgeDiamonds);
        introJudgeLine = Base(JudgeLineRenderer);

        // 키 받침 · 칸막이 · 칸 · 테두리 · 글자판 · 키 이름은 함께 알파를 곱한다 (누를 때만 보이는 Shine은 enabled로 꺼져 있다)
        System.Collections.Generic.List<IntroBase> key = new System.Collections.Generic.List<IntroBase>();
        AddBase(key, keyPlate);
        AddBases(key, keyPlateDividers);
        AddBases(key, keyCells);
        AddBases(key, keyCellFrames);
        AddBases(key, keyLabelPlates);
        if (keyLabels != null)
        {
            foreach (TMP_Text label in keyLabels)
            {
                if (label != null) key.Add(new IntroBase { Transform = label.transform, Text = label, Color = label.color });
            }
        }
        introKeyFade = key.ToArray();

        introKeyDiamonds = new IntroBase[GameConstants.Editor.LaneCount][];
        for (int lane = 0; lane < introKeyDiamonds.Length; lane++)
            introKeyDiamonds[lane] = new[] { Base(Pick(keyDiamondLines, lane)), Base(Pick(keyDiamonds, lane)) };

        introKeyRootPosition = keyCellsRoot != null ? keyCellsRoot.localPosition : Vector3.zero;
        IsIntroHidden = false;
    }

    private static IntroBase Base(SpriteRenderer renderer)
    {
        if (renderer == null) return default;
        Transform t = renderer.transform;
        float z = Mathf.Repeat(t.localEulerAngles.z, 180f);
        return new IntroBase
        {
            Transform = t, Renderer = renderer, Sprite = renderer, Position = t.localPosition, Scale = t.localScale,
            Color = renderer.color, Size = renderer.drawMode == SpriteDrawMode.Simple ? Vector2.zero : renderer.size,
            Rotated = Mathf.Abs(z - 90f) < 45f
        };
    }

    private static IntroBase[] Bases(SpriteRenderer[] renderers)
    {
        System.Collections.Generic.List<IntroBase> list = new System.Collections.Generic.List<IntroBase>();
        AddBases(list, renderers);
        return list.ToArray();
    }

    private static void AddBase(System.Collections.Generic.List<IntroBase> list, SpriteRenderer renderer)
    {
        if (renderer != null) list.Add(Base(renderer));
    }

    private static void AddBases(System.Collections.Generic.List<IntroBase> list, SpriteRenderer[] renderers)
    {
        if (renderers == null) return;
        foreach (SpriteRenderer renderer in renderers) AddBase(list, renderer);
    }

    /// <summary>저장한 색에 알파 비율을 곱해 칠한다</summary>
    private static void SetAlpha(IntroBase b, float alpha)
    {
        Color c = b.Color;
        c.a *= alpha;
        if (b.Sprite != null) b.Sprite.color = c;
        else if (b.Text != null) b.Text.color = c;
    }

    /// <summary>
    /// 입장 연출 t초(OnEnter부터 실제 초)의 기어 모습을 입힌다 (InGameIntroTimeline 값을 적용만 한다). 레이아웃 값은 바꾸지 않고
    /// Init 끝에 저장한 최종 상태에 오프셋 · 배율 · 알파만 곱한다. t ≥ 1.3초면 저장한 최종 상태 그대로 돌려놓는다.
    /// - 기어 바탕 · 테두리 · 빛 번짐 · 라인 구분선: 판정선 높이(JudgeLineY)를 피벗으로 세로 크기 · 알파 (판정선 세로 중심은 그대로)
    /// - 판정선: 가운데 기준 폭 (Sliced size.x) / 양옆 틀: 위 끝 피벗 세로 크기
    /// - 키 칸 묶음(KeyCells): 아래 오프셋, 받침 · 칸 · 글자판 · 키 이름 알파 / 키 칸 마름모: 라인별 알파 (칸과 함께 올라온다)
    /// - 판정선 마름모: 크기 · 알파
    /// </summary>
    public void ApplyIntro(float t)
    {
        InGameIntroFrame f = InGameIntroTimeline.Evaluate(t);
        float pivotY = JudgeLineY;

        foreach (IntroBase b in introGearBack)
        {
            float s = f.GearScaleY;
            Vector3 scale = b.Scale;
            if (b.Rotated) scale.x *= s; else scale.y *= s;
            b.Transform.localScale = scale;
            b.Transform.localPosition = new Vector3(b.Position.x, pivotY + (b.Position.y - pivotY) * s, b.Position.z);
            SetAlpha(b, f.GearAlpha);
        }

        if (introJudgeLine.Sprite != null)
        {
            introJudgeLine.Sprite.size = new Vector2(introJudgeLine.Size.x * f.JudgeLineWidth, introJudgeLine.Size.y);
            introJudgeLine.Sprite.enabled = f.JudgeLineWidth > 0f;
        }

        foreach (IntroBase b in introSideFrames)
        {
            if (b.Sprite.sprite == null) continue;
            float top = b.Position.y + b.Scale.y * b.Sprite.sprite.bounds.extents.y;
            float s = f.SideFrameScaleY;
            b.Transform.localScale = new Vector3(b.Scale.x, b.Scale.y * s, b.Scale.z);
            b.Transform.localPosition = new Vector3(b.Position.x, top - (top - b.Position.y) * s, b.Position.z);
        }

        if (keyCellsRoot != null)
            keyCellsRoot.localPosition = introKeyRootPosition - new Vector3(0f, Px(f.KeyOffsetPx), 0f);
        foreach (IntroBase b in introKeyFade) SetAlpha(b, f.KeyAlpha);
        for (int lane = 0; lane < introKeyDiamonds.Length; lane++)
        {
            float alpha = InGameIntroTimeline.KeyDiamondAlpha(t, lane);
            foreach (IntroBase b in introKeyDiamonds[lane])
            {
                if (b.Sprite != null) SetAlpha(b, alpha);
            }
        }

        foreach (IntroBase b in introJudgeDiamonds)
        {
            b.Transform.localScale = b.Scale * f.JudgeDiamondScale;
            SetAlpha(b, f.JudgeDiamondAlpha);
        }

        IsIntroHidden = t < GameConstants.InGameIntro.TotalSeconds;
    }

    /// <summary>
    /// 메트로놈 펄스 (곡 시간 진행도 0 ~ 1, 펄스 밖이면 음수): 판정선 양옆 마름모 크기 1 → 1.25 → 1 (sin),
    /// 흰 테두리 마름모 1 → 1.9배로 퍼지며 알파 1 → 0. 펄스 밖이면 마름모 크기 1 · 테두리 숨김.
    /// </summary>
    public void ApplyPulse(float pulse)
    {
        float diamondScale = InGameIntroTimeline.PulseDiamondScale(pulse);
        foreach (IntroBase b in introJudgeDiamonds) b.Transform.localScale = b.Scale * diamondScale;

        if (judgeDiamondRings == null) return;
        float ringAlpha = InGameIntroTimeline.PulseRingAlpha(pulse);
        float ringScale = pulseRingBaseScale * InGameIntroTimeline.PulseRingScale(pulse);
        Color color = UITheme.Current.judgeDiamondPulse;
        foreach (SpriteRenderer ring in judgeDiamondRings)
        {
            if (ring == null) continue;
            ring.enabled = ringAlpha > 0f;
            ring.transform.localScale = new Vector3(ringScale, ringScale, 1f);
            ring.color = UITheme.WithAlpha(color, color.a * ringAlpha);
        }
    }

    /// <summary>메트로놈 펄스 흰 테두리 마름모 (확인용: 0 왼쪽, 1 오른쪽)</summary>
    public SpriteRenderer GetJudgeDiamondRing(int side) => Pick(judgeDiamondRings, side);

    /// <summary>키 칸 묶음 (확인용)</summary>
    public Transform KeyCellsRoot => keyCellsRoot;

    /// <summary>px(1080 기준)를 월드 길이로</summary>
    private float Px(float px) => px * UnitsPerReferencePx;

    /// <summary>
    /// 양옆 테두리(흰 2px) · 안쪽 빛 번짐(14px) · 바깥 틀(Gear_SideFrame 18px) · 판정선 높이 마름모를 놓는다.
    /// 테두리는 라인 바깥 끝에 딱 붙인다 (씬 값 대신 GearLayoutRules로 계산).
    /// </summary>
    private void LayoutEdges()
    {
        int lanes = GameConstants.Editor.LaneCount;
        float borderWidth = Px(GameConstants.Play.GearBorderWidthPx);
        float borderX = GearLayoutRules.BorderCenterX(laneWidth, lanes, borderWidth);
        float edgeX = GearLayoutRules.LaneEdgeX(laneWidth, lanes);
        float height = ScreenTopY - ScreenBottomY;
        float centerY = (ScreenTopY + ScreenBottomY) * 0.5f;
        Sprite sideFrame = LoadSprite(GameConstants.Play.GearSpriteFolder, GameConstants.Play.GearSideFrameSprite);
        Sprite diamond = LoadSprite(GameConstants.Play.GearSpriteFolder, GameConstants.Play.GearJudgeDiamondSprite);
        float frameX = GearLayoutRules.SideFrameCenterX(laneWidth, lanes, borderWidth, Px(GameConstants.Play.GearSideFrameWidthPx));
        float diamondX = GearLayoutRules.JudgeDiamondCenterX(laneWidth, lanes, borderWidth, Px(GameConstants.Play.GearJudgeDiamondOffsetPx));

        for (int side = 0; side < 2; side++)
        {
            float sign = side == 0 ? -1f : 1f;

            SpriteRenderer border = Pick(borders, side);
            if (border != null)
            {
                border.drawMode = SpriteDrawMode.Simple;
                border.transform.localPosition = new Vector3(sign * borderX, centerY, 0f);
                SetWorldSize(border, borderWidth, height);
                border.sortingOrder = GameConstants.InGameSort.Lines;
            }

            // LaneGlowGradient는 pivot이 진한 아래 끝이다. 옆으로 눕혀(왼쪽 −90°, 오른쪽 +90°) 진한 끝을 테두리 안쪽 끝에 붙이고 안쪽으로 옅어지게 한다
            SpriteRenderer glow = Pick(borderGlows, side);
            if (glow != null && glow.sprite != null)
            {
                Vector2 native = glow.sprite.bounds.size;
                glow.drawMode = SpriteDrawMode.Simple;
                glow.transform.localPosition = new Vector3(sign * edgeX, centerY, 0f);
                glow.transform.localRotation = Quaternion.Euler(0f, 0f, side == 0 ? -90f : 90f);
                glow.transform.localScale = new Vector3(height / native.x, Px(GameConstants.Play.GearBorderGlowWidthPx) / native.y, 1f);
                glow.sortingOrder = GameConstants.InGameSort.Lines;
            }

            SpriteRenderer frame = Pick(sideFrames, side);
            if (frame != null)
            {
                frame.sprite = sideFrame;
                frame.drawMode = SpriteDrawMode.Simple;
                frame.flipX = side == 1;
                frame.transform.localPosition = new Vector3(sign * frameX, centerY, 0f);
                SetWorldSize(frame, Px(GameConstants.Play.GearSideFrameWidthPx), height);
                frame.sortingOrder = GameConstants.InGameSort.Lines;
            }

            SpriteRenderer mark = Pick(judgeDiamonds, side);
            if (mark != null)
            {
                mark.sprite = diamond;
                mark.drawMode = SpriteDrawMode.Simple;
                mark.transform.localPosition = new Vector3(sign * diamondX, JudgeLineY, 0f);
                float scale = DiamondScale(diamond, GameConstants.Play.GearJudgeDiamondSourceHalfDiagonalPx, GameConstants.Play.GearJudgeDiamondHalfDiagonalPx);
                mark.transform.localScale = new Vector3(scale, scale, 1f);
                mark.sortingOrder = GameConstants.InGameSort.JudgeDiamond;
            }
        }
    }

    /// <summary>Simple 스프라이트를 월드 크기(폭 × 높이)로 늘린다 (회전 없음)</summary>
    private static void SetWorldSize(SpriteRenderer renderer, float width, float height)
    {
        if (renderer.sprite == null) return;
        Vector2 native = renderer.sprite.bounds.size;
        renderer.transform.localRotation = Quaternion.identity;
        renderer.transform.localScale = new Vector3(width / native.x, height / native.y, 1f);
    }

    /// <summary>
    /// 판정선을 기어 폭 × 두께(JudgeLineThicknessPx = 18, 1080 기준 px)로 맞춘다. 위치(세로 중심)는 그대로 둔다.
    /// 이미지를 그대로 보여 주므로 색은 흰색, 크기는 scale이 아니라 Sliced size로 정한다 (좌우 끝 모양 유지).
    /// </summary>
    private void LayoutJudgeLine()
    {
        SpriteRenderer line = JudgeLineRenderer;
        if (line == null) return;

        line.transform.localScale = Vector3.one;
        line.drawMode = SpriteDrawMode.Sliced;
        line.color = Color.white;
        line.size = GearLayoutRules.JudgeLineSize(laneWidth, GameConstants.Editor.LaneCount, GameConstants.Play.JudgeLineThicknessPx, UnitsPerReferencePx);
    }

    /// <summary>
    /// 받침 Key_Plate: 테두리 가운데 −18 ~ +18 (양옆 틀과 이어짐), 키 칸 위 6px부터 화면 아래 끝까지. 라인 사이 칸막이도 같은 높이.
    /// </summary>
    private void LayoutKeyPlate()
    {
        int lanes = GameConstants.Editor.LaneCount;
        float top = KeyPlateTopY;
        float height = top - ScreenBottomY;
        float centerY = ScreenBottomY + height * 0.5f;

        if (keyPlate != null)
        {
            keyPlate.sprite = LoadSprite(GameConstants.Play.KeyCellSpriteFolder, "Key_Plate");
            keyPlate.drawMode = SpriteDrawMode.Sliced;
            keyPlate.transform.localPosition = new Vector3(0f, centerY, 0f);
            keyPlate.transform.localScale = Vector3.one;
            keyPlate.size = new Vector2(GearLayoutRules.KeyPlateWidth(laneWidth, lanes, Px(GameConstants.Play.GearBorderWidthPx), Px(GameConstants.Play.KeyPlateOverhangPx)), height);
            keyPlate.sortingOrder = GameConstants.InGameSort.KeyPlate;
        }

        if (keyPlateDividers == null) return;
        for (int i = 0; i < keyPlateDividers.Length; i++)
        {
            SpriteRenderer divider = keyPlateDividers[i];
            if (divider == null) continue;
            // 칸막이 i는 라인 i와 i+1 사이
            float x = (GetLaneX(i) + GetLaneX(i + 1)) * 0.5f;
            divider.drawMode = SpriteDrawMode.Simple;
            divider.transform.localPosition = new Vector3(x, centerY, 0f);
            SetWorldSize(divider, Px(GameConstants.Play.KeyPlateDividerWidthPx), height);
            divider.sortingOrder = GameConstants.InGameSort.KeyPlateDivider;
        }
    }

    /// <summary>
    /// 누른 라인 빛 기둥 LaneGlow_0~3 (LaneGlowGradient, pivot = 진한 아래 끝)을 키 칸 받침 위 끝 ~ 판정선 + 324px로 맞춘다.
    /// 아래 끝은 받침 위 끝보다 1px 아래(받침이 위에 그려져 덮는다)라 판정선 ~ 받침 사이가 끊겨 보이지 않는다. x · 폭 · 색 · 켜고 끄기는 그대로.
    /// </summary>
    private void LayoutLaneGlows()
    {
        if (laneGlows == null) return;
        GearLayoutRules.LaneGlowSpan(JudgeLineY, KeyPlateTopY, Px(GameConstants.Play.LaneGlowAboveJudgePx), Px(GameConstants.Play.LaneGlowPlateOverlapPx),
            out float bottomY, out float height);
        for (int lane = 0; lane < laneGlows.Length; lane++)
        {
            SpriteRenderer glow = laneGlows[lane];
            if (glow == null || glow.sprite == null) continue;
            float nativeHeight = glow.sprite.bounds.size.y;
            Vector3 position = glow.transform.localPosition;
            glow.drawMode = SpriteDrawMode.Simple;
            glow.transform.localPosition = new Vector3(position.x, bottomY, position.z);
            Vector3 scale = glow.transform.localScale;
            glow.transform.localScale = new Vector3(scale.x, height / nativeHeight, scale.z);
        }
    }

    /// <summary>
    /// 키 칸 Key_Slot · Key_SlotShine · Key_SlotFrame: 키 칸 영역(화면 아래 120px)에서 라인 양옆 6px · 위아래 8px 띄운 크기.
    /// </summary>
    private void LayoutKeyCells()
    {
        if (keyCells == null) return;
        Sprite slot = LoadSprite(GameConstants.Play.KeyCellSpriteFolder, "Key_Slot");
        Sprite shine = LoadSprite(GameConstants.Play.KeyCellSpriteFolder, "Key_SlotShine");
        Sprite frame = LoadSprite(GameConstants.Play.KeyCellSpriteFolder, "Key_SlotFrame");
        float areaHeight = Px(GameConstants.Play.KeyCellHeightPx);
        Vector2 size = new Vector2(laneWidth - Px(GameConstants.Play.KeyCellSidePaddingPx) * 2f, areaHeight - Px(GameConstants.Play.KeyCellVerticalPaddingPx) * 2f);

        for (int lane = 0; lane < keyCells.Length; lane++)
        {
            SpriteRenderer cell = keyCells[lane];
            if (cell == null) continue;
            cell.transform.localPosition = new Vector3(GetLaneX(lane), ScreenBottomY + areaHeight * 0.5f, 0f);
            SetSliced(cell, slot, size, GameConstants.InGameSort.KeyCell);
            SetSliced(Pick(keySlotShines, lane), shine, size, GameConstants.InGameSort.KeySlotShine);
            SetSliced(Pick(keyCellFrames, lane), frame, size, GameConstants.InGameSort.KeyCellFrame);
        }
    }

    /// <summary>Sliced 스프라이트를 넣고 크기·순서를 정한다 (키 칸 가운데에 겹친다)</summary>
    private static void SetSliced(SpriteRenderer renderer, Sprite sprite, Vector2 size, int sortingOrder)
    {
        if (renderer == null) return;
        renderer.sprite = sprite;
        renderer.drawMode = SpriteDrawMode.Sliced;
        renderer.transform.localScale = Vector3.one;
        renderer.size = size;
        renderer.sortingOrder = sortingOrder;
    }

    /// <summary>
    /// 키 칸 마름모(y 1004) · 키 이름 글자판과 키 이름(y 1048)을 놓고 스프라이트 · 크기 · 그리는 순서를 정한다.
    /// 마름모 크기는 표시 px(반대각 16)를 원본 px와 PPU로 나눈 배율로 맞춘다.
    /// </summary>
    private void LayoutKeyMarks()
    {
        Sprite diamondLine = LoadSprite(GameConstants.Play.KeyCellSpriteFolder, "Key_DiamondLine");
        Sprite diamond = LoadSprite(GameConstants.Play.KeyCellSpriteFolder, "Key_Diamond");
        Sprite labelPlate = LoadSprite(GameConstants.Play.KeyCellSpriteFolder, "Key_LabelPlate");
        float diamondY = ScreenTopY - Px(GameConstants.Play.KeyDiamondCenterYPx);
        float labelY = ScreenTopY - Px(GameConstants.Play.KeyLabelCenterYPx);
        float fontSize = KeyLabelFontSize(UnitsPerReferencePx);
        Vector2 plateSize = new Vector2(Px(GameConstants.Play.KeyLabelPlateWidthPx), Px(GameConstants.Play.KeyLabelPlateHeightPx));

        for (int lane = 0; lane < GameConstants.Editor.LaneCount; lane++)
        {
            Vector3 center = new Vector3(GetLaneX(lane), diamondY, 0f);
            Place(Pick(keyDiamondLines, lane), diamondLine, center, KeyDiamondScale(diamondLine, 1f), GameConstants.InGameSort.KeyDiamond);
            Place(Pick(keyDiamonds, lane), diamond, center, KeyDiamondScale(diamond, GameConstants.Play.KeyDiamondDotScale), GameConstants.InGameSort.KeyDiamond);

            Vector3 labelCenter = new Vector3(GetLaneX(lane), labelY, 0f);
            SpriteRenderer plate = Pick(keyLabelPlates, lane);
            if (plate != null)
            {
                plate.transform.position = transform.TransformPoint(labelCenter);
                SetSliced(plate, labelPlate, plateSize, GameConstants.InGameSort.KeyDiamond);
            }

            TMP_Text label = GetKeyLabel(lane);
            if (label == null) continue;
            label.transform.position = transform.TransformPoint(labelCenter);
            label.fontSize = fontSize;
            label.alignment = TextAlignmentOptions.Center;
            label.enabled = true;
            Renderer labelRenderer = label.GetComponent<Renderer>();
            if (labelRenderer != null) labelRenderer.sortingOrder = GameConstants.InGameSort.KeyLabel;
        }
    }

    /// <summary>키 이름 TMP(월드) 글꼴 크기: 표시 px × 1px 월드 길이 × 10 (TextMeshPro 월드 글꼴 크기 1 = 0.1유닛)</summary>
    public static float KeyLabelFontSize(float unitsPerPx) => GameConstants.Play.KeyLabelFontPx * unitsPerPx * 10f;

    /// <summary>키 칸 마름모 배율: 반대각 16px × 배율이 되게 (원본 반대각 32px, PPU 100)</summary>
    private float KeyDiamondScale(Sprite sprite, float scale)
    {
        return DiamondScale(sprite, GameConstants.Play.KeyDiamondSourceHalfDiagonalPx, GameConstants.Play.KeyDiamondHalfDiagonalPx * scale);
    }

    /// <summary>마름모 이미지 배율: 원본 반대각(px)이 화면 반대각(px)이 되게</summary>
    private float DiamondScale(Sprite sprite, float sourceHalfDiagonalPx, float displayHalfDiagonalPx)
    {
        if (sprite == null) return 0f;
        float nativeHalfUnits = sourceHalfDiagonalPx / sprite.pixelsPerUnit;
        return displayHalfDiagonalPx * UnitsPerReferencePx / nativeHalfUnits;
    }

    private void Place(SpriteRenderer renderer, Sprite sprite, Vector3 gearLocalCenter, float scale, int sortingOrder)
    {
        if (renderer == null) return;
        renderer.sprite = sprite;
        renderer.drawMode = SpriteDrawMode.Simple;
        renderer.transform.position = transform.TransformPoint(gearLocalCenter);
        renderer.transform.localScale = new Vector3(scale, scale, 1f);
        renderer.sortingOrder = sortingOrder;
    }

    private static Sprite LoadSprite(string folder, string name)
    {
        Sprite sprite = Resources.Load<Sprite>(folder + name);
        if (sprite == null) Debug.LogWarning($"[GearView] Resources/{folder}{name} 이미지가 없습니다.");
        return sprite;
    }

    /// <summary>라인 마름모를 눌림 상태로 칠한다 (평소: 테두리 + 0.375배 점 라인 색, 누를 때: 테두리 끔 + 1배 흰색)</summary>
    private void PaintDiamond(int lane, bool pressed, UITheme theme)
    {
        SpriteRenderer line = Pick(keyDiamondLines, lane);
        if (line != null)
        {
            line.color = theme.NoteColor(lane);
            line.enabled = !pressed;
        }
        SpriteRenderer diamond = Pick(keyDiamonds, lane);
        if (diamond != null)
        {
            diamond.color = pressed ? theme.keyDiamondPressed : theme.NoteColor(lane);
            diamond.enabled = true;
            float scale = KeyDiamondScale(diamond.sprite, pressed ? 1f : GameConstants.Play.KeyDiamondDotScale);
            diamond.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }

    /// <summary>기어 바탕 · 테두리 · 빛 번짐 · 구분선 · 받침 · 글자판 · 라인 빛 색을 테마로 칠한다 (키 칸은 SetPressed가, 판정선 · 틀 · 마름모 · 받침은 이미지 그대로라 흰색)</summary>
    private void ApplyTheme(UITheme theme)
    {
        if (laneBackground != null) laneBackground.color = theme.gearBackground;
        Paint(borders, theme.gearEdge);
        Paint(borderGlows, theme.gearEdgeGlow);
        Paint(laneDividers, theme.laneDivider);
        Paint(sideFrames, Color.white);
        Paint(judgeDiamonds, Color.white);
        if (keyPlate != null) keyPlate.color = Color.white;
        Paint(keyPlateDividers, theme.keyPlateDivider);
        Paint(keyLabelPlates, theme.keyLabelPlate);
        if (laneGlows == null) return;
        for (int lane = 0; lane < laneGlows.Length; lane++)
        {
            if (laneGlows[lane] != null) laneGlows[lane].color = LaneGlowColor(theme, lane);
        }
    }

    /// <summary>라인 빛 색 = 라인 색 NoteColor, 알파 laneGlowAlpha</summary>
    public static Color LaneGlowColor(UITheme theme, int lane) => UITheme.WithAlpha(theme.NoteColor(lane), theme.laneGlowAlpha);

    private static void Paint(SpriteRenderer[] renderers, Color color)
    {
        if (renderers == null) return;
        foreach (SpriteRenderer renderer in renderers)
        {
            if (renderer != null) renderer.color = color;
        }
    }

    /// <summary>
    /// 키 이름을 바꾼다 (InGameInput이 입력 에셋 바인딩에서 읽은 키 이름). 라인 순서.
    /// </summary>
    public void SetKeyLabels(string[] labels)
    {
        if (keyLabels == null || labels == null) return;
        for (int lane = 0; lane < keyLabels.Length && lane < labels.Length; lane++)
        {
            if (keyLabels[lane] != null) keyLabels[lane].text = labels[lane];
        }
    }

    /// <summary>
    /// 라인 가운데 x (Gear 기준 로컬). 라인 0이 왼쪽 끝이다.
    /// </summary>
    public float GetLaneX(int lane)
    {
        return (lane - (GameConstants.Editor.LaneCount - 1) * 0.5f) * laneWidth;
    }

    /// <summary>
    /// 키를 누르는 동안 라인을 빛나게 하고 키 칸을 누름 모양으로 바꾼다 (K4). 색은 UITheme 인게임 묶음.
    /// - 평소: 칸 #16131F, 테두리 라벤더 18%, 마름모 테두리 + 가운데 0.375배(라인 색), 키 이름 흰색.
    /// - 누름: 칸 = 라인 색 + 흰 그라데이션(Key_SlotShine), 테두리 흰색, 마름모 테두리를 끄고 Key_Diamond 1배 흰색, 키 이름 라인 색.
    /// 라인 빛남은 개발용 설정(DevPlaySettings.LaneGlowEnabled)이 꺼져 있으면 켜지 않는다 (끄기는 항상 한다). 키 칸은 설정과 상관없이 바꾼다.
    /// 자동 플레이·일시정지도 이 함수 하나로 켜고 끈다 (InGameScene).
    /// </summary>
    public void SetPressed(int lane, bool pressed)
    {
        if (lane < 0 || lane >= GameConstants.Editor.LaneCount) return;

        if (laneGlows != null && lane < laneGlows.Length && laneGlows[lane] != null)
            laneGlows[lane].enabled = pressed && DevPlaySettings.LaneGlowEnabled;

        UITheme theme = UITheme.Current;
        Color laneColor = theme.NoteColor(lane);
        if (keyPressed != null && lane < keyPressed.Length) keyPressed[lane] = pressed;
        SpriteRenderer cell = Pick(keyCells, lane);
        if (cell != null) cell.color = pressed ? laneColor : theme.keyCell;
        SpriteRenderer shine = Pick(keySlotShines, lane);
        if (shine != null)
        {
            shine.color = theme.keySlotShine;
            shine.enabled = pressed;
        }
        SpriteRenderer frame = Pick(keyCellFrames, lane);
        if (frame != null) frame.color = pressed ? theme.keyCellFramePressed : theme.keyCellFrame;
        TMP_Text label = GetKeyLabel(lane);
        if (label != null) label.color = pressed ? laneColor : theme.keyLabel;
        PaintDiamond(lane, pressed, theme);
    }
}
