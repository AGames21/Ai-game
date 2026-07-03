using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

// Player root: builds the camera + hands, handles VR and desktop locomotion.
// VR: left stick = move, right stick = snap turn, hands tracked from controllers.
// Desktop fallback: WASD + mouse look, hands parented under the camera.
public class PlayerRig : MonoBehaviour
{
    public static PlayerRig I { get; private set; }

    public bool VRMode { get; private set; }

    public Camera cam;
    public Transform cameraHolder;
    public HandController leftHand;
    public HandController rightHand;

    CharacterController controller;
    float verticalVel;
    float snapCooldown;
    float pitch;
    float vrProbeTimer = 3f;

    const float MoveSpeed = 3.4f;
    const float DesktopEyeHeight = 1.65f;

    public static PlayerRig Create(Vector3 spawnPos)
    {
        var go = new GameObject("Player");
        go.transform.position = spawnPos;
        var rig = go.AddComponent<PlayerRig>();
        return rig;
    }

    void Awake()
    {
        I = this;

        controller = gameObject.AddComponent<CharacterController>();
        controller.height = 1.8f;
        controller.radius = 0.32f;
        controller.center = new Vector3(0, 0.95f, 0);
        controller.slopeLimit = 50f;

        cameraHolder = new GameObject("CameraHolder").transform;
        cameraHolder.SetParent(transform, false);

        var camGo = new GameObject("MainCamera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(cameraHolder, false);
        cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 600f;
        camGo.AddComponent<AudioListener>();

        leftHand = MakeHand("LeftHand", false);
        rightHand = MakeHand("RightHand", true);

        SetVRMode(XRSettings.isDeviceActive);
    }

    HandController MakeHand(string name, bool isRight)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var hc = go.AddComponent<HandController>();
        hc.isRight = isRight;
        return hc;
    }

    void SetVRMode(bool vr)
    {
        VRMode = vr;
        if (vr)
        {
            cameraHolder.localPosition = Vector3.zero;
            leftHand.transform.SetParent(transform, false);
            rightHand.transform.SetParent(transform, false);
            Cursor.lockState = CursorLockMode.None;
        }
        else
        {
            cameraHolder.localPosition = new Vector3(0, DesktopEyeHeight, 0);
            leftHand.transform.SetParent(cam.transform, false);
            rightHand.transform.SetParent(cam.transform, false);
            leftHand.transform.localPosition = new Vector3(-0.28f, -0.3f, 0.55f);
            rightHand.transform.localPosition = new Vector3(0.28f, -0.3f, 0.55f);
            Cursor.lockState = CursorLockMode.Locked;
        }
    }

    void Update()
    {
        VRInput.Refresh();

        // A headset can finish initializing a few seconds after startup.
        if (!VRMode && vrProbeTimer > 0f)
        {
            vrProbeTimer -= Time.deltaTime;
            if (XRSettings.isDeviceActive || VRInput.HeadValid) SetVRMode(true);
        }

        // Keep head/hand tracking alive even after winning (a frozen camera is
        // nauseating in VR) — only locomotion stops.
        if (VRMode) UpdateVR();
        else UpdateDesktop();

        if (GameManager.I == null || GameManager.I.State == GameState.Playing)
        {
            ApplyLocomotion(MoveInput());
        }
    }

    // --- Tracking ---

    void UpdateVR()
    {
        if (VRInput.HeadValid)
        {
            cam.transform.localPosition = VRInput.HeadPosition;
            cam.transform.localRotation = VRInput.HeadRotation;
        }
        if (VRInput.Left.valid)
        {
            leftHand.transform.localPosition = VRInput.Left.position;
            leftHand.transform.localRotation = VRInput.Left.rotation;
        }
        if (VRInput.Right.valid)
        {
            rightHand.transform.localPosition = VRInput.Right.position;
            rightHand.transform.localRotation = VRInput.Right.rotation;
        }

        // Snap turn
        float rx = VRInput.Right.stick.x;
        if (snapCooldown > 0f) snapCooldown -= Time.deltaTime;
        if (Mathf.Abs(rx) > 0.7f && snapCooldown <= 0f)
        {
            transform.RotateAround(cam.transform.position, Vector3.up, Mathf.Sign(rx) * 45f);
            snapCooldown = 0.35f;
        }
        else if (Mathf.Abs(rx) < 0.4f)
        {
            snapCooldown = 0f;
        }
    }

    void UpdateDesktop()
    {
        var mouse = Mouse.current;
        if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 delta = mouse.delta.ReadValue() * 0.08f;
            transform.Rotate(0, delta.x, 0);
            pitch = Mathf.Clamp(pitch - delta.y, -80f, 80f);
            cam.transform.localEulerAngles = new Vector3(pitch, 0, 0);
        }

        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = Cursor.lockState == CursorLockMode.Locked
                ? CursorLockMode.None : CursorLockMode.Locked;
        }
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked
            && (GameManager.I == null || GameManager.I.State == GameState.Playing))
        {
            Cursor.lockState = CursorLockMode.Locked;
        }
    }

    // --- Locomotion ---

    Vector2 MoveInput()
    {
        if (VRMode) return VRInput.Left.stick;

        var kb = Keyboard.current;
        if (kb == null) return Vector2.zero;
        Vector2 v = Vector2.zero;
        if (kb.wKey.isPressed) v.y += 1;
        if (kb.sKey.isPressed) v.y -= 1;
        if (kb.dKey.isPressed) v.x += 1;
        if (kb.aKey.isPressed) v.x -= 1;
        if (kb.upArrowKey.isPressed) v.y += 1;
        if (kb.downArrowKey.isPressed) v.y -= 1;
        if (kb.rightArrowKey.isPressed) v.x += 1;
        if (kb.leftArrowKey.isPressed) v.x -= 1;
        return Vector2.ClampMagnitude(v, 1f);
    }

    void ApplyLocomotion(Vector2 input)
    {
        // Move relative to where the head faces (yaw only)
        Vector3 fwd = cam.transform.forward;
        fwd.y = 0;
        fwd.Normalize();
        Vector3 right = cam.transform.right;
        right.y = 0;
        right.Normalize();

        Vector3 move = (fwd * input.y + right * input.x) * MoveSpeed;

        if (controller.isGrounded) verticalVel = -1f;
        else verticalVel -= 18f * Time.deltaTime;
        move.y = verticalVel;

        controller.Move(move * Time.deltaTime);

        // Water is deadly-ish: swimming not implemented, push stats instead
        if (transform.position.y < -0.4f && GameManager.I != null)
        {
            GameManager.I.stats.Damage(4f * Time.deltaTime, "drowning");
        }
    }

    // Aiming ray for interaction/placement: right hand in VR, view ray on desktop.
    public Ray AimRay()
    {
        if (VRMode) return new Ray(rightHand.transform.position, rightHand.transform.forward);
        return new Ray(cam.transform.position, cam.transform.forward);
    }

    public void TeleportTo(Vector3 pos)
    {
        controller.enabled = false;
        transform.position = pos;
        controller.enabled = true;
        verticalVel = 0;
    }
}
