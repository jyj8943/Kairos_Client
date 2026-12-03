using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// 실제 사용자 저장 데이터(persistentDataPath/PlayerData.json · .bak)를 테스트 앞뒤로 지킨다.
/// - 테스트(또는 클래스)에 [PlayerDataGuard]를 붙이면 SetUp(EnterPlayMode) 전에 두 파일을 그대로 떠 두고,
///   TearDown(ExitPlayMode) 뒤에 떠 둔 내용으로 되돌린다 (없던 파일은 지운다).
/// - 플레이 모드가 끝난 뒤에 되돌리므로 테스트 안에서 PlayerDataManager가 마지막 배속 · 마지막 선택 · 기록 · 설정을 몇 번 저장해도 남지 않는다.
///   TearDown이 플레이 모드를 끝내지 않았으면 여기서 끝낸 뒤 되돌린다 (살아 있는 매니저가 다시 덮어쓰지 않게).
/// - 다음 테스트는 EnterPlayMode 때 되돌린 파일을 새로 읽는다.
/// - PlayMode 테스트는 모두 클래스에 붙인다 (CLAUDE.md 테스트 규칙: PlayerData를 바꾸는 테스트는 공용 도우미로 되돌린다).
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class PlayerDataGuardAttribute : NUnitAttribute, IOuterUnityTestAction
{
    public IEnumerator BeforeTest(ITest test)
    {
        PlayerDataSnapshot.Take(test.FullName);
        yield break;
    }

    public IEnumerator AfterTest(ITest test)
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
        PlayerDataSnapshot.Restore(test.FullName);
    }
}

/// <summary>
/// PlayerData.json · .bak 스냅샷과 되돌리기 (PlayerDataGuardAttribute가 쓴다. 다른 곳에서 직접 불러도 된다).
/// </summary>
public static class PlayerDataSnapshot
{
    /// <summary>본 파일 경로 (PlayerDataManager와 같은 규칙: persistentDataPath/PlayerData.json)</summary>
    public static string MainPath => Path.Combine(Application.persistentDataPath, GameConstants.PlayerData.FileName);

    /// <summary>백업 파일 경로 (본 파일 + .bak)</summary>
    public static string BackupPath => MainPath + GameConstants.PlayerData.BackupSuffix;

    private static byte[] savedMain;
    private static byte[] savedBackup;
    private static bool hasSnapshot;
    private static string owner;

    /// <summary>지금 두 파일 내용을 떠 둔다 (없으면 null로 기억)</summary>
    public static void Take(string testName)
    {
        savedMain = File.Exists(MainPath) ? File.ReadAllBytes(MainPath) : null;
        savedBackup = File.Exists(BackupPath) ? File.ReadAllBytes(BackupPath) : null;
        hasSnapshot = true;
        owner = testName;
    }

    /// <summary>떠 둔 내용으로 두 파일을 되돌린다. 바뀐 것이 있었으면 로그를 남긴다</summary>
    public static void Restore(string testName)
    {
        if (!hasSnapshot) return;
        hasSnapshot = false;
        bool changed = RestoreFile(MainPath, savedMain) | RestoreFile(BackupPath, savedBackup);
        if (changed) Debug.Log($"[PlayerDataGuard] {owner ?? testName}: 테스트가 바꾼 PlayerData.json을 테스트 전 내용으로 되돌림");
        savedMain = null;
        savedBackup = null;
        owner = null;
    }

    /// <summary>한 파일을 되돌린다. 내용이 달랐으면 true</summary>
    private static bool RestoreFile(string path, byte[] saved)
    {
        bool exists = File.Exists(path);
        if (saved == null)
        {
            if (!exists) return false;
            File.Delete(path);
            return true;
        }
        if (exists && SameBytes(File.ReadAllBytes(path), saved)) return false;
        File.WriteAllBytes(path, saved);
        return true;
    }

    private static bool SameBytes(byte[] a, byte[] b)
    {
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++)
            if (a[i] != b[i]) return false;
        return true;
    }
}
