using UnityEngine;

public class MagneticSource : MonoBehaviour
{
    public enum Polarity { Positive, Negative, Off }

    [Header("Magnet Settings")]
    public Polarity currentPolarity = Polarity.Positive;
    public float forceMagnitude = 20f;
    public float effectRange = 10f;

    [Header("Settings")]
    public bool canToggleTrigger = true; // Cho phép đổi cực qua code/phím
    public KeyCode toggleKey = KeyCode.T;

    private void Update()
    {
        // Phím tắt để test đổi cực nhanh trong khi chơi
        if (canToggleTrigger && Input.GetKeyDown(toggleKey))
        {
            TogglePolarity();
        }

        ApplyMagneticForce();
    }

    void ApplyMagneticForce()
    {
        if (currentPolarity == Polarity.Off) return;

        // Tìm tất cả các đối tượng trong phạm vi
        Collider[] colliders = Physics.OverlapSphere(transform.position, effectRange);

        foreach (Collider col in colliders)
        {
            // Kiểm tra xem đối tượng có phải là Player (MagnetEntity) không
            MagnetEntity player = col.GetComponent<MagnetEntity>();

            if (player != null)
            {
                Rigidbody playerRb = col.GetComponent<Rigidbody>();
                if (playerRb == null) continue;

                Vector3 direction = player.transform.position - transform.position;
                float distance = direction.magnitude;

                if (distance < 0.1f) continue; // Tránh chia cho 0

                // Xác định trạng thái của Player để tính toán Đẩy/Hút
                // Theo logic script của bạn: 
                // Pull (Player) tương tác hút với P_Obj -> Pull giống như cực Negative
                // Push (Player) tương tác hút với N_Obj -> Push giống như cực Positive

                bool isPushing;

                if (currentPolarity == Polarity.Positive)
                {
                    // Nếu nguồn là Dương: Đẩy Player đang ở chế độ Push (Dương), Hút Player đang Pull (Âm)
                    isPushing = (player.currentState == MagnetEntity.MagnetState.Push);
                }
                else // Polarity.Negative
                {
                    // Nếu nguồn là Âm: Đẩy Player đang ở chế độ Pull (Âm), Hút Player đang Push (Dương)
                    isPushing = (player.currentState == MagnetEntity.MagnetState.Pull);
                }

                // Nếu Player đang tắt nam châm (Off), nguồn này sẽ không tác động (hoặc bạn có thể tùy chỉnh thêm)
                if (player.currentState == MagnetEntity.MagnetState.Off) continue;

                // Tính toán lực
                float forceScale = 1f - (distance / effectRange);
                float finalForce = forceMagnitude * forceScale;

                Vector3 forceDirection = direction.normalized * (isPushing ? 1f : -1f);

                // Áp dụng lực lên Player
                playerRb.AddForce(forceDirection * finalForce, ForceMode.Force);
            }
        }
    }

    public void TogglePolarity()
    {
        if (currentPolarity == Polarity.Positive) currentPolarity = Polarity.Negative;
        else if (currentPolarity == Polarity.Negative) currentPolarity = Polarity.Positive;

        Debug.Log($"Object {name} changed polarity to: {currentPolarity}");
    }

    private void OnDrawGizmos()
    {
        // Vẽ vòng tròn phạm vi để dễ quan sát trong Editor
        if (currentPolarity == Polarity.Positive) Gizmos.color = Color.red;
        else if (currentPolarity == Polarity.Negative) Gizmos.color = Color.blue;
        else Gizmos.color = Color.gray;

        Gizmos.DrawWireSphere(transform.position, effectRange);
    }
}