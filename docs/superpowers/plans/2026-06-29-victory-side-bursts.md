# Victory Side Bursts Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Emit victory fireworks and ribbons from symmetric left and right suitcase-side origins instead of the suitcase center.

**Architecture:** Add one deterministic side-origin calculation to `VictoryChestMotion`, then route only the fireworks and ribbon coroutines through those origins. Keep treasure, light and impact effects on the existing center origin.

**Tech Stack:** Unity 2022.3.62f3c1, C# 9, Unity Test Framework 1.1.33.

---

### Task 1: Define and verify the side origins

**Files:**
- Modify: `Assets/Tests/EditMode/VictoryChestMotionTests.cs`
- Modify: `Assets/Scripts/Presentation/VictoryChestMotion.cs`

- [ ] **Step 1: Add the failing symmetry test**

```csharp
[Test]
public void CelebrationOrigins_AreSymmetricOnSuitcaseSides()
{
    Vector3 center = new Vector3(2f, -0.35f, 0f);
    VictoryChestMotion.CelebrationOrigins origins = VictoryChestMotion.GetCelebrationOrigins(center);
    Assert.AreEqual(center.x - 1.35f, origins.left.x, 0.0001f);
    Assert.AreEqual(center.x + 1.35f, origins.right.x, 0.0001f);
    Assert.AreEqual(center.y + 0.10f, origins.left.y, 0.0001f);
    Assert.AreEqual(origins.left.y, origins.right.y, 0.0001f);
}
```

- [ ] **Step 2: Run the focused test and verify RED**

Run the Unity EditMode suite filtered to `VictoryChestMotionTests`; expected compilation failure is that `CelebrationOrigins` and `GetCelebrationOrigins` do not exist.

- [ ] **Step 3: Add the minimal pure model**

```csharp
public const float SideBurstHorizontalOffset = 1.35f;
public const float SideBurstVerticalOffset = 0.10f;

public readonly struct CelebrationOrigins
{
    public readonly Vector3 left;
    public readonly Vector3 right;
    public CelebrationOrigins(Vector3 left, Vector3 right) { this.left = left; this.right = right; }
}

public static CelebrationOrigins GetCelebrationOrigins(Vector3 center) =>
    new CelebrationOrigins(
        center + new Vector3(-SideBurstHorizontalOffset, SideBurstVerticalOffset, 0f),
        center + new Vector3(SideBurstHorizontalOffset, SideBurstVerticalOffset, 0f));
```

- [ ] **Step 4: Run the focused test and verify GREEN**

Expected: all `VictoryChestMotionTests` pass.

### Task 2: Route fireworks and ribbons through both sides

**Files:**
- Modify: `Assets/Scripts/UI/WinSequence.cs`

- [ ] **Step 1: Compute origins after the central lift animation**

```csharp
VictoryChestMotion.CelebrationOrigins sideOrigins =
    VictoryChestMotion.GetCelebrationOrigins(chest.transform.position);
StartCoroutine(FireworksBloom(sideOrigins, 4));
StartCoroutine(RibbonsSpiral(sideOrigins, 8));
```

- [ ] **Step 2: Alternate each effect between left and right**

Use `i % 2 == 0 ? origins.left : origins.right` in both emitters. Pass `-1f` for the left outward direction and `1f` for the right; bias the fireworks apex and ribbon horizontal velocity with that sign.

- [ ] **Step 3: Run all EditMode tests**

Expected: all tests pass, 0 failed.

- [ ] **Step 4: Build and run the macOS acceptance Player**

Expected: build exit 0; the victory capture shows left/right launch trails without moving the treasure surge away from center.

- [ ] **Step 5: Commit**

```bash
git add Assets/Scripts/Presentation/VictoryChestMotion.cs Assets/Tests/EditMode/VictoryChestMotionTests.cs Assets/Scripts/UI/WinSequence.cs docs/superpowers
git commit -m "feat: launch victory bursts from suitcase sides"
```
