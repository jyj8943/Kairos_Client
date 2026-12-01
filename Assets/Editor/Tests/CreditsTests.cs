using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 크레딧 문구 조립(CreditsRules)과 zip 안 README 템플릿(tools/README_template.txt)이 GameConstants.Credits와 같은지 확인한다 (와이어프레임 23_Popup_Credits).
/// - 곡 이름 줄: 곡 목록 순서 → 테마곡 둘은 늘 끝, 빈 · 겹친 제목 뺌, 한 줄 곡 수 넘으면 다음 줄
/// - 효과음(Pixabay)은 넣지 않는다
/// - 넥슨 안내 원문 · 서체 이름 · Suno 문구 · 개발 줄 · 곡 이름(곡 목록 순서 + 테마곡, 팝업과 같은 순서)이 템플릿에 그대로 있다. 템플릿에 {VERSION}이 있다
/// </summary>
public class CreditsTests
{
    private const string TemplateRelativePath = "tools/README_template.txt";
    private const string SongDatabasePath = "Assets/Data/Songs/SongDatabase.asset";

    [Test]
    public void MusicNames_SongOrderThenThemes()
    {
        List<string> names = CreditsRules.BuildMusicNames(new[] { "B Song", "A Song", "", "B Song", "  C Song " });
        CollectionAssert.AreEqual(new[] { "B Song", "A Song", "C Song", GameConstants.Credits.TitleThemeName, GameConstants.Credits.ResultThemeName }, names);

        List<string> none = CreditsRules.BuildMusicNames(null);
        CollectionAssert.AreEqual(new[] { GameConstants.Credits.TitleThemeName, GameConstants.Credits.ResultThemeName }, none, "곡이 없어도 테마곡");
    }

    [Test]
    public void PopupMusicLines_SongsPerLine_ThemesLast()
    {
        string sep = GameConstants.Credits.PopupSeparator;
        string themes = GameConstants.Credits.TitleThemeName + sep + GameConstants.Credits.ResultThemeName;

        Assert.AreEqual("A" + sep + "B" + sep + "C\n" + themes, CreditsRules.BuildPopupMusicLines(new[] { "A", "B", "C" }, 3), "곡 3개 = 한 줄 + 테마곡 줄");
        Assert.AreEqual("A" + sep + "B" + sep + "C\nD\n" + themes, CreditsRules.BuildPopupMusicLines(new[] { "A", "B", "C", "D" }, 3), "곡 4개 = 두 줄");
        Assert.AreEqual(themes, CreditsRules.BuildPopupMusicLines(new string[0], 3), "곡 없음 = 테마곡 줄만");
    }

    [Test]
    public void Credits_NoSoundEffectSource()
    {
        StringBuilder all = new StringBuilder();
        all.Append(GameConstants.Credits.NexonNotice).Append(GameConstants.Credits.MusicSource);
        all.Append(CreditsRules.BuildPopupMusicLines(SongTitles(), GameConstants.Credits.PopupSongsPerLine));
        StringAssert.DoesNotContain("Pixabay", all.ToString(), "효과음 출처는 넣지 않는다");
        StringAssert.DoesNotContain("효과음", all.ToString());
        StringAssert.DoesNotContain("Pixabay", ReadTemplate());
    }

    [Test]
    public void Template_MatchesCreditsConstants()
    {
        string template = CreditsRules.NormalizeLines(ReadTemplate());

        StringAssert.Contains("{VERSION}", template, "버전 자리표시");
        StringAssert.Contains(CreditsRules.NormalizeLines(GameConstants.Credits.NexonNotice), template, "넥슨 안내 원문이 템플릿과 같다 (줄이지 않음)");
        StringAssert.Contains(GameConstants.Credits.FontsHeading + ": " + string.Join(GameConstants.Credits.TextSeparator, GameConstants.Credits.FontNames), template, "서체 줄");
        StringAssert.Contains(GameConstants.Credits.MusicSource, template, "Suno 문구");
        StringAssert.Contains(GameConstants.Credits.GameName + " — " + GameConstants.Credits.DeveloperLabel + " " + GameConstants.Credits.DeveloperName, template, "개발 줄");

        // 음악 줄: 곡 목록(곡 선택 화면) 순서의 곡 + 테마곡. 팝업과 같은 순서 (12/1 결정)
        string musicLine = null;
        foreach (string line in template.Split('\n'))
            if (line.StartsWith(GameConstants.Credits.MusicHeading + ": ")) musicLine = line;
        Assert.IsNotNull(musicLine, "음악 줄");
        List<string> readmeNames = new List<string>(musicLine.Substring(GameConstants.Credits.MusicHeading.Length + 2).Split(new[] { GameConstants.Credits.TextSeparator }, System.StringSplitOptions.None));
        List<string> expected = CreditsRules.BuildMusicNames(SongTitles());
        CollectionAssert.AreEqual(expected, readmeNames, "README 음악 줄 = 곡 목록 순서 + 테마곡 (곡 목록 순서를 바꾸면 템플릿도 같이 고친다)");
    }

    [Test]
    public void Template_Utf8_NoReplacementCharacters()
    {
        byte[] bytes = File.ReadAllBytes(TemplatePath);
        string text = new UTF8Encoding(false, true).GetString(bytes); // 잘못된 UTF-8이면 예외
        // StringAssert는 문화권 비교라 U+FFFD를 무시 가능한 글자로 보고 늘 찾은 것으로 친다 → 서수 비교
        Assert.AreEqual(-1, text.IndexOf('�'), "깨진 글자(U+FFFD) 없음");
        StringAssert.Contains("넥슨코리아", text);
    }

    private static string TemplatePath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", TemplateRelativePath));

    private static string ReadTemplate()
    {
        Assert.IsTrue(File.Exists(TemplatePath), "README 템플릿: " + TemplatePath);
        return File.ReadAllText(TemplatePath, Encoding.UTF8);
    }

    private static List<string> SongTitles()
    {
        SongDatabase database = AssetDatabase.LoadAssetAtPath<SongDatabase>(SongDatabasePath);
        Assert.IsNotNull(database, "곡 목록 " + SongDatabasePath);
        List<string> titles = new List<string>();
        foreach (SongData song in database.Songs) titles.Add(song.Title);
        Assert.IsNotEmpty(titles);
        return titles;
    }
}
