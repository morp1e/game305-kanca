using Game.Hook;
using UnityEngine;

namespace Game.CameraRig
{
    /// <summary>Cinemachine için oyuncudan bağımsız, yumuşak takip hedefi.</summary>
    public class CameraFollowTarget : MonoBehaviour
    {
        [SerializeField] Transform player;
        [SerializeField] Rigidbody2D playerBody;
        [SerializeField] GrappleHook hook;
        [SerializeField] CameraTuning tuning;

        float verticalCenter;
        float lookAhead;
        bool initialized;

        public void Configure(Transform targetPlayer, Rigidbody2D targetBody, GrappleHook targetHook, CameraTuning cameraTuning)
        {
            player = targetPlayer;
            playerBody = targetBody;
            hook = targetHook;
            tuning = cameraTuning;
            Initialize();
        }

        void Start() => Initialize();

        void Initialize()
        {
            if (initialized || player == null) return;
            verticalCenter = player.position.y;
            transform.position = player.position;
            initialized = true;
        }

        void LateUpdate()
        {
            if (player == null || tuning == null) return;
            Initialize();
            Vector2 velocity = playerBody != null ? playerBody.linearVelocity : Vector2.zero;
            float deltaTime = Time.deltaTime;

            float direction = Mathf.Abs(velocity.x) > 0.01f ? Mathf.Sign(velocity.x) : 0f;
            float desiredLookAhead = direction * CameraRigMath.LookAheadDistance(
                velocity.x, tuning.LookAheadFullSpeed, tuning.LookAheadDistance);
            float hookLookY = 0f;
            if (hook != null && (hook.State == HookState.Stuck || hook.State == HookState.Pulling || hook.State == HookState.Launch))
            {
                Vector2 pullDirection = hook.ActivePoint - (Vector2)player.position;
                if (pullDirection.sqrMagnitude > 0.0001f)
                {
                    desiredLookAhead += pullDirection.normalized.x * tuning.HookLookAheadDistance;
                    hookLookY = pullDirection.normalized.y * tuning.HookLookAheadDistance;
                }
            }
            lookAhead = CameraRigMath.Smooth(lookAhead, desiredLookAhead, tuning.LookAheadResponse, deltaTime);

            float desiredCenter = CameraRigMath.DeadZoneCenter(verticalCenter, player.position.y, tuning.VerticalDeadZone) + hookLookY;
            verticalCenter = CameraRigMath.Smooth(verticalCenter, desiredCenter, tuning.LookAheadResponse, deltaTime);
            float fallAmount = velocity.y < 0f
                ? CameraRigMath.LookAheadDistance(velocity.y, tuning.FallLookFullSpeed, tuning.FallLookDistance)
                : 0f;

            Vector3 desired = new Vector3(player.position.x + lookAhead, verticalCenter - fallAmount, player.position.z);
            float grid = tuning.PixelsPerUnit > 0 ? 1f / tuning.PixelsPerUnit : 0f;
            transform.position = SnapMath.Snap(desired, grid);
        }
    }
}
