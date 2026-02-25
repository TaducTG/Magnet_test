using UnityEngine;

public static class MagnetLogic
{
    public static Vector3 GetDirectionToActor(Transform actor, Transform target)
    {
        return actor.position - target.position;
    }

    public static float CalculateForceMagnitude(float distance, float strength)
    {
        // Thêm +1f để tránh chia cho 0 hoặc số quá nhỏ gây nổ vật lý
        float force = strength / (distance * distance + 1f);

        // Giới hạn lực tối đa (Clamp) để đảm bảo ổn định
        float maxForce = strength * 1.5f;
        return Mathf.Min(force, maxForce);
    }
}