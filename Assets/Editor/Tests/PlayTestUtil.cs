using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

/// <summary>
/// PlayMode 테스트 공용 도우미 한 곳 (TestCharts · TestSpeed와 같은 자리).
/// - 씬: WaitManagers(전역 매니저 준비) → LoadAndWait(씬 불러와 OnEnter까지) / WaitScene
/// - 대기: WaitRealtime(실제 초), WaitUntil(조건, 곡 시간 마감)
/// - 입력: PrepareInput(백그라운드에서도 키 입력), Press · ReleaseAll · Tap · Hold(가상 키보드 상태), Move · Submit(EventSystem 이동 · 확인)
/// - 리플렉션: Get(private 필드 읽기), Set(private 필드 쓰기), Call(private 메서드 부르기)
/// 실패 메시지에는 넘겨받은 단계 이름(step)을 앞에 붙인다.
/// </summary>
public static class PlayTestUtil
{
    /// <summary>private · public 인스턴스 멤버</summary>
    public const BindingFlags Instance = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

    // ───── 씬 ─────

    /// <summary>Bootstrapper가 전역 매니저를 다 만들고 씬 로딩이 끝날 때까지 기다린다</summary>
    public static IEnumerator WaitManagers()
    {
        float deadline = TestSpeed.Deadline(20f);
        while (!GameManager.IsInitialized || GameManager.Scene.IsLoading)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "전역 매니저 · 씬 로딩 대기 시간 초과");
            yield return null;
        }
    }

    /// <summary>
    /// 씬을 불러와 로딩이 끝나고 그 씬의 SceneBase가 OnEnter까지 마칠 때까지 기다린다 (그 뒤 두 프레임 더).
    /// </summary>
    /// <param name="sceneName">GameConstants.Scenes의 씬 이름</param>
    /// <param name="data">씬 간 데이터 (없으면 null)</param>
    public static IEnumerator LoadAndWait(string sceneName, object data = null)
    {
        yield return WaitManagers();
        Assert.IsTrue(GameManager.Scene.Load(sceneName, data), $"{sceneName} 불러오기 시작");
        yield return WaitScene(sceneName);
    }

    /// <summary>씬 로딩이 끝나고 sceneName이 활성 씬이 되어 OnEnter까지 마칠 때까지 기다린다 (그 뒤 두 프레임 더)</summary>
    public static IEnumerator WaitScene(string sceneName)
    {
        float deadline = TestSpeed.Deadline(20f);
        while (GameManager.Scene.IsLoading || SceneManager.GetActiveScene().name != sceneName
               || GameManager.Scene.Current == null || !GameManager.Scene.Current.IsEntered)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, $"{sceneName} 대기 시간 초과");
            yield return null;
        }
        yield return null;
        yield return null;
    }

    // ───── 대기 ─────

    /// <summary>실제 시간으로 seconds초 기다린다 (재생 배율과 상관없음)</summary>
    public static IEnumerator WaitRealtime(float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < end) yield return null;
    }

    /// <summary>조건이 참이 될 때까지 기다린다. 마감은 곡 시간 songSeconds초 (TestSpeed.Deadline)</summary>
    /// <param name="what">실패 메시지 (단계 이름을 넣는다)</param>
    public static IEnumerator WaitUntil(Func<bool> condition, float songSeconds, string what)
    {
        float deadline = TestSpeed.Deadline(songSeconds);
        while (!condition())
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, $"{what} 대기 시간 초과");
            yield return null;
        }
    }

    // ───── 입력 ─────

    /// <summary>창이 뒤에 있어도 가상 키 입력이 게임에 들어가게 한다 (Application.runInBackground, InputSystem 백그라운드 설정)</summary>
    public static void PrepareInput()
    {
        Application.runInBackground = true;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
    }

    /// <summary>지금 키보드 장치 (없으면 실패)</summary>
    public static Keyboard Board
    {
        get
        {
            Keyboard keyboard = Keyboard.current;
            Assert.IsNotNull(keyboard, "키보드 장치가 없습니다");
            return keyboard;
        }
    }

    /// <summary>keys를 누른 상태로 바꾼다 (나머지 키는 뗌)</summary>
    public static void Press(params Key[] keys)
    {
        InputSystem.QueueStateEvent(Board, new KeyboardState(keys));
        InputSystem.Update();
    }

    /// <summary>모든 키를 뗀다</summary>
    public static void ReleaseAll()
    {
        if (Keyboard.current == null) return;
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        InputSystem.Update();
    }

    /// <summary>keys를 한 프레임 눌렀다 뗀다</summary>
    public static IEnumerator Tap(params Key[] keys)
    {
        Press(keys);
        yield return null;
        ReleaseAll();
        yield return null;
    }

    /// <summary>key를 실제 seconds초 누르고 뗀다</summary>
    public static IEnumerator Hold(Key key, float seconds)
    {
        Press(key);
        yield return WaitRealtime(seconds);
        ReleaseAll();
        yield return null;
    }

    /// <summary>지금 선택된 오브젝트에 방향 이동(Navigate)을 보낸다</summary>
    public static void Move(EventSystem es, MoveDirection dir)
    {
        ExecuteEvents.Execute(es.currentSelectedGameObject, new AxisEventData(es) { moveDir = dir }, ExecuteEvents.moveHandler);
    }

    /// <summary>지금 선택된 오브젝트에 확인(Submit)을 보낸다</summary>
    public static void Submit(EventSystem es)
    {
        ExecuteEvents.Execute(es.currentSelectedGameObject, new BaseEventData(es), ExecuteEvents.submitHandler);
    }

    // ───── 리플렉션 ─────

    /// <summary>private 필드 값을 읽는다 (없으면 실패)</summary>
    public static T Get<T>(object target, string field)
    {
        FieldInfo info = FindField(target.GetType(), field);
        Assert.IsNotNull(info, $"{target.GetType().Name}.{field} 필드 없음");
        return (T)info.GetValue(target);
    }

    /// <summary>private 필드 값을 쓴다 (없으면 실패)</summary>
    public static void Set(object target, string field, object value)
    {
        FieldInfo info = FindField(target.GetType(), field);
        Assert.IsNotNull(info, $"{target.GetType().Name}.{field} 필드 없음");
        info.SetValue(target, value);
    }

    /// <summary>private 메서드를 부른다 (없으면 실패). 반환값을 돌려준다</summary>
    public static object Call(object target, string method, params object[] args)
    {
        MethodInfo info = null;
        for (Type t = target.GetType(); t != null && info == null; t = t.BaseType)
            info = t.GetMethod(method, Instance | BindingFlags.DeclaredOnly);
        Assert.IsNotNull(info, $"{target.GetType().Name}.{method} 메서드 없음");
        return info.Invoke(target, args);
    }

    /// <summary>부모 클래스까지 올라가며 필드를 찾는다</summary>
    private static FieldInfo FindField(Type type, string field)
    {
        for (Type t = type; t != null; t = t.BaseType)
        {
            FieldInfo info = t.GetField(field, Instance | BindingFlags.DeclaredOnly);
            if (info != null) return info;
        }
        return null;
    }
}
