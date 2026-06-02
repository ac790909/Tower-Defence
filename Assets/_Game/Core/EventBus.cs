using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace TowerDefense.Core
{
    public static class EventBus
    {
        private static readonly Dictionary<Type, Delegate> events = new Dictionary<Type, Delegate>();
        private static readonly ReaderWriterLockSlim rwLock = new ReaderWriterLockSlim();

        public static void Subscribe<T>(Action<T> handler) where T : struct
        {
            Type type = typeof(T);
            rwLock.EnterWriteLock();
            try
            {
                if (events.ContainsKey(type))
                    events[type] = Delegate.Combine(events[type], handler);
                else
                    events[type] = handler;
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        public static void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            Type type = typeof(T);
            rwLock.EnterWriteLock();
            try
            {
                if (events.ContainsKey(type))
                {
                    events[type] = Delegate.Remove(events[type], handler);
                    if (events[type] == null)
                        events.Remove(type);
                }
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        public static void Publish<T>(T eventData) where T : struct
        {
            Type type = typeof(T);
            Delegate handler;
            rwLock.EnterReadLock();
            try
            {
                if (!events.TryGetValue(type, out handler))
                    return;
            }
            finally
            {
                rwLock.ExitReadLock();
            }

            (handler as Action<T>)?.Invoke(eventData);
        }

        public static void Clear()
        {
            rwLock.EnterWriteLock();
            try
            {
                events.Clear();
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }
    }

    // --- Event Definitions ---
    public struct GoldChangedEvent { public int CurrentGold; public int Delta; }
    public struct CrystalChangedEvent { public int CurrentCrystal; public int Delta; }
    public struct LivesChangedEvent { public int CurrentLives; public int Delta; }
    public struct WaveChangedEvent { public int CurrentWave; public int TotalWaves; }
    public struct WaveStartedEvent { public int WaveNumber; }
    public struct WaveCompletedEvent { public int WaveNumber; }
    public struct EnemyKilledEvent { public int GoldReward; public Vector3 Position; }
    public struct EnemyReachedBaseEvent { public int Damage; }
    public struct TowerSelectedEvent { public GameObject Tower; }
    public struct TowerDeselectedEvent { }
    public struct TowerPlacedEvent { public GameObject Tower; public int Cost; }
    public struct TowerSoldEvent { public GameObject Tower; public int Refund; }
    public struct TowerUpgradedEvent { public GameObject Tower; public int Cost; public int NewLevel; }
    public struct GameStateChangedEvent { public GameState NewState; public GameState PreviousState; }
    public struct LevelSelectedEvent { public int LevelIndex; }
    public struct LevelCompletedEvent { public int LevelIndex; public int Stars; }
    public struct GameSpeedChangedEvent { public float Speed; }
    public struct TutorialStepEvent { public int StepIndex; }
    public struct TutorialCompletedEvent { }
}
