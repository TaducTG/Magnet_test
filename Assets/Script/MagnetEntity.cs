using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class MagnetEntity : MonoBehaviour
{
    [Header("Movement Settings")]
    public KeyCode leftKey = KeyCode.A;
    public KeyCode rightKey = KeyCode.D;
    public KeyCode jumpKey = KeyCode.W;
    public float moveSpeed = 8f;
    public float jumpForce = 7f;

    [Header("Magnet Settings")]
    public MagnetEntity opponent;
    public KeyCode pullKey;
    public KeyCode pushKey;
    public float magnetMaxSpeed = 12f;
    public float maxRange = 15f;
    public float safeDistance = 1.2f;

    [Header("Ground Check")]
    public bool isGrounded;
    public float groundCheckDistance = 0.6f;

    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        // Khóa quay và trục Z để đảm bảo game 2D/2.5D ổn định
        rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionZ;
    }

    void Update()
    {
        CheckGround();
        HandleManualMovement();
        HandleMagnet();
    }

    void CheckGround()
    {
        isGrounded = Physics.Raycast(transform.position, Vector3.down, groundCheckDistance);
        Debug.DrawRay(transform.position, Vector3.down * groundCheckDistance, isGrounded ? Color.green : Color.red);
    }

    void HandleManualMovement()
    {
        float moveInput = 0;
        if (Input.GetKey(leftKey)) moveInput = -1;
        if (Input.GetKey(rightKey)) moveInput = 1;

        Vector3 currentVel = rb.linearVelocity;
        rb.linearVelocity = new Vector3(moveInput * moveSpeed, currentVel.y, 0);

        if (Input.GetKeyDown(jumpKey) && isGrounded)
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        }
    }

    void HandleMagnet()
    {
        if (opponent == null) return;

        // Hướng từ đối thủ về phía mình (hướng hút)
        Vector3 directionToMe = transform.position - opponent.transform.position;
        float distance = directionToMe.magnitude;

        // 1. Kiểm tra tầm xa và phím bấm
        if (distance > maxRange || (!Input.GetKey(pullKey) && !Input.GetKey(pushKey)))
        {
            return;
        }

        Vector3 pullDirection = directionToMe.normalized;

        // 2. Tính toán tốc độ dựa trên khoảng cách (Càng xa càng yếu)
        float distanceStrength = Mathf.Clamp01(1f - (distance / maxRange));
        float speedMultiplier = Mathf.Sqrt(distanceStrength); // Giúp lực không giảm quá đột ngột
        float currentSpeed = magnetMaxSpeed * speedMultiplier;

        if (Input.GetKey(pullKey))
        {
            if (distance > safeDistance)
            {
                // HÚT: Vận tốc hướng về mình
                Vector3 targetVel = pullDirection * currentSpeed;
                opponent.SetMagnetVelocity(targetVel, false);
            }
            else
            {
                // VA CHẠM: Đồng bộ vận tốc để A không bị B đẩy đi
                opponent.SetMagnetVelocity(rb.linearVelocity, true);
            }
        }
        else if (Input.GetKey(pushKey))
        {
            // ĐẨY: Vận tốc hướng ra xa (ngược hướng hút)
            Vector3 targetVel = -pullDirection * currentSpeed;
            opponent.SetMagnetVelocity(targetVel, false);
        }
    }

    // Hàm điều khiển vận tốc của đối thủ
    public void SetMagnetVelocity(Vector3 targetVel, bool isLocked)
    {
        if (isLocked)
        {
            // Khi "dính" vào nhau, copy hoàn toàn vận tốc để triệt tiêu lực va chạm
            rb.linearVelocity = targetVel;
        }
        else
        {
            // TRỤC X: Gán trực tiếp để thắng ma sát hoàn toàn
            float finalX = targetVel.x;

            // TRỤC Y: Xử lý thông minh để không làm vật bị "khựng" khi rơi
            float finalY = rb.linearVelocity.y;

            // Nếu nam châm có thành phần kéo lên/đẩy lên (targetVel.y > 0)
            if (targetVel.y > 0.1f)
            {
                // Chỉ ghi đè nếu lực nam châm mạnh hơn vận tốc rơi hiện tại
                finalY = Mathf.Max(rb.linearVelocity.y, targetVel.y);
            }
            // Nếu nam châm đẩy xuống/hút xuống (targetVel.y < -0.1)
            else if (targetVel.y < -0.1f)
            {
                // Cộng dồn vào trọng lực để vật rơi nhanh hơn
                finalY += targetVel.y * Time.deltaTime * 10f;
            }
            // Nếu targetVel.y gần bằng 0 (đẩy ngang), để trọng lực tự quyết định finalY

            rb.linearVelocity = new Vector3(finalX, finalY, 0);
        }
    }
}