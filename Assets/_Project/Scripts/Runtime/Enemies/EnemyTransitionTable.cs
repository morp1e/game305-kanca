using System;

namespace Game.Enemies
{
    /// <summary>Arketiplerin izin verilen durum geçişleri için tek doğrulama kapısı.</summary>
    public static class EnemyTransitionTable
    {
        public static bool Allows(Type archetype, EnemyState from, EnemyState to)
        {
            if (from == to) return true;
            if (to == EnemyState.Dead || to == EnemyState.Hurt || to == EnemyState.Stunned || to == EnemyState.Pulled)
                return true;
            if (to == EnemyState.Patrol) return true;
            if (from == EnemyState.Dead) return to == EnemyState.Patrol;
            if (to == EnemyState.Wait) return true;
            if (from == EnemyState.Hurt || from == EnemyState.Stunned || from == EnemyState.Pulled)
                return to == EnemyState.Patrol || to == EnemyState.Notice || to == EnemyState.Chase || to == EnemyState.Search || to == EnemyState.Return ||
                    (archetype == typeof(SpitterBrain) && (to == EnemyState.Flee || to == EnemyState.Blink));
            if (archetype == typeof(BruteBrain)) return AllowsBrute(from, to);
            if (archetype == typeof(SpitterBrain)) return AllowsSpitter(from, to);
            if (archetype == typeof(FlyerBrain)) return AllowsFlyer(from, to);
            return AllowsWalker(from, to);
        }

        static bool AllowsWalker(EnemyState from, EnemyState to) => Pair(from, to,
            (EnemyState.Patrol, EnemyState.Notice), (EnemyState.Patrol, EnemyState.Search), (EnemyState.Patrol, EnemyState.Return),
            (EnemyState.Notice, EnemyState.Chase), (EnemyState.Notice, EnemyState.Telegraph), (EnemyState.Notice, EnemyState.Search),
            (EnemyState.Chase, EnemyState.Notice), (EnemyState.Chase, EnemyState.Telegraph), (EnemyState.Chase, EnemyState.Search), (EnemyState.Chase, EnemyState.Return),
            (EnemyState.Telegraph, EnemyState.Attack), (EnemyState.Telegraph, EnemyState.Wait),
            (EnemyState.Attack, EnemyState.Recover), (EnemyState.Attack, EnemyState.Wait),
            (EnemyState.Recover, EnemyState.Chase), (EnemyState.Recover, EnemyState.Patrol), (EnemyState.Recover, EnemyState.Return),
            (EnemyState.Search, EnemyState.Notice), (EnemyState.Search, EnemyState.Return),
            (EnemyState.Return, EnemyState.Patrol), (EnemyState.Return, EnemyState.Notice), (EnemyState.Return, EnemyState.Chase),
            (EnemyState.Wait, EnemyState.Notice), (EnemyState.Wait, EnemyState.Search), (EnemyState.Wait, EnemyState.Return));

        static bool AllowsBrute(EnemyState from, EnemyState to) => AllowsWalker(from, to) || Pair(from, to,
            (EnemyState.Notice, EnemyState.Chase), (EnemyState.Chase, EnemyState.Telegraph),
            (EnemyState.Recover, EnemyState.Chase));
        static bool AllowsFlyer(EnemyState from, EnemyState to) => AllowsWalker(from, to) || Pair(from, to,
            (EnemyState.Notice, EnemyState.Telegraph), (EnemyState.Telegraph, EnemyState.Attack),
            (EnemyState.Attack, EnemyState.Recover), (EnemyState.Recover, EnemyState.Chase));
        static bool AllowsSpitter(EnemyState from, EnemyState to) => AllowsWalker(from, to) || Pair(from, to,
            (EnemyState.Notice, EnemyState.Telegraph), (EnemyState.Telegraph, EnemyState.Attack),
            (EnemyState.Telegraph, EnemyState.Recover), (EnemyState.Attack, EnemyState.Recover),
            (EnemyState.Recover, EnemyState.Notice),
            (EnemyState.Notice, EnemyState.Flee), (EnemyState.Chase, EnemyState.Flee),
            (EnemyState.Recover, EnemyState.Flee),
            (EnemyState.Flee, EnemyState.Blink), (EnemyState.Flee, EnemyState.Telegraph),
            (EnemyState.Flee, EnemyState.Notice), (EnemyState.Blink, EnemyState.Flee),
            (EnemyState.Blink, EnemyState.Notice), (EnemyState.Blink, EnemyState.Telegraph));

        static bool Pair(EnemyState from, EnemyState to, params (EnemyState, EnemyState)[] pairs)
        {
            foreach (var pair in pairs) if (pair.Item1 == from && pair.Item2 == to) return true;
            return false;
        }
    }
}
