using System.Collections.Generic;
using System.Text;

/// <summary>
/// 크레딧 문구 조립 (순수 함수, 와이어프레임 23_Popup_Credits). 고정 문구는 GameConstants.Credits에 있다.
/// - 음악 이름 = 곡 목록(SongDatabase) 순서의 곡 제목 + 타이틀 · 결과 테마곡. 빈 제목 · 같은 제목은 한 번만 넣는다.
/// - 효과음은 넣지 않는다 (표기 의무 없음).
/// </summary>
public static class CreditsRules
{
    /// <summary>음악 이름 목록: 곡 제목(목록 순서, 빈 · 겹친 제목 뺌) → TitleThemeName → ResultThemeName</summary>
    public static List<string> BuildMusicNames(IEnumerable<string> songTitles)
    {
        List<string> names = new List<string>();
        if (songTitles != null)
        {
            foreach (string title in songTitles)
            {
                if (string.IsNullOrWhiteSpace(title)) continue;
                string trimmed = title.Trim();
                if (!names.Contains(trimmed)) names.Add(trimmed);
            }
        }
        names.Add(GameConstants.Credits.TitleThemeName);
        names.Add(GameConstants.Credits.ResultThemeName);
        return names;
    }

    /// <summary>
    /// 팝업 곡 이름 줄: 곡 제목을 perLine개씩 " · "로 이어 한 줄씩, 테마곡 둘은 마지막 줄 (와이어프레임: 곡 3개 줄 + 테마곡 줄).
    /// </summary>
    public static string BuildPopupMusicLines(IEnumerable<string> songTitles, int perLine)
    {
        List<string> names = BuildMusicNames(songTitles);
        int songCount = names.Count - 2;
        if (perLine < 1) perLine = 1;

        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < songCount; i += perLine)
        {
            int count = System.Math.Min(perLine, songCount - i);
            sb.Append(string.Join(GameConstants.Credits.PopupSeparator, names.GetRange(i, count))).Append('\n');
        }
        sb.Append(string.Join(GameConstants.Credits.PopupSeparator, names.GetRange(songCount, 2)));
        return sb.ToString();
    }

    /// <summary>팝업 서체 이름 줄 ("넥슨 Lv.2 고딕 · 넥슨 카트 고딕")</summary>
    public static string BuildPopupFontLine()
    {
        return string.Join(GameConstants.Credits.PopupSeparator, GameConstants.Credits.FontNames);
    }

    /// <summary>팝업 개발 줄 ("개발  JYJStudio")</summary>
    public static string BuildPopupDeveloperLine()
    {
        return GameConstants.Credits.DeveloperLabel + GameConstants.Credits.PopupLabelGap + GameConstants.Credits.DeveloperName;
    }

    /// <summary>줄바꿈(CRLF · LF)과 줄 끝 공백을 맞춘다 (README 템플릿과 상수 비교용)</summary>
    public static string NormalizeLines(string text)
    {
        if (text == null) return string.Empty;
        string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        for (int i = 0; i < lines.Length; i++) lines[i] = lines[i].TrimEnd();
        return string.Join("\n", lines).Trim('\n');
    }
}
