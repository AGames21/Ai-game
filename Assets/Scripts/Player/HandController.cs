using UnityEngine;
using UnityEngine.InputSystem;

// One hand. The right hand swings equipped tools (velocity-based in VR, click on
// desktop) and confirms interactions; the left hand carries the wrist HUD.
public class HandController : MonoBehaviour
{
    public bool isRight;

    public ItemId Equipped { get; private set; } = ItemId.None;

    GameObject toolVisual;
    Vector3 lastPos;
    float smoothedSpeed;
    float swingCooldown;

    const float VRSwingSpeed = 2.1f;   // m/s to register a hit
    const float HitRadius = 0.5f;
    const float DesktopReach = 2.8f;

    void Start()
    {
        lastPos = transform.position;
        // Simple palm visual
        var mat = LowPolyPrimitives.Mat(new Color(0.9f, 0.75f, 0.6f));
        LowPolyPrimitives.Box("Palm", transform, Vector3.zero, Vector3.zero,
            new Vector3(0.07f, 0.03f, 0.12f), mat);
    }

    public void Equip(ItemId id)
    {
        Equipped = id;
        if (toolVisual != null) Destroy(toolVisual);
        toolVisual = null;
        if (id != ItemId.None)
        {
            toolVisual = LowPolyPrimitives.BuildToolVisual(id, transform);
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        float instSpeed = (transform.position - lastPos).magnitude / dt;
        smoothedSpeed = Mathf.Lerp(smoothedSpeed, instSpeed, 0.35f);
        lastPos = transform.position;

        if (swingCooldown > 0f) swingCooldown -= dt;
        if (!isRight) return;

        var gm = GameManager.I;
        if (gm == null || gm.State != GameState.Playing) return;
        if (gm.building.IsPlacing) return; // placement mode owns right-hand input

        var rig = PlayerRig.I;
        bool swing;
        if (rig.VRMode)
        {
            swing = smoothedSpeed > VRSwingSpeed;
        }
        else
        {
            var mouse = Mouse.current;
            swing = mouse != null && mouse.leftButton.wasPressedThisFrame
                && Cursor.lockState == CursorLockMode.Locked;
        }

        if (swing && swingCooldown <= 0f)
        {
            swingCooldown = 0.4f;
            DoHit(rig);
        }
    }

    void DoHit(PlayerRig rig)
    {
        var def = Equipped != ItemId.None ? ItemDatabase.Get(Equipped) : null;
        ToolClass toolClass = def != null ? def.toolClass : ToolClass.None;
        int tier = def != null ? def.toolTier : 0;
        int power = def != null && def.harvestPower > 0 ? def.harvestPower : 1;
        float damage = def != null ? def.damage : 4f;

        Collider[] hits;
        Vector3 origin;
        if (rig.VRMode)
        {
            origin = transform.position + transform.forward * 0.45f;
            hits = Physics.OverlapSphere(origin, HitRadius);
        }
        else
        {
            origin = rig.cam.transform.position;
            var ray = new Ray(origin, rig.cam.transform.forward);
            if (Physics.SphereCast(ray, 0.3f, out var hit, DesktopReach))
            {
                hits = new[] { hit.collider };
                origin = hit.point;
            }
            else
            {
                hits = new Collider[0];
            }
        }

        foreach (var c in hits)
        {
            var node = c.GetComponentInParent<HarvestableNode>();
            if (node != null)
            {
                node.Hit(toolClass, tier, power, origin);
                return;
            }
            var crab = c.GetComponentInParent<CrabEnemy>();
            if (crab != null)
            {
                crab.TakeHit(damage, origin);
                return;
            }
        }
    }
}
