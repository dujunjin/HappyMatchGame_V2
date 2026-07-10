# Happy Match Portfolio-Ready Release Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Fix click-versus-drag input arbitration, present the project as a portfolio piece, deliver the clean demo video to the desktop, and publish the verified result to HappyMatchGame_V2.

**Architecture:** A pure `PointerGestureState` owns press, drag-threshold, release, and reset semantics without depending on Unity's static input API. `BoardInput` remains the adapter from screen coordinates to board actions. Documentation, video delivery, verification, and Git publication stay separate from gameplay behavior.

**Tech Stack:** Unity 2022.3.62f3c1, C# 9-compatible Unity scripts, NUnit/EditMode Test Framework 1.1.33, Markdown, ffprobe, Git/GitHub SSH.

---

### Task 1: Define pointer gesture behavior with failing tests

**Files:**
- Create: `Assets/Tests/EditMode/PointerGestureStateTests.cs`
- Generated: `Assets/Tests/EditMode/PointerGestureStateTests.cs.meta`

- [ ] **Step 1: Add reflection-based tests that fail with assertions while the production type is absent**

```csharp
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class PointerGestureStateTests
{
    private static object CreateGesture()
    {
        Type type = typeof(BoardInput).Assembly.GetType("PointerGestureState");
        Assert.IsNotNull(type, "PointerGestureState must exist in the gameplay assembly.");
        return Activator.CreateInstance(type);
    }

    private static object Call(object target, string name, params object[] args)
    {
        MethodInfo method = target.GetType().GetMethod(name, BindingFlags.Public | BindingFlags.Instance);
        Assert.IsNotNull(method, $"Expected public method {name}.");
        return method.Invoke(target, args);
    }

    private static bool ReadBool(object target, string name)
    {
        PropertyInfo property = target.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
        Assert.IsNotNull(property, $"Expected public property {name}.");
        return (bool)property.GetValue(target);
    }

    [Test]
    public void Press_DoesNotImmediatelyStartDrag()
    {
        object gesture = CreateGesture();
        Call(gesture, "Press", new Vector2(100f, 100f));
        Assert.IsTrue(ReadBool(gesture, "IsPressed"));
        Assert.IsFalse(ReadBool(gesture, "IsDragging"));
    }

    [Test]
    public void ReleaseInsideThreshold_ReportsTap()
    {
        object gesture = CreateGesture();
        Call(gesture, "Press", Vector2.zero);
        Assert.IsFalse((bool)Call(gesture, "TryStartDrag", new Vector2(8f, 0f), 18f));
        Assert.IsTrue((bool)Call(gesture, "Release"));
    }

    [Test]
    public void CrossingThreshold_StartsOnlyOneDragAndSuppressesTap()
    {
        object gesture = CreateGesture();
        Call(gesture, "Press", Vector2.zero);
        Assert.IsTrue((bool)Call(gesture, "TryStartDrag", new Vector2(18f, 0f), 18f));
        Assert.IsFalse((bool)Call(gesture, "TryStartDrag", new Vector2(30f, 0f), 18f));
        Assert.IsTrue(ReadBool(gesture, "IsDragging"));
        Assert.IsFalse((bool)Call(gesture, "Release"));
    }

    [Test]
    public void Release_ResetsGestureForNextPress()
    {
        object gesture = CreateGesture();
        Call(gesture, "Press", Vector2.zero);
        Call(gesture, "Release");
        Assert.IsFalse(ReadBool(gesture, "IsPressed"));
        Assert.IsFalse(ReadBool(gesture, "IsDragging"));

        Call(gesture, "Press", new Vector2(4f, 4f));
        Assert.IsTrue(ReadBool(gesture, "IsPressed"));
        Assert.IsTrue((bool)Call(gesture, "Release"));
    }
}
```

- [ ] **Step 2: Run the focused fixture and verify RED**

Run:

```bash
mkdir -p tmp
/Applications/Unity/Hub/Editor/2022.3.62f3c1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -projectPath "$PWD" \
  -runTests -testPlatform EditMode \
  -testFilter PointerGestureStateTests \
  -testResults "$PWD/tmp/portfolio-red.xml" \
  -logFile "$PWD/tmp/portfolio-red.log"
```

Expected: 4 failed assertions containing `PointerGestureState must exist`, with no C# compilation error.

- [ ] **Step 3: Commit the executable failing specification**

```bash
git add Assets/Tests/EditMode/PointerGestureStateTests.cs Assets/Tests/EditMode/PointerGestureStateTests.cs.meta
git commit -m "test: define pointer gesture arbitration"
```

### Task 2: Implement the pure gesture state

**Files:**
- Create: `Assets/Scripts/Input/PointerGestureState.cs`
- Generated: `Assets/Scripts/Input/PointerGestureState.cs.meta`
- Test: `Assets/Tests/EditMode/PointerGestureStateTests.cs`

- [ ] **Step 1: Implement the minimum state machine**

```csharp
using UnityEngine;

public sealed class PointerGestureState
{
    public bool IsPressed { get; private set; }
    public bool IsDragging { get; private set; }

    private Vector2 _pressPosition;

    public void Press(Vector2 screenPosition)
    {
        _pressPosition = screenPosition;
        IsPressed = true;
        IsDragging = false;
    }

    public bool TryStartDrag(Vector2 screenPosition, float thresholdPixels)
    {
        if (!IsPressed || IsDragging) return false;
        float threshold = Mathf.Max(0f, thresholdPixels);
        if ((screenPosition - _pressPosition).sqrMagnitude < threshold * threshold)
            return false;

        IsDragging = true;
        return true;
    }

    public bool Release()
    {
        bool wasTap = IsPressed && !IsDragging;
        Cancel();
        return wasTap;
    }

    public void Cancel()
    {
        IsPressed = false;
        IsDragging = false;
        _pressPosition = Vector2.zero;
    }
}
```

- [ ] **Step 2: Run the focused fixture and verify GREEN**

Run the Task 1 focused Unity command.

Expected: 4 passed, 0 failed.

- [ ] **Step 3: Commit the pure state implementation**

```bash
git add Assets/Scripts/Input/PointerGestureState.cs Assets/Scripts/Input/PointerGestureState.cs.meta
git commit -m "feat: add pointer gesture state"
```

### Task 3: Route BoardInput through press-drag-release arbitration

**Files:**
- Modify: `Assets/Scripts/Input/BoardInput.cs`
- Test: `Assets/Tests/EditMode/PointerGestureStateTests.cs`

- [ ] **Step 1: Replace same-frame click/drag handling with gesture lifecycle methods**

Add the fields below, replace `Update()`, change `HandleClick()` to accept a resolved cell, and replace the old drag fields/method with these exact lifecycle methods:

```csharp
[SerializeField, Min(0f)] private float dragThresholdPixels = 18f;

private readonly PointerGestureState _pointerGesture = new PointerGestureState();
private (int row, int col)? _pointerDownCell;

private void Update()
{
    if (_gameManager == null || _swapHandler == null || _gameManager.Flow == null) return;
    if (!_gameManager.Flow.CanAcceptInput)
    {
        CancelPointer();
        return;
    }

    if (Input.GetMouseButtonDown(0)) BeginPointer();
    if (Input.GetMouseButton(0)) UpdatePointerDrag();
    if (Input.GetMouseButtonUp(0)) EndPointer();
}

private void BeginPointer()
{
    _pointerGesture.Press(Input.mousePosition);
    _pointerDownCell = CellAtScreenPosition(Input.mousePosition);
}

private void UpdatePointerDrag()
{
    if (!_pointerGesture.IsPressed) return;

    _pointerGesture.TryStartDrag(Input.mousePosition, dragThresholdPixels);
    if (!_pointerGesture.IsDragging || !_pointerDownCell.HasValue) return;

    var target = CellAtScreenPosition(Input.mousePosition);
    if (!target.HasValue) return;

    var source = _pointerDownCell.Value;
    if (!IsAdjacent(source.row, source.col, target.Value.row, target.Value.col)) return;

    CellData sourceCell = _board.Cells[source.row, source.col];
    CellData targetCell = _board.Cells[target.Value.row, target.Value.col];
    if (sourceCell.IsEmpty || sourceCell.elementType == ElementType.Suitcase) return;
    if (targetCell.IsEmpty || targetCell.elementType == ElementType.Suitcase) return;

    if (_selectedCell.HasValue)
    {
        HighlightCell(_selectedCell.Value.row, _selectedCell.Value.col, false);
        _selectedCell = null;
    }

    CancelPointer();

    if (_gameManager.comboHandler != null &&
        _gameManager.comboHandler.IsCombo(source.row, source.col, target.Value.row, target.Value.col))
    {
        StartCoroutine(ExecuteCombo(source.row, source.col, target.Value.row, target.Value.col));
    }
    else
    {
        StartCoroutine(ExecuteSwap(source.row, source.col, target.Value.row, target.Value.col));
    }
}

private void EndPointer()
{
    bool wasTap = _pointerGesture.Release();
    var cell = _pointerDownCell;
    _pointerDownCell = null;

    if (!wasTap) return;
    if (cell.HasValue) HandleClick(cell.Value);
    else Deselect();
}

private void CancelPointer()
{
    _pointerGesture.Cancel();
    _pointerDownCell = null;
}

private (int row, int col)? CellAtScreenPosition(Vector3 screenPosition)
{
    Camera camera = Camera.main;
    if (camera == null) return null;

    Vector3 worldPos = camera.ScreenToWorldPoint(screenPosition);
    worldPos.z = 0f;
    var cell = _board.WorldToGrid(worldPos);
    if (!Helper.IsInBounds(cell.row, cell.col, _board.Rows, _board.Cols))
        return null;
    return cell;
}

private void HandleClick((int row, int col) cell)
{
    if (_board.Cells[cell.row, cell.col].IsEmpty) return;
    if (_board.Cells[cell.row, cell.col].elementType == ElementType.Suitcase)
    {
        Deselect();
        return;
    }
    if (_board.Cells[cell.row, cell.col].HasSpecial) return;

    if (_selectedCell == null)
    {
        _selectedCell = cell;
        _gameManager.SetState(GameState.Selecting);
        _gameManager.Audio?.Play(AudioCatalog.Event.UiClick);
        HighlightCell(cell.row, cell.col, true);
        return;
    }

    var previous = _selectedCell.Value;
    if (previous.row == cell.row && previous.col == cell.col)
    {
        Deselect();
        return;
    }

    HighlightCell(previous.row, previous.col, false);
    if (IsAdjacent(previous.row, previous.col, cell.row, cell.col))
    {
        _selectedCell = null;
        StartCoroutine(ExecuteSwap(previous.row, previous.col, cell.row, cell.col));
        return;
    }

    _selectedCell = cell;
    HighlightCell(cell.row, cell.col, true);
}
```

Remove `_isDragging`, `_dragSource`, the zero-argument `HandleClick()`, and the old `HandleDrag()` method. Keep `Deselect()`, adjacency checks, highlighting, and the existing swap/combo coroutines unchanged.

- [ ] **Step 2: Run focused and complete EditMode suites**

Run the focused command, then:

```bash
mkdir -p tmp
/Applications/Unity/Hub/Editor/2022.3.62f3c1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -projectPath "$PWD" \
  -runTests -testPlatform EditMode \
  -testResults "$PWD/tmp/portfolio-editmode.xml" \
  -logFile "$PWD/tmp/portfolio-editmode.log"
```

Expected: 61 passed, 0 failed, no `error CS`.

- [ ] **Step 3: Commit the adapter refactor**

```bash
git add Assets/Scripts/Input/BoardInput.cs
git commit -m "fix: separate tap and drag input"
```

### Task 4: Turn README into a portfolio landing page and protect raw video

**Files:**
- Modify: `README.md`
- Modify: `.gitignore`

- [ ] **Step 1: Add the root-only raw MOV ignore rule**

```gitignore
# Local screen recordings (portfolio MP4 is tracked under Artifacts)
/*.mov
```

- [ ] **Step 2: Rewrite README with verified portfolio content**

````markdown
# Happy Match Game

> 使用 Unity 2D 完成的竖屏 Match-3 作品集项目：围绕“清除 33 个行李箱”构建交换、连锁、特殊道具、目标反馈与完整胜利演出。

![Happy Match 胜利演出](Artifacts/AssetAcceptance/victory.png)

[▶ 查看 14.9 秒游戏演示（MP4，含音频）](Artifacts/AssetAcceptance/HappyMatchGame-指定资源版-Demo.mp4)

## 作品简介

Happy Match 是一个 9×8 单关卡三消 Demo。玩家需要在 25 步内清除 33 个行李箱；有效交换会触发匹配、重力补充和自动连锁，无效交换会回弹且不扣步。项目包含火箭、3×3 炸弹和自动追踪螺旋桨，并通过目标飞行、计数弹跳、粒子、镜头和程序化音效强化操作反馈。

## 我的工作

- 设计并实现棋盘数据、匹配检测、交换验证、重力补充和连锁结算。
- 实现目标计数、步数限制、胜负屏障、重试与重播闭环。
- 实现三类特殊道具及组合逻辑，并接入输入锁和表现协程。
- 搭建冬夜竖屏场景、雨雪/VFX、程序化音频、目标飞行动画和 `Great!` 胜利演出。
- 建立 Unity EditMode 自动测试、macOS 批处理构建和自动演示验收流程。

## 核心亮点

- **完整三消闭环**：相邻交换、无效回退、横竖匹配、消除、下落、补充和自动连锁。
- **目标型关卡**：行李箱只会被相邻匹配或特殊效果命中，逻辑计数与顶部显示动画分离。
- **特殊道具**：火箭清行/列、炸弹范围爆破、螺旋桨自动追踪，以及三类特殊组合。
- **输入兼容**：支持连续点击两个相邻棋子，也支持超过阈值后的拖拽交换；点击与拖拽由独立手势状态协调。
- **表现与反馈**：目标弧线飞行、计数弹跳、粒子、屏幕反馈、胜利退场和行李箱双侧烟花。
- **工程化验收**：61 项 EditMode 测试、可重复的 macOS 构建入口和自动演示截图/视频。

## 技术架构

```text
Bootstrap
  → GameManager（运行时装配）
    → BoardInput / BoardController
      → SwapHandler / MatchDetector / CascadeManager
        → GravitySystem / SpecialFactory
          → TargetPresentation / GameFlowController
            → ResultDialog / WinSequence
```

核心逻辑按输入、棋盘、匹配/级联、目标和结算拆分；`GameFlowController` 统一管理状态、步数和胜负优先级，避免动画尚未结束时提前结算。

## 工程环境

- Unity：2022.3.62f3c1
- 主场景：`Assets/Scenes/SampleScene.unity`
- 设计分辨率：820×1022 竖屏
- 已验证平台：macOS Standalone Player（Apple Silicon / Metal）

### 在 Unity Editor 中运行

1. 使用 Unity Hub 以 Unity 2022.3.62f3c1 打开工程。
2. 打开 `Assets/Scenes/SampleScene.unity`。
3. 点击 Play。

### 构建 macOS Player

```bash
/Applications/Unity/Hub/Editor/2022.3.62f3c1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -projectPath "$PWD" \
  -executeMethod HappyMatchAcceptanceBuild.BuildMac \
  -happyMatchBuildPath "$PWD/Build/HappyMatchGame.app" \
  -quit -logFile "$PWD/Build/build.log"
```

## 质量验证

- EditMode：61/61 通过，0 failed。
- macOS Player：批处理构建退出码 0，生成窗口化 Metal `.app`。
- 自动演示：覆盖开局、三种特殊道具、目标飞行、目标归零和胜利演出。
- 运行日志：未发现 C# 编译错误、未处理异常或资源缺失。

验收证据位于 `Artifacts/AssetAcceptance/`，详细结果见 `Document/ACCEPTANCE_REPORT_2026-06-29.md`。

## 资源与边界

- 核心棋子、行李箱、特殊道具、目标栏与字体来自项目指定资源，映射和来源见 `Document/ASSET_LICENSES.md`。
- 指定素材未提供完整背景和音效，因此当前使用原创冬夜背景与运行时程序化音效。
- 本项目本轮仅验证 macOS Player；鼠标和触摸共用输入路径，但未声称完成 iOS/Android 真机验证。
- 公开展示或二次分发前，应再次确认第三方素材的商业授权范围。
````

- [ ] **Step 3: Check Markdown links and repository cleanliness**

```bash
test -f Artifacts/AssetAcceptance/HappyMatchGame-指定资源版-Demo.mp4
test -f Artifacts/AssetAcceptance/victory.png
git check-ignore -v 录屏2026-06-29\ 13.37.34.mov
git diff --check
```

Expected: both assets exist, the raw recording is ignored, and `git diff --check` prints nothing.

- [ ] **Step 4: Commit the portfolio presentation**

```bash
git add README.md .gitignore
git commit -m "docs: present Happy Match portfolio"
```

### Task 5: Build, inspect, and deliver the demo video

**Files:**
- Generated and ignored: `Build/HappyMatchGame.app`
- Generated and ignored: `Build/build.log`
- External delivery: `~/Desktop/HappyMatchGame_Portfolio_Demo.mp4`

- [ ] **Step 1: Run a fresh macOS build**

```bash
mkdir -p Build
/Applications/Unity/Hub/Editor/2022.3.62f3c1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -projectPath "$PWD" \
  -executeMethod HappyMatchAcceptanceBuild.BuildMac \
  -happyMatchBuildPath "$PWD/Build/HappyMatchGame.app" \
  -quit -logFile "$PWD/Build/build.log"
```

Expected: exit 0, app bundle exists, and build log contains `[HappyMatchAcceptanceBuild] built`.

- [ ] **Step 2: Copy the clean tracked demo to the desktop without touching the raw MOV**

```bash
cp Artifacts/AssetAcceptance/HappyMatchGame-指定资源版-Demo.mp4 \
  "$HOME/Desktop/HappyMatchGame_Portfolio_Demo.mp4"
```

- [ ] **Step 3: Verify the delivered media**

```bash
ffprobe -v error \
  -show_entries format=duration,size:stream=index,codec_name,width,height,r_frame_rate \
  -of default=noprint_wrappers=1 \
  "$HOME/Desktop/HappyMatchGame_Portfolio_Demo.mp4"
shasum -a 256 Artifacts/AssetAcceptance/HappyMatchGame-指定资源版-Demo.mp4 \
  "$HOME/Desktop/HappyMatchGame_Portfolio_Demo.mp4"
```

Expected: H.264 820×1022 at 60 FPS, AAC audio, about 14.92 seconds, and identical SHA-256 hashes.

### Task 6: Final review, integration, and safe publication

**Files:**
- Review all files changed since `6b58c80f`

- [ ] **Step 1: Run final verification from a clean intended diff**

Run the complete EditMode suite, confirm 61/61, confirm the macOS app bundle and build success marker, run `git diff --check`, and ensure `git status --short` contains no untracked generated artifacts intended for publication.

- [ ] **Step 2: Review the complete branch diff**

```bash
git diff --stat 6b58c80f..HEAD
git diff --check 6b58c80f..HEAD
```

Resolve every Critical or Important review finding before integration.

- [ ] **Step 3: Merge the feature branch back to local main**

```bash
git -C /Users/dujunjin/Documents/Unity_Demo/HappyMatchGame merge --ff-only codex/portfolio-ready
```

- [ ] **Step 4: Reconfirm identity, remote head, and push scope**

```bash
gh api user --jq .login
git -C /Users/dujunjin/Documents/Unity_Demo/HappyMatchGame remote get-url v2
git -C /Users/dujunjin/Documents/Unity_Demo/HappyMatchGame ls-remote v2 refs/heads/main
git -C /Users/dujunjin/Documents/Unity_Demo/HappyMatchGame push --dry-run --porcelain v2 main:main
```

Expected: account `dujunjin`, target `git@github.com:dujunjin/HappyMatchGame_V2.git`, remote head unchanged from the expected ancestry, and only `main:main` scheduled.

- [ ] **Step 5: Push explicitly and verify the remote SHA**

```bash
git -C /Users/dujunjin/Documents/Unity_Demo/HappyMatchGame push v2 main:main
git -C /Users/dujunjin/Documents/Unity_Demo/HappyMatchGame ls-remote v2 refs/heads/main
```

Expected: remote `main` equals local `main`; no force, mirror, hidden refs, or raw MOV upload.
