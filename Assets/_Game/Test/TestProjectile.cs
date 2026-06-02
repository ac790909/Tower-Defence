using System.Collections;
using System.Reflection;
using UnityEngine;
using TowerDefense.Projectile;
using TowerDefense.Enemy;

namespace TowerDefense.Test
{
    public class TestProjectile : MonoBehaviour
    {
        private void Start()
        {
            StartCoroutine(RunProjectileTests());
        }

        private IEnumerator RunProjectileTests()
        {
            Debug.Log("=== TestProjectile: Starting Projectile Subsystem Tests ===");

            yield return Test01_CreateProjectile();
            yield return new WaitForSeconds(0.3f);

            yield return Test02_ProjectileTracking();
            yield return new WaitForSeconds(0.3f);

            yield return Test03_CollisionDamage();
            yield return new WaitForSeconds(0.3f);

            yield return Test04_AutoDestroyTimeout();
            yield return new WaitForSeconds(0.5f);

            Debug.Log("=== TestProjectile: All Tests Completed ===");
        }

        private IEnumerator Test01_CreateProjectile()
        {
            Debug.Log("--- Test 1: Create ProjectileBase ---");
            bool passed = false;
            GameObject projGO = null;
            GameObject targetGO = null;

            try
            {
                projGO = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                projGO.name = "TestProj";
                projGO.transform.position = Vector3.zero;

                var proj = projGO.AddComponent<ProjectileBase>();

                targetGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
                targetGO.name = "TestTarget";
                targetGO.transform.position = new Vector3(10f, 0, 0);
                targetGO.AddComponent<EnemyBase>();

                proj.Initialize(target: targetGO.transform, damage: 10, speed: 5f);
                passed = proj != null && proj.isActiveAndEnabled;
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[FAIL] Test 1: {ex.Message}");
            }

            yield return null;

            if (passed)
                Debug.Log("[PASS] Test 1: ProjectileBase created and initialized");
            else
                Debug.Log("[FAIL] Test 1: ProjectileBase creation failed");

            if (projGO != null) Destroy(projGO);
            if (targetGO != null) Destroy(targetGO);
        }

        private IEnumerator Test02_ProjectileTracking()
        {
            Debug.Log("--- Test 2: Tracking ---");
            bool passed = false;
            GameObject projGO = null;
            GameObject targetGO = null;
            Vector3 startPos = Vector3.zero;
            Vector3 targetPos = new Vector3(10f, 0, 0);

            try
            {
                projGO = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                projGO.name = "TestProj";
                projGO.transform.position = startPos;

                var proj = projGO.AddComponent<ProjectileBase>();

                targetGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
                targetGO.name = "TestTarget";
                targetGO.transform.position = targetPos;
                targetGO.AddComponent<EnemyBase>();

                proj.Initialize(target: targetGO.transform, damage: 10, speed: 5f);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[FAIL] Test 2 setup: {ex.Message}");
            }

            // Wait for tracking (outside try-catch)
            if (projGO != null)
            {
                float elapsed = 0f;
                while (elapsed < 0.5f)
                {
                    yield return null;
                    elapsed += Time.deltaTime;
                    if (projGO == null) break;
                }
            }
            else
            {
                yield return null;
            }

            // Check results
            if (projGO != null)
            {
                Vector3 newPos = projGO.transform.position;
                float distMoved = Vector3.Distance(newPos, startPos);
                float dirDot = Vector3.Dot((newPos - startPos).normalized, (targetPos - startPos).normalized);
                passed = distMoved > 0.01f && dirDot > 0.9f;
                Debug.Log(passed
                    ? $"[PASS] Test 2: Moved {distMoved:F2} toward target"
                    : $"[FAIL] Test 2: Moved {distMoved:F2} dot={dirDot:F2}");
            }
            else
            {
                Debug.Log("[INFO] Test 2: Projectile destroyed during tracking");
                passed = true;
            }

            if (projGO != null) Destroy(projGO);
            if (targetGO != null) Destroy(targetGO);
        }

        private IEnumerator Test03_CollisionDamage()
        {
            Debug.Log("--- Test 3: Collision Damage ---");
            bool passed = false;
            GameObject projGO = null;
            GameObject targetGO = null;

            try
            {
                projGO = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                projGO.name = "TestProj";
                projGO.transform.position = new Vector3(4.4f, 0, 0);

                var proj = projGO.AddComponent<ProjectileBase>();

                targetGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
                targetGO.name = "TestTarget";
                targetGO.transform.position = new Vector3(5f, 0, 0);
                targetGO.AddComponent<EnemyBase>();

                proj.Initialize(target: targetGO.transform, damage: 999, speed: 10f);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[FAIL] Test 3 setup: {ex.Message}");
            }

            // Wait for impact (outside try-catch)
            if (projGO != null)
            {
                int frames = 60;
                while (frames > 0)
                {
                    yield return null;
                    frames--;
                    if (projGO == null) break;
                }
            }
            else
            {
                yield return null;
            }

            bool targetDead = targetGO == null;
            bool projDead = projGO == null;
            passed = targetDead && projDead;
            Debug.Log(passed
                ? "[PASS] Test 3: Collision triggered TakeDamage -> target destroyed"
                : targetDead ? "[INFO] Test 3: Target destroyed, projectile alive (pierce?)"
                : "[FAIL] Test 3: Target was NOT destroyed");

            if (projGO != null) Destroy(projGO);
            if (targetGO != null) Destroy(targetGO);
        }

        private IEnumerator Test04_AutoDestroyTimeout()
        {
            Debug.Log("--- Test 4: Auto-Destroy Timeout ---");
            bool passed = false;
            GameObject projGO = null;
            GameObject targetGO = null;

            try
            {
                projGO = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                projGO.name = "TestProj";
                projGO.transform.position = Vector3.zero;

                var proj = projGO.AddComponent<ProjectileBase>();

                targetGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
                targetGO.name = "TestTarget";
                targetGO.transform.position = new Vector3(1000f, 0, 0);
                targetGO.AddComponent<EnemyBase>();

                var lifetimeField = typeof(ProjectileBase)
                    .GetField("lifetime", BindingFlags.NonPublic | BindingFlags.Instance);
                if (lifetimeField != null)
                    lifetimeField.SetValue(proj, 0.5f);

                proj.Initialize(target: targetGO.transform, damage: 10, speed: 2f);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[FAIL] Test 4 setup: {ex.Message}");
            }

            // Wait for timeout (outside try-catch)
            bool destroyed = false;
            if (projGO != null)
            {
                float timer = 0f;
                while (timer < 7f)
                {
                    yield return new WaitForSeconds(0.2f);
                    timer += 0.2f;
                    if (projGO == null) { destroyed = true; break; }
                }
            }
            else
            {
                yield return null;
            }

            passed = destroyed;
            Debug.Log(passed ? "[PASS] Test 4: Auto-destroyed by timeout" : "[FAIL] Test 4: Still alive after 7s");

            if (projGO != null) Destroy(projGO);
            if (targetGO != null) Destroy(targetGO);
        }
    }
}
