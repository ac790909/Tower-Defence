using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CannonTower : TowerBase
{
    [Header("ÅÚËþ×¨Êô")]
    public GameObject cannonBallPrefab;  // ÅÚµ¯Ô¤ÖÆÌå
    public Transform firePoint;          // ·¢Éäµã
    public float explosionRange = 2f;    // ±¬Õ¨·¶Î§
    public float explosionDelay = 0.5f;  // ÅÚµ¯ÂäµØÑÓ³Ù

    protected override void Attack()
    {
        if (cannonBallPrefab == null || firePoint == null || targetEnemy == null) return;

        // Éú³ÉÅÚµ¯
        GameObject cannonBall = Instantiate(cannonBallPrefab, firePoint.position, Quaternion.identity);
        CannonBall cannonScript = cannonBall.GetComponent<CannonBall>();
        if (cannonScript != null)
        {
            cannonScript.SetExplosionParams(targetEnemy.position, baseDamage, explosionRange, explosionDelay);
        }

        // ³¯ÏòµÐÈË
        Vector3 dir = targetEnemy.position - transform.position;
        dir.y = 0;
        transform.rotation = Quaternion.LookRotation(dir);
    }

    // »æÖÆ±¬Õ¨·¶Î§Gizmos
    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();
        if (targetEnemy != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(targetEnemy.position, explosionRange);
        }
    }
}