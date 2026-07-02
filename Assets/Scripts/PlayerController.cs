using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 5f;
    public Vector2 boundsMin = new Vector2(-8f, -4.5f);
    public Vector2 boundsMax = new Vector2(8f, 4.5f);

    void Update()
    {
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector2 move = new Vector2(h, v);
        if (move.sqrMagnitude > 1f)
        {
            move.Normalize();
        }

        Vector3 newPos = transform.position + (Vector3)(move * moveSpeed * Time.deltaTime);
        newPos.x = Mathf.Clamp(newPos.x, boundsMin.x, boundsMax.x);
        newPos.y = Mathf.Clamp(newPos.y, boundsMin.y, boundsMax.y);
        transform.position = newPos;
    }
}
