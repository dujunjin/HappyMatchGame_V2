using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class PointerGestureStateTests
{
    [Test]
    public void Press_DoesNotImmediatelyStartDrag()
    {
        object gesture = CreateGesture();

        Invoke(gesture, "Press", new Vector2(100f, 100f));

        Assert.IsTrue(ReadBool(gesture, "IsPressed"));
        Assert.IsFalse(ReadBool(gesture, "IsDragging"));
    }

    [Test]
    public void ReleaseInsideThreshold_ReportsTap()
    {
        object gesture = CreateGesture();
        Invoke(gesture, "Press", Vector2.zero);

        bool startedDrag = InvokeBool(gesture, "TryStartDrag", new Vector2(8f, 0f), 18f);
        Assert.IsFalse(startedDrag);
        Assert.IsFalse(ReadBool(gesture, "IsDragging"));

        bool reportedTap = InvokeBool(gesture, "Release");
        Assert.IsTrue(reportedTap);
    }

    [Test]
    public void CrossingThreshold_StartsOnlyOneDragAndSuppressesTap()
    {
        object gesture = CreateGesture();
        Invoke(gesture, "Press", Vector2.zero);

        bool firstCrossing = InvokeBool(gesture, "TryStartDrag", new Vector2(18f, 0f), 18f);
        bool secondCrossing = InvokeBool(gesture, "TryStartDrag", new Vector2(24f, 0f), 18f);

        Assert.IsTrue(firstCrossing);
        Assert.IsFalse(secondCrossing);
        Assert.IsTrue(ReadBool(gesture, "IsDragging"));
        Assert.IsFalse(InvokeBool(gesture, "Release"));
        Assert.IsFalse(ReadBool(gesture, "IsPressed"));
        Assert.IsFalse(ReadBool(gesture, "IsDragging"));

        Invoke(gesture, "Press", new Vector2(30f, 30f));
        Assert.IsTrue(ReadBool(gesture, "IsPressed"));
        Assert.IsTrue(InvokeBool(gesture, "Release"));
    }

    [Test]
    public void Release_ResetsGestureForNextPress()
    {
        object gesture = CreateGesture();
        Invoke(gesture, "Press", Vector2.zero);

        Assert.IsTrue(InvokeBool(gesture, "Release"));
        Assert.IsFalse(ReadBool(gesture, "IsPressed"));
        Assert.IsFalse(ReadBool(gesture, "IsDragging"));

        Invoke(gesture, "Press", new Vector2(40f, 40f));
        Assert.IsTrue(ReadBool(gesture, "IsPressed"));
        Assert.IsTrue(InvokeBool(gesture, "Release"));
    }

    private static object CreateGesture()
    {
        Type gestureType = typeof(BoardInput).Assembly.GetType("PointerGestureState");
        Assert.IsNotNull(gestureType, "PointerGestureState must exist");
        return Activator.CreateInstance(gestureType);
    }

    private static object Invoke(object target, string methodName, params object[] arguments)
    {
        MethodInfo method = target.GetType().GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.Public);
        Assert.IsNotNull(method, $"PointerGestureState must expose public method {methodName}");
        return method.Invoke(target, arguments);
    }

    private static bool InvokeBool(object target, string methodName, params object[] arguments)
    {
        object result = Invoke(target, methodName, arguments);
        Assert.IsInstanceOf<bool>(result, $"{methodName} must return bool");
        return (bool)result;
    }

    private static bool ReadBool(object target, string propertyName)
    {
        PropertyInfo property = target.GetType().GetProperty(
            propertyName,
            BindingFlags.Instance | BindingFlags.Public);
        Assert.IsNotNull(property, $"PointerGestureState must expose public property {propertyName}");

        object value = property.GetValue(target);
        Assert.IsInstanceOf<bool>(value, $"{propertyName} must be bool");
        return (bool)value;
    }
}
