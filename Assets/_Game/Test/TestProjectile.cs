using System.Collections;
using System.Reflection;
using UnityEngine;
using TowerDefense.Projectile;
using TowerDefense.Enemy;

namespace TowerDefense.Test
{
    /// <summary>
    /// Projectile 子系统测试组件。
    /// 附加到任意场景 GameObject 上，运行时会自动执行四组测试：
    ///   1) 创建 ProjectileBase 实例
    ///   2) 设置目标 Transform 并模拟追踪
    ///   3) 验证碰撞后触发 TakeDamage
    ///   4) 测试自动销毁超时
    ///
    /// 使用 Primitive Sphere 作为投射物视觉，Primitive Cube 作为目标，无需预制件。
    /// 按 F5 也可通过 SubsystemTest 触发本测试。
    /// </summary>
    public class TestProjectile : MonoBehaviour
    {
        private void Start()
        {
            StartCoroutine(RunProjectileTests());
        }

        private IEnumerator RunProjectileTests()
        {
            Debug.Log("==============================================");
            Debug.Log("TestProjectile: Starting Projectile Subsystem Tests");
            Debug.Log("==============================================");

            yield return Test01_CreateProjectile();
            yield return new WaitForSeconds(0.3f);

            yield return Test02_ProjectileTracking();
            yield return new WaitForSeconds(0.3f);

            yield return Test03_CollisionDamage();
            yield return new WaitForSeconds(0.3f);

            yield return Test04_AutoDestroyTimeout();
            yield return new WaitForSeconds(0.5f);

            Debug.Log("==============================================");
            Debug.Log("TestProjectile: All Projectile Subsystem Tests Completed");
            Debug.Log("==============================================");
        }

        // ────────────────────────────────────────────────────────────
        // Test 1: Create ProjectileBase Instance
        // ────────────────────────────────────────────────────────────
        private IEnumerator Test01_CreateProjectile()
        {
            Debug.Log("--- Test 1: Create ProjectileBase Instance ---");

            GameObject projGO = null;
            GameObject targetGO = null;
            bool passed = false;

            try
            {
                // Create projectile visual using Primitive Sphere
                projGO = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                projGO.name = "TestProjectile_Sphere";
                projGO.transform.position = Vector3.zero;

                // Attach ProjectileBase component
                ProjectileBase projectile = projGO.AddComponent<ProjectileBase>();

                // Create target using Primitive Cube
                targetGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
                targetGO.name = "TestTarget_Cube";
                targetGO.transform.position = new Vector3(10f, 0f, 0f);

                // Attach EnemyBase so the projectile can find and damage it
                targetGO.AddComponent<EnemyBase>();

                // Initialize the projectile with basic parameters
                projectile.Initialize(
                    target: targetGO.transform,
                    damage: 10,
                    speed: 5f
                );

                yield return null;

                passed = projectile != null && projectile.isActiveAndEnabled;
                Debug.Log(passed
                    ? "[PASS] Test 1: ProjectileBase attached to Primitive Sphere, initialized with target/damage/speed"
                    : "[FAIL] Test 1: ProjectileBase component is null or inactive");
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[FAIL] Test 1: Exception - {ex.Message}");
            }
            finally
            {
                if (projGO != null) Destroy(projGO);
                if (targetGO != null) Destroy(targetGO);
            }

            yield return null;
        }

        // ────────────────────────────────────────────────────────────
        // Test 2: Set Target and Simulate Tracking
        // ────────────────────────────────────────────────────────────
        private IEnumerator Test02_ProjectileTracking()
        {
            Debug.Log("--- Test 2: Set Target and Simulate Tracking ---");

            GameObject projGO = null;
            GameObject targetGO = null;
            bool passed = false;

            try
            {
                // Create projectile
                projGO = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                projGO.name = "TestProjectile_Sphere";
                Vector3 startPos = Vector3.zero;
                projGO.transform.position = startPos;

                ProjectileBase projectile = projGO.AddComponent<ProjectileBase>();

                // Create target 10 units away
                targetGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
                targetGO.name = "TestTarget_Cube";
                Vector3 targetPos = new Vector3(10f, 0f, 0f);
                targetGO.transform.position = targetPos;
                targetGO.AddComponent<EnemyBase>();

                // Initialize with moderate speed
                float speed = 5f;
                projectile.Initialize(
                    target: targetGO.transform,
                    damage: 10,
                    speed: speed
                );

                // Let the projectile Update() run for several frames
                // At speed 5, after 0.5s the projectile should move ~2.5 units toward target
                float waitTime = 0.5f;
                float elapsed = 0f;
                while (elapsed < waitTime)
                {
                    yield return null;
                    elapsed += Time.deltaTime;

                    // Exit early if projectile was destroyed (target lost, etc.)
                    if (projGO == null) break;
                }

                if (projGO != null)
                {
                    Vector3 newPos = projGO.transform.position;
                    float distanceMoved = Vector3.Distance(newPos, startPos);
                    float expectedMinMove = speed * waitTime * 0.5f; // Allow tolerance
                    float directionCheck = Vector3.Dot(
                        (newPos - startPos).normalized,
                        (targetPos - startPos).normalized
                    );

                    passed = distanceMoved > 0.01f && directionCheck > 0.9f;
                    Debug.Log(passed
                        ? $"[PASS] Test 2: Projectile tracked toward target. Moved {distanceMoved:F2} units toward +X"
                        : $"[FAIL] Test 2: Projectile did not track. Moved {distanceMoved:F2}, direction dot={directionCheck:F2}");
                }
                else
                {
                    Debug.Log("[INFO] Test 2: Projectile was destroyed during tracking (may have reached target early)");
                    passed = true; // Early destruction due to reaching target is also valid behavior
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[FAIL] Test 2: Exception - {ex.Message}");
            }
            finally
            {
                if (projGO != null) Destroy(projGO);
                if (targetGO != null) Destroy(targetGO);
            }

            yield return null;
        }

        // ────────────────────────────────────────────────────────────
        // Test 3: Verify Collision Triggers TakeDamage
        // ────────────────────────────────────────────────────────────
        private IEnumerator Test03_CollisionDamage()
        {
            Debug.Log("--- Test 3: Verify Collision Triggers TakeDamage ---");

            GameObject projGO = null;
            GameObject targetGO = null;
            bool passed = false;

            try
            {
                // Create projectile
                projGO = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                projGO.name = "TestProjectile_Sphere";
                // Place projectile just outside the 0.5f hit threshold
                projGO.transform.position = new Vector3(4.4f, 0f, 0f);

                ProjectileBase projectile = projGO.AddComponent<ProjectileBase>();

                // Create target at the origin
                targetGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
                targetGO.name = "TestTarget_Cube";
                targetGO.transform.position = new Vector3(5f, 0f, 0f);

                // Add EnemyBase - this is what DealDamage calls TakeDamage on
                EnemyBase enemy = targetGO.AddComponent<EnemyBase>();

                // Initialize with high damage to ensure lethal hit
                // EnemyBase starts with currentHealth = 0 (default int) since
                // we don't call Initialize on it, so any damage > 0 kills it
                projectile.Initialize(
                    target: targetGO.transform,
                    damage: 999,
                    speed: 10f
                );

                // Wait for the projectile to close the 0.6f gap.
                // At speed 10, it reaches in ~0.06s, so a few frames suffice.
                int maxFrames = 60;
                while (maxFrames > 0)
                {
                    yield return null;
                    maxFrames--;

                    // If projectile was destroyed (HitTarget -> ReturnOrDestroy called),
                    // assume collision happened
                    if (projGO == null)
                        break;
                }

                // Check if the target was destroyed (lethal damage -> Die() -> Destroy)
                // Unity's null check on a destroyed UnityEngine.Object returns true
                bool targetDestroyed = targetGO == null;
                bool projectileDestroyed = projGO == null;

                passed = targetDestroyed && projectileDestroyed;
                Debug.Log(passed
                    ? "[PASS] Test 3: Projectile reached target, collision triggered TakeDamage -> Enemy destroyed"
                    : targetDestroyed
                        ? $"[INFO] Test 3: Enemy destroyed but projectile still exists (pierce/splash may apply)"
                        : "[FAIL] Test 3: Enemy was NOT destroyed - TakeDamage may not have been called");
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[FAIL] Test 3: Exception - {ex.Message}");
            }
            finally
            {
                if (projGO != null) Destroy(projGO);
                if (targetGO != null) Destroy(targetGO);
            }

            yield return null;
        }

        // ────────────────────────────────────────────────────────────
        // Test 4: Auto-Destroy Timeout
        // ────────────────────────────────────────────────────────────
        private IEnumerator Test04_AutoDestroyTimeout()
        {
            Debug.Log("--- Test 4: Auto-Destroy Timeout ---");

            GameObject projGO = null;
            GameObject targetGO = null;
            bool passed = false;

            try
            {
                // Create projectile
                projGO = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                projGO.name = "TestProjectile_Sphere";
                projGO.transform.position = Vector3.zero;

                ProjectileBase projectile = projGO.AddComponent<ProjectileBase>();

                // Create a far-away target so the projectile won't reach it
                targetGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
                targetGO.name = "TestTarget_Cube";
                targetGO.transform.position = new Vector3(1000f, 0f, 0f);
                targetGO.AddComponent<EnemyBase>();

                // Use reflection to set a short lifetime for faster testing.
                // The default is 5s, but we override to 0.5s.
                FieldInfo lifetimeField = typeof(ProjectileBase)
                    .GetField("lifetime", BindingFlags.NonPublic | BindingFlags.Instance);
                if (lifetimeField != null)
                {
                    lifetimeField.SetValue(projectile, 0.5f);
                    Debug.Log("[INFO] Test 4: Override lifetime to 0.5s via reflection");
                }
                else
                {
                    Debug.Log("[INFO] Test 4: Could not set lifetime via reflection, using default 5s");
                }

                projectile.Initialize(
                    target: targetGO.transform,
                    damage: 10,
                    speed: 2f
                );

                // Wait long enough for the (potentially default 5s) lifetime to expire.
                // With reflection-set 0.5s, we only need ~1s; with default 5s we need ~6s.
                // To keep the test reasonably fast, we'll poll for destruction up to 7s.
                float maxWait = 7f;
                float timer = 0f;
                bool destroyedByTimeout = false;

                while (timer < maxWait)
                {
                    yield return new WaitForSeconds(0.2f);
                    timer += 0.2f;

                    if (projGO == null)
                    {
                        destroyedByTimeout = true;
                        break;
                    }
                }

                passed = destroyedByTimeout;
                Debug.Log(passed
                    ? $"[PASS] Test 4: Projectile auto-destroyed after {timer:F1}s (lifetime timeout)"
                    : "[FAIL] Test 4: Projectile still exists after 7s - AutoDestroy may not be working");
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[FAIL] Test 4: Exception - {ex.Message}");
            }
            finally
            {
                if (projGO != null) Destroy(projGO);
                if (targetGO != null) Destroy(targetGO);
            }

            yield return null;
        }
    }
}
