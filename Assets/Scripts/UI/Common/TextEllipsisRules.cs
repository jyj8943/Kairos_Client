using System;
using System.Globalization;

/// <summary>
/// 한 줄 글자를 폭에 맞춰 말줄임하는 규칙 (순수 함수 · EditMode 테스트용). 폭은 호출하는 쪽이 TMP GetPreferredValues로 잰다.
/// - 채보 삭제 확인 · 완료 팝업의 「채보 이름」 줄 (12/1): 「…」 안에서 줄인다 → 「앞부분…」.
/// - 글자는 텍스트 요소(서로게이트 쌍 · 결합 문자 묶음) 단위로 자른다 (반쪽 글자가 남지 않게).
/// </summary>
public static class TextEllipsisRules
{
    /// <summary>
    /// open + text + close 를 measure로 잰 폭이 maxWidth 이하이면 그대로, 넘으면 open + (앞부분) + ellipsis + close 가 maxWidth 이하인 가장 긴 앞부분으로 줄인다.
    /// 앞부분이 한 글자도 들어가지 않으면 open + ellipsis + close.
    /// </summary>
    /// <param name="measure">글자 한 줄의 폭 (TMP GetPreferredValues().x)</param>
    /// <returns>여는 · 닫는 글자까지 붙인 한 줄</returns>
    public static string FitWrapped(string text, string open, string close, string ellipsis, float maxWidth, Func<string, float> measure)
    {
        text ??= string.Empty;
        open ??= string.Empty;
        close ??= string.Empty;
        ellipsis ??= string.Empty;

        string whole = open + text + close;
        if (measure == null || measure(whole) <= maxWidth) return whole;

        // 텍스트 요소 경계 (StringInfo): 앞에서부터 k개 요소의 끝 위치
        int[] starts = StringInfo.ParseCombiningCharacters(text);
        int low = 0;
        int high = starts.Length - 1; // 전부는 이미 넘친다 → 최대 (요소 수 - 1)개
        while (low < high)
        {
            int mid = (low + high + 1) / 2;
            if (measure(open + Prefix(text, starts, mid) + ellipsis + close) <= maxWidth) low = mid;
            else high = mid - 1;
        }
        return open + Prefix(text, starts, low) + ellipsis + close;
    }

    /// <summary>앞에서부터 count개 텍스트 요소</summary>
    private static string Prefix(string text, int[] starts, int count)
    {
        if (count <= 0) return string.Empty;
        if (count >= starts.Length) return text;
        return text.Substring(0, starts[count]).TrimEnd();
    }
}
