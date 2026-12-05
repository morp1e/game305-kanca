using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Enemies
{
    /// <summary>Saldırı havuzunu ağırlıklı jetonlarla ve FIFO bekleme sırasıyla yönetir.</summary>
    public static class EnemyAttackCoordinator
    {
        const int DefaultCapacity = 2;
        sealed class Entry
        {
            public object Owner;
            public int Cost;
            public Entry(object owner, int cost) { Owner = owner; Cost = Mathf.Max(1, cost); }
        }

        static readonly List<Entry> activeOwners = new List<Entry>();
        static readonly List<Entry> waitingOwners = new List<Entry>();
        static int capacity = DefaultCapacity;

        public static int MaxAttackers
        {
            get => capacity;
            set
            {
                capacity = Mathf.Max(1, value);
                while (ActiveCost > capacity)
                {
                    int newestIndex = activeOwners.Count - 1;
                    Entry revoked = activeOwners[newestIndex];
                    activeOwners.RemoveAt(newestIndex);
                    if (revoked.Owner is EnemyBrain brain) brain.HandleAttackTokenRevoked();
                }
            }
        }

        public static int ActiveCount => ActiveCost;
        public static int ActiveCost => SumCost(activeOwners);
        public static int WaitingCount => waitingOwners.Count;
        public static bool TryAcquire(object owner) => TryAcquire(owner, 1);

        public static bool TryAcquire(object owner, int cost)
        {
            if (owner == null) return false;
            cost = Mathf.Max(1, cost);
            int activeIndex = IndexOf(activeOwners, owner);
            if (activeIndex >= 0) return true;

            int waitingIndex = IndexOf(waitingOwners, owner);
            if (waitingIndex < 0 && waitingOwners.Count > 0)
            {
                waitingOwners.Add(new Entry(owner, cost));
                return false;
            }
            if (waitingIndex > 0) return false;
            if (!EnemyMath.CanGrantAttackToken(ActiveCost, cost, capacity, waitingIndex, waitingOwners.Count))
            {
                if (waitingIndex < 0) waitingOwners.Add(new Entry(owner, cost));
                return false;
            }
            if (waitingIndex == 0) waitingOwners.RemoveAt(0);
            activeOwners.Add(new Entry(owner, cost));
            return true;
        }

        public static bool Release(object owner)
        {
            if (owner == null) return false;
            bool released = Remove(activeOwners, owner);
            released |= Remove(waitingOwners, owner);
            return released;
        }

        /// <summary>Test ve uygulama başlangıcı için bütün bekleyen ve etkin jetonları temizle.</summary>
        public static void Reset()
        {
            activeOwners.Clear();
            waitingOwners.Clear();
            capacity = DefaultCapacity;
        }

        static void Initialize()
        {
            Reset();
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnSubsystemRegistration() => Initialize();

        static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            activeOwners.Clear();
            waitingOwners.Clear();
        }

        static int SumCost(List<Entry> entries)
        {
            int sum = 0;
            foreach (Entry entry in entries) sum += entry.Cost;
            return sum;
        }

        static int IndexOf(List<Entry> entries, object owner)
        {
            for (int i = 0; i < entries.Count; i++)
                if (ReferenceEquals(entries[i].Owner, owner)) return i;
            return -1;
        }

        static bool Remove(List<Entry> entries, object owner)
        {
            int index = IndexOf(entries, owner);
            if (index < 0) return false;
            entries.RemoveAt(index);
            return true;
        }
    }
}
