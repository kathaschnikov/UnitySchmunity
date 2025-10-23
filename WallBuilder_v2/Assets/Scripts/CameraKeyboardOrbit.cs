using UnityEngine;
using Unity.Cinemachine;

public class CameraOrbitAroundPlayer : MonoBehaviour
{
    [Header("References")]
    public Transform player;                 // Player target
    public CinemachineCamera cineCam;        // Cinemachine camera component

    [Header("Orbit Settings")]
    public float distance = 6f;
    public float height = 3f;
    public float rotationSpeed = 60f;
    public float verticalSpeed = 40f;
    public float minPitch = -10f;
    public float maxPitch = 60f;

    private float currentYaw = 0f;
    private float currentPitch = 20f;

    void Start()
    {
        if (player == null)
        {
            Debug.LogError("CameraOrbitAroundPlayer: No player assigned!");
            enabled = false;
            return;
        }

        if (cineCam == null)
            cineCam = GetComponent<CinemachineCamera>();

        // Initialize rotation based on current camera position
        Vector3 dir = (cineCam.transform.position - player.position).normalized;
        currentYaw = Quaternion.LookRotation(dir).eulerAngles.y;
    }

    void Update()
    {
        if (player == null || cineCam == null)
            return;

        // Input manually (no axis system)
        bool left = Input.GetKey(KeyCode.LeftArrow);
        bool right = Input.GetKey(KeyCode.RightArrow);
        bool up = Input.GetKey(KeyCode.UpArrow);
        bool down = Input.GetKey(KeyCode.DownArrow);

        // Adjust rotation values
        if (left) currentYaw -= rotationSpeed * Time.deltaTime;
        if (right) currentYaw += rotationSpeed * Time.deltaTime;
        if (up) currentPitch += verticalSpeed * Time.deltaTime;
        if (down) currentPitch -= verticalSpeed * Time.deltaTime;

        // Clamp pitch angle
        currentPitch = Mathf.Clamp(currentPitch, minPitch, maxPitch);

        // Calculate camera position and rotation
        Quaternion rotation = Quaternion.Euler(currentPitch, currentYaw, 0f);
        Vector3 offset = rotation * new Vector3(0, 0, -distance);
        Vector3 desiredPosition = player.position + offset + Vector3.up * height;

        // Move the camera
        cineCam.transform.position = desiredPosition;
        cineCam.transform.LookAt(player);
    }
}

