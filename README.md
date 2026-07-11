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
