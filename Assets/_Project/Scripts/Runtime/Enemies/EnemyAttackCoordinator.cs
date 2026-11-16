using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Enemies
{
    /// <summary>Saldırı fazındaki düşman sayısını ve bekleme sırasını sahne genelinde yönetir.</summary>
    public static class EnemyAttackCoordinator
    {
        const int DefaultMaxAttackers = 2;
        static readonly List<object> activeOwners = new List<object>();
        static readonly List<object> waitingOwners = new List<object>();
        static int maxAttackers = DefaultMaxAttackers;

        public static int MaxAttackers
        {
            get => maxAttackers;
            set
            {
                maxAttackers = Mathf.Max(1, value);
                while (activeOwners.Count > maxAttackers)
                {
                    int newestIndex = activeOwners.Count - 1;
                    object revokedOwner = activeOwners[newestIndex];
                    activeOwners.RemoveAt(newestIndex);
                    if (revokedOwner is EnemyBrain brain)
                        brain.HandleAttackTokenRevoked();
                }
            }
        }

        public static int ActiveCount => activeOwners.Count;
        public static int WaitingCount => waitingOwners.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Initialize()
        {
            Reset();
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        public static bool TryAcquire(object owner)
        {
            if (owner == null) return false;
            if (Contains(activeOwners, owner)) return true;

            int waitingIndex = IndexOf(waitingOwners, owner);
            if (!EnemyMath.CanGrantAttackToken(activeOwners.Count, maxAttackers, waitingIndex, waitingOwners.Count))
            {
                if (waitingIndex < 0) waitingOwners.Add(owner);
                return false;
            }

            if (waitingIndex == 0) waitingOwners.RemoveAt(0);
            activeOwners.Add(owner);
            return true;
        }

        public static bool Release(object owner)
        {
            if (owner == null) return false;
            bool released = Remove(activeOwners, owner);
            released |= Remove(waitingOwners, owner);
            return released;
        }

        /// <summary>Test ve uygulama başlangıcı için bütün bekleyen ve etkin tokenları temizler.</summary>
        public static void Reset()
        {
            activeOwners.Clear();
            waitingOwners.Clear();
            maxAttackers = DefaultMaxAttackers;
        }

        static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            activeOwners.Clear();
            waitingOwners.Clear();
        }

        static bool Contains(List<object> owners, object owner) => IndexOf(owners, owner) >= 0;

        static int IndexOf(List<object> owners, object owner)
        {
            for (int i = 0; i < owners.Count; i++)
            {
                if (ReferenceEquals(owners[i], owner)) return i;
            }
            return -1;
        }

        static bool Remove(List<object> owners, object owner)
        {
            int index = IndexOf(owners, owner);
            if (index < 0) return false;
            owners.RemoveAt(index);
            return true;
        }
    }
}
