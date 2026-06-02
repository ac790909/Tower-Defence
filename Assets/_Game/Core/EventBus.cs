using System;
using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense.Core
{
    public static class EventBus
    {
        private static readonly Dictionary<Type, Delegate> events = new Dictionary<Type, Delegate>();
        private static readonly object lockObj = new object();

        public static void Subscribe<T>(Action<T> handler) where T : struct
        {
            Type type = typeof(T);
            lock (lockObj)
            {
                if (events.TryGetValue(type, out var existing))
                {
                    // Prevent duplicate subscriptions (MonoBehaviour re-enable scenario)
                    foreach (var d in existing.GetInvocationList())
                    {
                        if (d.Equals(handler))
                            return;
                    }
                    events[type] = Delegate.Combine(existing, handler);
                }
                else
                {
                    events[type] = handler;
                }
            }
        }

        public static void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            Type type = typeof(T);
            lock (lockObj)
            {
                if (events.TryGetValue(type, out var existing))
                {
                    events[type] = Delegate.Remove(existing, handler);
                    if (events[type] == null)
                        events.Remove(type);
                }
            }
        }

        public static void Publish<T>(T eventData) where T : struct
        {
            Type type = typeof(T);
            Delegate handler;
            lock (lockObj)
            {
                if (!events.TryGetValue(type, out handler))
                    return;
            }

            try
            {
                (handler as Action<T>)?.Invoke(eventData);
            }
            catch (MissingReferenceException)
            {
                // Subscriber was destroyed between read-lock release and invocation
                Debug.LogWarning($"[EventBus] Subscriber destroyed before publish for {typeof(T).Name}");
            }
        }

        public static void Clear()
        {
            lock (lockObj)
            {
                events.Clear();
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
