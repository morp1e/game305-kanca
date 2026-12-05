using UnityEngine;

namespace Game.Enemies
{
    /// <summary>Ölçülmüş, yürünebilir ev segmentinin hedef ve uç mantığı.</summary>
    public sealed class PatrolController
    {
        public float Left { get; private set; }
        public float Right { get; private set; }
        public bool IsSentinel { get; private set; }
        public float Target(int facing) => facing > 0 ? Right : Left;
        public float Nearest(float x) => Mathf.Clamp(x, Left, Right);

        public void Measure(Vector2 home, Bounds bounds, EnemyDefinition tuning)
        {
            float range = Mathf.Max(0f, tuning.patrolRange);
            Left = MeasureDirection(home.x, -1, range, bounds, tuning);
            Right = MeasureDirection(home.x, 1, range, bounds, tuning);
            IsSentinel = Right - Left < tuning.minPatrolSegment;
        }

        public bool ShortenAt(float x, int direction, float epsilon)
        {
            if (direction > 0)
            {
                if (x >= Right - epsilon) return false;
                Right = Mathf.Max(Left, x);
            }
            else
            {
                if (x <= Left + epsilon) return false;
                Left = Mathf.Min(Right, x);
            }
            IsSentinel = Right - Left <= epsilon;
            return true;
        }

        float MeasureDirection(float homeX, int direction, float range, Bounds bounds, EnemyDefinition tuning)
        {
            float last = homeX;
            float step = Mathf.Max(.01f, tuning.patrolProbeStep);
            int count = Mathf.CeilToInt(range / step);
            for (int i = 1; i <= count; i++)
            {
                float distance = Mathf.Min(range, i * step);
                float x = homeX + direction * distance;
                float traveled = Mathf.Max(0f, distance - step);
                Vector2 wallOrigin = new Vector2(bounds.center.x + direction * (bounds.extents.x + tuning.patrolWallInset + traveled), bounds.center.y);
                float wallStep = Mathf.Min(step, range - traveled);
                if (Physics2D.Raycast(wallOrigin, Vector2.right * direction, wallStep, tuning.groundLayers).collider != null)
                    break;
                Vector2 groundOrigin = new Vector2(x + direction * (bounds.extents.x + tuning.patrolGroundInset), bounds.min.y + tuning.patrolGroundInset);
                float width = Mathf.Max(tuning.probeMinWidth, bounds.size.x * tuning.probeWidthRatio);
                if (Physics2D.BoxCast(groundOrigin, new Vector2(width, tuning.probeHeight), 0f, Vector2.down,
                        tuning.patrolGroundProbeDistance, tuning.groundLayers).collider == null)
                    break;
                last = x;
            }
            return last;
        }
    }
}
