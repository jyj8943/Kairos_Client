using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// 결과 화면 PlayMode 테스트 공용 확인 (ResultIntroPlayTests · PauseResultSoundPlayTests가 같이 쓴다).
/// - AssertKairosFinished: 카이로스 · 대화창이 끝 상태인지 (Talk 알파 1 · 튐 없음 · 대화창 알파 · 크기 1)
/// - ValueAlphas: 결과 패널 값 요소 CanvasGroup 알파들
/// </summary>
public static class ResultTestUtil
{
    /// <summary>카이로스 · 대화창 끝 상태 (label을 실패 메시지 앞에 붙인다)</summary>
    public static void AssertKairosFinished(Canvas_Result canvas, string label)
    {
        Assert.AreEqual(1f, canvas.KairosTalkImage.color.a, label + ": Talk 알파 1");
        Assert.AreEqual(canvas.KairosBasePosition, canvas.KairosRect.anchoredPosition, label + ": 튐 없음");
        Assert.AreEqual(1f, canvas.Dialog.Alpha, label + ": 대화창 알파 1");
        Assert.AreEqual(1f, canvas.Dialog.Scale, label + ": 대화창 크기 1");
    }

    /// <summary>값 요소 CanvasGroup 알파들 (패널 안, CanvasGroup이 붙은 것)</summary>
    public static List<float> ValueAlphas(Canvas_Result canvas)
    {
        List<float> list = new List<float>();
        Transform panel = canvas.transform.Find("Img_ResultPanel");
        foreach (CanvasGroup g in panel.GetComponentsInChildren<CanvasGroup>(true))
        {
            // 흐르는 제목 글자의 CanvasGroup은 연출이 아니라 마퀴가 쓴다 (연출 알파는 그 칸에 있다)
            if (g.GetComponent<UIMarqueeText>() == null && g.GetComponentInParent<UIMarqueeText>(true) != null) continue;
            list.Add(g.alpha);
        }
        return list;
    }
}
