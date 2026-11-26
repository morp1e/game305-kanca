using UnityEngine;

namespace Game.Atmosphere
{
    public sealed class DustFollower : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] float distance = 20f;

        void LateUpdate()
        {
            if (target == null && Camera.main != null) target = Camera.main.transform;
            if (target == null) return;
            transform.position = new Vector3(target.position.x, target.position.y, transform.position.z);
        }

        public void Configure(Transform cameraTransform, float followDistance)
        {
            target = cameraTransform;
            distance = Mathf.Max(1f, followDistance);
            var shape = GetComponent<ParticleSystem>().shape;
            shape.scale = new Vector3(distance * 2f, distance * 2f, 1f);
        }
    }
}
