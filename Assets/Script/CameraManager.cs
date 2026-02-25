using UnityEngine;

public class CameraManager : MonoBehaviour
{
    [Header("Targets")]
    public Transform player1;
    public Transform player2;
    public Transform camPointP1;
    public Transform camPointP2;

    [Header("Smooth Settings")]
    public float smoothTime = 0.3f; // Độ trễ di chuyển
    public float zoomSpeed = 0.2f;   // Độ trễ khi zoom

    [Header("Zoom Settings (Case 1)")]
    public float minDistance = 5f;   // Khoảng cách camera tối thiểu (khi 2 player đứng sát)
    public float maxDistance = 15f;  // Khoảng cách camera tối đa (khi 2 player đứng xa)
    public float zoomLimiter = 0.8f; // Hệ số điều chỉnh độ rộng khung hình

    private Vector3 _currentVelocity = Vector3.zero;
    private float _zoomVelocity = 0f;
    private int _currentMode = 1;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) _currentMode = 1;
        if (Input.GetKeyDown(KeyCode.Alpha2)) _currentMode = 2;
        if (Input.GetKeyDown(KeyCode.Alpha3)) _currentMode = 3;
    }

    void LateUpdate()
    {
        if (player1 == null || player2 == null) return;

        Vector3 targetPosition = Vector3.zero;
        float targetZ = -10f; // Giá trị Z mặc định

        if (_currentMode == 1)
        {
            // 1. Tính vị trí trung bình
            targetPosition = (player1.position + player2.position) / 2f;

            // 2. Tính toán khoảng cách Zoom cho trường hợp 1
            float distance = Vector3.Distance(player1.position, player2.position);

            // Công thức tính độ xa Camera dựa trên khoảng cách 2 người
            // Càng xa nhau, targetZ càng âm (camera càng lùi xa)
            targetZ = -(minDistance + (distance * zoomLimiter));
            targetZ = Mathf.Clamp(targetZ, -maxDistance, -minDistance);
        }
        else if (_currentMode == 2)
        {
            targetPosition = camPointP1.position;
            targetZ = -10f; // Hoặc giữ nguyên Z hiện tại
        }
        else if (_currentMode == 3)
        {
            targetPosition = camPointP2.position;
            targetZ = -10f;
        }

        // Tạo vector mục tiêu cuối cùng
        Vector3 finalTarget = new Vector3(targetPosition.x, targetPosition.y, targetZ);

        // Di chuyển mượt mà cả 3 trục X, Y và Z
        // Trục Z thay đổi sẽ tạo ra hiệu ứng Zoom trong không gian 3D/2.5D
        transform.position = Vector3.SmoothDamp(transform.position, finalTarget, ref _currentVelocity, smoothTime);
    }
}