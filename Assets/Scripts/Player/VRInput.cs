using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

// Thin wrapper over UnityEngine.XR.InputDevices with per-frame edge detection.
// PlayerRig calls Refresh() once per frame before anything reads input.
public static class VRInput
{
    public class HandState
    {
        public bool valid;
        public Vector3 position;
        public Quaternion rotation = Quaternion.identity;
        public Vector2 stick;
        public bool trigger, prevTrigger;
        public bool grip, prevGrip;
        public bool primary, prevPrimary;     // A / X
        public bool secondary, prevSecondary; // B / Y

        public bool TriggerDown => trigger && !prevTrigger;
        public bool GripDown => grip && !prevGrip;
        public bool PrimaryDown => primary && !prevPrimary;
        public bool SecondaryDown => secondary && !prevSecondary;
    }

    public static readonly HandState Left = new HandState();
    public static readonly HandState Right = new HandState();

    public static bool HeadValid { get; private set; }
    public static Vector3 HeadPosition { get; private set; }
    public static Quaternion HeadRotation { get; private set; } = Quaternion.identity;

    public static void Refresh()
    {
        RefreshHand(XRNode.LeftHand, Left);
        RefreshHand(XRNode.RightHand, Right);

        var head = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);
        HeadValid = head.isValid
            && head.TryGetFeatureValue(CommonUsages.devicePosition, out var hp)
            && head.TryGetFeatureValue(CommonUsages.deviceRotation, out var hr);
        if (HeadValid)
        {
            head.TryGetFeatureValue(CommonUsages.devicePosition, out var pos);
            head.TryGetFeatureValue(CommonUsages.deviceRotation, out var rot);
            HeadPosition = pos;
            HeadRotation = rot;
        }
    }

    static void RefreshHand(XRNode node, HandState s)
    {
        s.prevTrigger = s.trigger;
        s.prevGrip = s.grip;
        s.prevPrimary = s.primary;
        s.prevSecondary = s.secondary;

        var dev = InputDevices.GetDeviceAtXRNode(node);
        s.valid = dev.isValid;
        if (!s.valid)
        {
            s.stick = Vector2.zero;
            s.trigger = s.grip = s.primary = s.secondary = false;
            return;
        }

        if (dev.TryGetFeatureValue(CommonUsages.devicePosition, out var p)) s.position = p;
        if (dev.TryGetFeatureValue(CommonUsages.deviceRotation, out var r)) s.rotation = r;
        dev.TryGetFeatureValue(CommonUsages.primary2DAxis, out s.stick);
        dev.TryGetFeatureValue(CommonUsages.triggerButton, out s.trigger);
        dev.TryGetFeatureValue(CommonUsages.gripButton, out s.grip);
        dev.TryGetFeatureValue(CommonUsages.primaryButton, out s.primary);
        dev.TryGetFeatureValue(CommonUsages.secondaryButton, out s.secondary);
    }
}
