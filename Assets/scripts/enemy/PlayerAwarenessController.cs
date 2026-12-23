using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerAwarenessController : MonoBehaviour
{
    public bool awareOfPlayer { get; private set; }
    public Vector2 directionToPlayer { get; private set; }
    public Vector2 deltaToPlayer { get; private set; }
    public float horizontalDistanceToPlayer { get; private set; }

    [SerializeField] private float playerAwarenessDistance = 8f;

    private Transform playerPosition;

    private void Awake()
    {
        characterController player = FindObjectOfType<characterController>();
        if (player != null)
        {
            playerPosition = player.transform;
        }
    }

    private void Update()
    {
        if (playerPosition == null)
        {
            awareOfPlayer = false;
            directionToPlayer = Vector2.zero;
            deltaToPlayer = Vector2.zero;
            horizontalDistanceToPlayer = Mathf.Infinity;
            return;
        }

        Vector2 enemyToPlayerVector = playerPosition.position - transform.position;
        deltaToPlayer = enemyToPlayerVector;
        directionToPlayer = enemyToPlayerVector.normalized;
        horizontalDistanceToPlayer = Mathf.Abs(enemyToPlayerVector.x);

        awareOfPlayer = enemyToPlayerVector.magnitude <= playerAwarenessDistance;
    }
}
