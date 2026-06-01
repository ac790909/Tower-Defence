using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class enemyMove : MonoBehaviour
{
    [Header("路径点列表 (按顺序)")]
    public List<GameObject> waypoints;

    [Header("移动速度")]
    public float speed = 5f;

    private int currentIndex = 0;       // 当前目标点索引
    private bool isWaiting = false;     // 是否正在等待
    private Vector3 currentTarget;      // 当前目标位置

    private void Awake()
    {
        // 初始化第一个目标点
        if (waypoints != null && waypoints.Count > 0)
        {
            currentTarget = waypoints[0].transform.position;
        }
    }
    public void Init()
    {
        currentIndex = 0;
        currentTarget = waypoints[0].transform.position;
    }
    private void Update()
    {
        // 如果正在等待、没有路径点、或已走完所有点，则不移动
        if (isWaiting || waypoints == null || waypoints.Count == 0 || currentIndex >= waypoints.Count)
            return;
        Vector3 nextPos = Vector3.MoveTowards(transform.position, currentTarget, speed * Time.deltaTime);

        transform.position = nextPos;
        // 7. 检测是否到达目标点（距离阈值 0.05f）
        if (Vector3.Distance(transform.position, currentTarget) < 0.05f)
        {
            // 9. 获取等待时间
            wayPoints wp = waypoints[currentIndex].GetComponent<wayPoints>();
            float waitTime = (wp != null) ? wp.waitTime : 0f;
            // 10. 开始等待并准备下一个目标
            StartCoroutine(WaitAndMoveNext(waitTime));
        }
    }

    IEnumerator WaitAndMoveNext(float waitTime)
    {
        isWaiting = true;

        // 等待指定时间（若为0则等待一帧，避免死循环）
        if (waitTime > 0)
            yield return new WaitForSeconds(waitTime);
        else
            yield return null;  // 跳过一帧，保证状态更新

        isWaiting = false;
        currentIndex++;

        // 若还有下一个点，更新目标位置
        if (currentIndex < waypoints.Count)
        {
            currentTarget = waypoints[currentIndex].transform.position;
        }
        else
        {
            BaseHP.Instance.baseHP--;
            Destroy(gameObject);
        }
        // 否则停止移动（currentIndex >= Count 时 Update 中的判断会阻止移动）
    }
    private void OnDrawGizmos()
    {
        if (waypoints == null) return;

        Gizmos.color = Color.yellow;

        for (int i = 0; i < waypoints.Count; i++)
        {
            if (waypoints[i] == null) continue;

            Gizmos.DrawSphere(
                waypoints[i].transform.position,
                0.2f);

            if (i < waypoints.Count - 1)
            {
                Gizmos.DrawLine(
                    waypoints[i].transform.position,
                    waypoints[i + 1].transform.position);
            }
        }
    }
}
