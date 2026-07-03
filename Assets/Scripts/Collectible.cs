using UnityEngine;

public class Collectible : MonoBehaviour
{
    public float pickupRadius = 0.6f;
    Transform player;
    bool collected;

    void Start()
    {
        if (GameManager.Instance != null)
        {
            player = GameManager.Instance.player;
        }
    }

    void Update()
    {
        if (collected || player == null)
        {
            return;
        }
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
        {
            return;
        }

        float dist = Vector2.Distance(transform.position, player.position);
        if (dist <= pickupRadius)
        {
            collected = true;
            GameManager.Instance.CollectItem();
            gameObject.SetActive(false);
        }
    }
}
