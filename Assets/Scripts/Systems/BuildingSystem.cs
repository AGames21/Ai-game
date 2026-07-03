using UnityEngine;
using UnityEngine.InputSystem;

// Ghost-preview placement for crafted buildables.
// VR: aim with right hand, trigger places, grip cancels (refund).
// Desktop: aim with view, left click places, Q cancels.
public class BuildingSystem : MonoBehaviour
{
    public bool IsPlacing => placingId != ItemId.None;

    ItemId placingId = ItemId.None;
    Recipe placingRecipe;
    GameObject ghost;
    bool validSpot;

    public void Begin(ItemId id, Recipe recipe)
    {
        Cancel(refund: true); // safety: refund any in-flight placement first
        placingId = id;
        placingRecipe = recipe;
        ghost = StructureBuilder.BuildGhost(id);
    }

    void Update()
    {
        if (!IsPlacing) return;
        var rig = PlayerRig.I;
        var gm = GameManager.I;
        if (rig == null || gm == null) return;

        var ray = rig.AimRay();
        validSpot = false;
        if (IslandGenerator.TerrainCollider != null
            && IslandGenerator.TerrainCollider.Raycast(ray, out var hit, 10f))
        {
            validSpot = hit.point.y > 0.25f && hit.normal.y > 0.75f;
            if (ghost != null)
            {
                ghost.transform.position = hit.point;
                Vector3 toPlayer = rig.transform.position - hit.point;
                toPlayer.y = 0;
                if (toPlayer.sqrMagnitude > 0.01f)
                {
                    ghost.transform.rotation = Quaternion.LookRotation(toPlayer.normalized);
                }
                LowPolyPrimitives.SetMaterialRecursive(ghost, LowPolyPrimitives.TransparentMat(
                    validSpot ? new Color(0.4f, 1f, 0.5f, 0.45f) : new Color(1f, 0.35f, 0.3f, 0.45f)));
            }
        }
        else if (ghost != null)
        {
            ghost.transform.position = ray.origin + ray.direction * 3f;
        }

        bool place, cancel;
        if (rig.VRMode)
        {
            place = VRInput.Right.TriggerDown;
            cancel = VRInput.Right.GripDown;
        }
        else
        {
            var mouse = Mouse.current;
            var kb = Keyboard.current;
            place = mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState == CursorLockMode.Locked;
            cancel = kb != null && kb.qKey.wasPressedThisFrame;
        }

        if (place && validSpot && ghost != null)
        {
            float yaw = ghost.transform.eulerAngles.y;
            StructureBuilder.Build(placingId, ghost.transform.position, yaw);
            gm.progression.AddXp(10);
            FloatingText.Show($"{ItemDatabase.NameOf(placingId)} built!", ghost.transform.position + Vector3.up * 1.5f,
                new Color(0.7f, 1f, 0.7f));
            ClearPlacement();
        }
        else if (cancel)
        {
            Cancel(refund: true);
        }
    }

    void ClearPlacement()
    {
        if (ghost != null) Destroy(ghost);
        ghost = null;
        placingId = ItemId.None;
        placingRecipe = null;
    }

    public void Cancel(bool refund)
    {
        if (!IsPlacing) return;
        if (refund && placingRecipe != null)
        {
            CraftingSystem.Refund(placingRecipe);
            FloatingText.Show("Placement cancelled (refunded)",
                PlayerRig.I != null ? PlayerRig.I.transform.position + Vector3.up * 1.5f : Vector3.zero,
                new Color(1f, 0.8f, 0.4f));
        }
        ClearPlacement();
    }
}
