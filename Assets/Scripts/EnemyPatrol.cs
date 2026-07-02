using UnityEngine;

public class EnemyPatrol : MonoBehaviour
{
    public Transform player;
    public float patrolDistance = 3f;
    public float patrolSpeed = 2f;
    public float catchRadius = 0.6f;

    Vector3 startPos;

    void Start()
    {
        startPos = transform.position;
        if (player == null && GameManager.Instance != null)
        {
            player = GameManager.Instance.player;
        }
    }

    void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
        {
            return;
        }

        float offset = Mathf.PingPong(Time.time * patrolSpeed, patrolDistance * 2f) - patrolDistance;
        transform.position = startPos + new Vector3(offset, 0f, 0f);

        if (player != null)
        {
            float dist = Vector2.Distance(transform.position, player.position);
            if (dist <= catchRadius)
            {
                GameManager.Instance.GameOver();
            }
        }
    }
}
