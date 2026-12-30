using UnityEngine;

namespace NoodleWar
{
    public static class NoodleBallistics
    {
        public static Vector3 LaunchVelocity(Vector3 offset, float speed, float gravity)
        {
            Vector3 horizontal = new Vector3(offset.x, 0f, offset.z);
            float distance = horizontal.magnitude;
            if (distance < .01f) return offset.normalized * speed;
            float speedSquared = speed * speed;
            float discriminant = speedSquared * speedSquared
                - gravity * (gravity * distance * distance + 2f * offset.y * speedSquared);
            if (discriminant < 0f) return offset.normalized * speed;
            float angle = Mathf.Atan((speedSquared - Mathf.Sqrt(discriminant)) / (gravity * distance));
            return (horizontal.normalized * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle)) * speed;
        }
    }
}
