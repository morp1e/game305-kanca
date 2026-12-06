using UnityEngine;

namespace Game.Hook
{
    public enum HookAimState
    {
        Hookable,
        NonHookable,
        Heavy,
        Light,
        None,
        OutOfRange
    }

    public struct HookAimResult
    {
        public HookAimState State;
        public RaycastHit2D Hit;
        public Vector2 EndPoint;

        public Collider2D Collider => Hit.collider;
    }

    /// <summary>Atış ve nişan için ortak kanca CircleCast sorgusu.</summary>
    public static class HookAimQuery
    {
        public static ContactFilter2D CreateObstacleFilter(LayerMask ignoredLayers)
        {
            var filter = new ContactFilter2D();
            filter.useTriggers = false;
            filter.SetLayerMask(~ignoredLayers);
            return filter;
        }

        public static RaycastHit2D FirstHit(
            Vector2 origin,
            Vector2 direction,
            float distance,
            float radius,
            ContactFilter2D filter,
            RaycastHit2D[] hits,
            Game.Player.PlayerMotor body)
        {
            var count = Physics2D.CircleCast(origin, radius, direction, filter, hits, distance);
            for (var i = 0; i < count; i++)
            {
                var candidate = hits[i];
                if (candidate.collider == null) continue;
                if (body != null && candidate.collider.attachedRigidbody != null &&
                    candidate.collider.attachedRigidbody.gameObject == body.gameObject) continue;
                return candidate;
            }
            return default;
        }

        public static HookAimState Classify(
            RaycastHit2D hit,
            LayerMask hookableLayers,
            LayerMask pullableLayers,
            bool beyondRange)
        {
            if (hit.collider == null) return SelectState(false, false, false, false, false, beyondRange);
            var isNonHookable = hit.collider.GetComponentInParent<NonHookable>() != null;

            var layer = 1 << hit.collider.gameObject.layer;
            var pullable = hit.collider.GetComponentInParent<HookPullable>();
            var isPullable = (pullableLayers.value & layer) != 0 && pullable != null && pullable.isActiveAndEnabled;
            var isLight = isPullable && pullable.WeightClass == HookWeightClass.Light;
            var isHookable = (hookableLayers.value & layer) != 0;
            return SelectState(true, isNonHookable, isPullable, isLight, isHookable, beyondRange);
        }

        public static HookAimState SelectState(
            bool hasHit,
            bool isNonHookable,
            bool isPullable,
            bool isLight,
            bool isHookable,
            bool beyondRange)
        {
            if (!hasHit) return beyondRange ? HookAimState.OutOfRange : HookAimState.None;
            if (isNonHookable) return HookAimState.NonHookable;
            if (isPullable) return isLight ? HookAimState.Light : HookAimState.Heavy;
            return isHookable ? HookAimState.Hookable : HookAimState.NonHookable;
        }

        public static float CastDistance(float aimDistance, float maxRange) => Mathf.Min(aimDistance, maxRange);

        public static bool IsBeyondRange(float aimDistance, float maxRange) => aimDistance > maxRange;

        public static HookAimResult Query(
            Vector2 origin,
            Vector2 target,
            float maxRange,
            float radius,
            ContactFilter2D filter,
            RaycastHit2D[] hits,
            LayerMask hookableLayers,
            LayerMask pullableLayers,
            Game.Player.PlayerMotor body)
        {
            var delta = target - origin;
            var distance = delta.magnitude;
            var direction = distance > Mathf.Epsilon ? delta / distance : Vector2.right;
            var beyondRange = IsBeyondRange(distance, maxRange);
            var castDistance = CastDistance(distance, maxRange);
            var hit = FirstHit(origin, direction, castDistance, radius, filter, hits, body);
            var endPoint = hit.collider != null ? hit.point : origin + direction * castDistance;
            return new HookAimResult
            {
                State = Classify(hit, hookableLayers, pullableLayers, beyondRange),
                Hit = hit,
                EndPoint = endPoint
            };
        }
    }
}
