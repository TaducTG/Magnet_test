using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class MagnetEntity : MonoBehaviour
{
    public enum MagnetState { Off, Pull, Push }

    [Header("Movement Settings")]
    public KeyCode leftKey = KeyCode.A;
    public KeyCode rightKey = KeyCode.D;
    public KeyCode jumpKey = KeyCode.W;
    public float moveSpeed = 8f;
    public float jumpForce = 7f;

    [Header("Magnet Settings")]
    public MagnetEntity opponent;
    public KeyCode pullToggleKey = KeyCode.J;
    public KeyCode pushToggleKey = KeyCode.K;
    public KeyCode offKey = KeyCode.L;

    [Space(5)]
    public MagnetState currentState = MagnetState.Off;
    public float magnetMaxSpeed = 12f;
    public float maxRange = 15f;
    public float safeDistance = 1.2f;

    [Header("Object Interaction")]
    public float objectMagnetForce = 15f;

    [Header("Ground Check")]
    public bool isGrounded;
    public float groundCheckDistance = 0.6f;

    private Rigidbody rb;
    private Vector3 magnetVelocityInput;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionZ;
    }

    void Update()
    {
        CheckGround();
        HandleInput();
        // Thứ tự quan trọng: Tính toán Magnet trước để ManualMovement áp dụng vận tốc ngay
        HandleMagnet();
        HandleManualMovement();
        HandleObjectMagnetism();
    }

    void HandleInput()
    {
        if (Input.GetKeyDown(pullToggleKey))
            currentState = (currentState == MagnetState.Pull) ? MagnetState.Off : MagnetState.Pull;
        else if (Input.GetKeyDown(pushToggleKey))
            currentState = (currentState == MagnetState.Push) ? MagnetState.Off : MagnetState.Push;
        else if (Input.GetKeyDown(offKey))
            currentState = MagnetState.Off;
    }

    void CheckGround()
    {
        isGrounded = Physics.Raycast(transform.position, Vector3.down, groundCheckDistance);
    }

    void HandleManualMovement()
    {
        float moveInput = 0;
        if (Input.GetKey(leftKey)) moveInput = -1;
        if (Input.GetKey(rightKey)) moveInput = 1;

        Vector3 currentVel = rb.linearVelocity;
        float finalVelX = currentVel.x;

        // --- LOGIC CHẶN VA CHẠM (NGĂN A ĐẨY B) ---
        if (moveInput != 0)
        {
            // Bắn một tia Raycast nhỏ ở phía trước theo hướng di chuyển
            Vector3 rayDirection = new Vector3(moveInput, 0, 0);
            // Khoảng cách check nên lớn hơn một chút so với bán kính vật thể
            if (Physics.Raycast(transform.position, rayDirection, out RaycastHit hit, 0.7f))
            {
                // Nếu vật phía trước là đối thủ hoặc vật thể có Tag chỉ định, triệt tiêu input
                if (hit.collider.gameObject == opponent.gameObject)
                {
                    moveInput = 0;
                }
            }
        }


        // Chỉ can thiệp vào X khi người chơi chủ động bấm nút di chuyển
        if (moveInput != 0)
        {
            finalVelX = moveInput * moveSpeed;
        }
        else
        {
            // Khi không bấm nút, có thể dùng Lerp để vật dừng lại từ từ thay vì khựng lại ngay
            finalVelX = Mathf.Lerp(currentVel.x, 0, Time.deltaTime * 5f);
        }

        // Giới hạn cả X và Y để không bị văng quá tốc độ cho phép
        float clampedX = Mathf.Clamp(finalVelX, -magnetMaxSpeed, magnetMaxSpeed);
        float clampedY = Mathf.Clamp(currentVel.y, -magnetMaxSpeed, magnetMaxSpeed);

        rb.linearVelocity = new Vector3(clampedX, clampedY, 0);

        if (Input.GetKeyDown(jumpKey) && isGrounded)
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        }
    }

    void HandleMagnet()
    {
        if (opponent == null || currentState == MagnetState.Off) return;

        Vector3 directionToOpponent = opponent.transform.position - transform.position;
        float distance = directionToOpponent.magnitude;

        if (distance > maxRange || distance < safeDistance) return;

        // Tính toán độ mạnh của lực
        float forceStrength = (1f - (distance / maxRange)) * objectMagnetForce;
        Vector3 dir = directionToOpponent.normalized;

        Rigidbody myRb = GetComponent<Rigidbody>();
        Rigidbody oppRb = opponent.GetComponent<Rigidbody>();

        if (currentState == MagnetState.Pull)
        {
            // A hút B và B hút A (Lực đối ứng)
            myRb.AddForce(dir * forceStrength, ForceMode.Force);
            oppRb.AddForce(-dir * forceStrength, ForceMode.Force);
        }
        else if (currentState == MagnetState.Push)
        {
            // A đẩy B và B đẩy A
            myRb.AddForce(-dir * forceStrength, ForceMode.Force);
            oppRb.AddForce(dir * forceStrength, ForceMode.Force);
        }
    }

    public void SetMagnetVelocity(Vector3 targetVel, bool isLocked)
    {
        if (isLocked)
        {
            magnetVelocityInput = targetVel;
        }
        else
        {
            float finalX = targetVel.x;
            float finalY = magnetVelocityInput.y;

            if (targetVel.y > 0.1f) finalY = Mathf.Max(rb.linearVelocity.y, targetVel.y);
            else if (targetVel.y < -0.1f) finalY += targetVel.y * Time.deltaTime * 10f;

            magnetVelocityInput = new Vector3(finalX, finalY, 0);
        }
    }

    void HandleObjectMagnetism()
    {
        if (currentState == MagnetState.Off) return;

        Collider[] colliders = Physics.OverlapSphere(transform.position, maxRange);
        foreach (Collider col in colliders)
        {
            if (col.gameObject == gameObject) continue;

            Rigidbody objRb = col.GetComponent<Rigidbody>();
            if (objRb == null) continue;

            bool isP = col.CompareTag("P_Obj");
            bool isN = col.CompareTag("N_Obj");

            if (isP || isN)
            {
                Vector3 dirToMe = transform.position - col.transform.position;
                float dist = dirToMe.magnitude;

                if (currentState == MagnetState.Pull && dist < safeDistance)
                {
                    objRb.linearVelocity = Vector3.Lerp(objRb.linearVelocity, Vector3.zero, Time.deltaTime * 10f);
                    continue;
                }

                float multiplier = (currentState == MagnetState.Pull) ? (isP ? 1f : -1f) : (isP ? -1f : 1f);

                // Lưu ý: Cần đảm bảo class MagnetLogic có hàm CalculateForceMagnitude
                float forceMag = 15f; // Giá trị mặc định nếu chưa có MagnetLogic
                objRb.AddForce(dirToMe.normalized * forceMag * multiplier, ForceMode.Force);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = currentState == MagnetState.Pull ? Color.red :
                       currentState == MagnetState.Push ? Color.blue : Color.yellow;
        Gizmos.DrawWireSphere(transform.position, maxRange);
    }
}