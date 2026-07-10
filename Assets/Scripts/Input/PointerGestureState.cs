using UnityEngine;

public sealed class PointerGestureState
{
    public bool IsPressed { get; private set; }
    public bool IsDragging { get; private set; }

    private Vector2 _pressPosition;

    public void Press(Vector2 position)
    {
        _pressPosition = position;
        IsPressed = true;
        IsDragging = false;
    }

    public bool TryStartDrag(Vector2 position, float threshold)
    {
        if (!IsPressed || IsDragging)
        {
            return false;
        }

        float clampedThreshold = Mathf.Max(0f, threshold);
        if ((position - _pressPosition).sqrMagnitude < clampedThreshold * clampedThreshold)
        {
            return false;
        }

        IsDragging = true;
        return true;
    }

    public bool Release()
    {
        bool isTap = IsPressed && !IsDragging;
        Cancel();
        return isTap;
    }

    public void Cancel()
    {
        IsPressed = false;
        IsDragging = false;
        _pressPosition = Vector2.zero;
    }
}
