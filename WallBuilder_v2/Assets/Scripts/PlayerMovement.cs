using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 5f;           // Speed of player movement
    public Rigidbody rb;                   // Reference to Rigidbody component

    private Vector3 movement;

    void Update()
    {
        // Instead of using Input.GetAxisRaw("Horizontal") etc.
        float moveX = 0f;
        float moveZ = 0f;

        // Custom manual input so we ignore arrow keys
        if (Input.GetKey(KeyCode.A)) moveX = -1f;
        if (Input.GetKey(KeyCode.D)) moveX = 1f;
        if (Input.GetKey(KeyCode.W)) moveZ = 1f;
        if (Input.GetKey(KeyCode.S)) moveZ = -1f;

        movement = new Vector3(moveX, 0f, moveZ).normalized;


        // Store movement direction
        movement = new Vector3(moveX, 0f, moveZ).normalized;
    }

    void FixedUpdate()
    {
        // Apply movement using Rigidbody
        rb.MovePosition(rb.position + movement * moveSpeed * Time.fixedDeltaTime);
    }
}
