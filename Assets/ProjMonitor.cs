using UnityEngine;
using System.Collections.Generic;
using System.Text;

public class ProjMonitor : MonoBehaviour
{
    private Dictionary<int, string> _states = new Dictionary<int, string>();
    private float _timer;

    private void Start()
    {
        Debug.Log("[ProjMonitor] Active - projectile tracking every 1s");
    }

    private void Update()
    {
        _timer += Time.deltaTime;
        if (_timer < 1f) return;
        _timer = 0f;

        StringBuilder sb = new StringBuilder();
        var gos = FindObjectsOfType<GameObject>();
        foreach (var go in gos)
        {
            if (!go.name.Contains("Projectile")) continue;
            var comp = go.GetComponent("ProjectileBase");
            if (comp == null) continue;

            var tf = comp.GetType().GetField("target", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var target = tf?.GetValue(comp) as Transform;
            var hf = comp.GetType().GetField("hasHit", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            bool hit = hf != null ? (bool)hf.GetValue(comp) : false;

            if (hit) continue;

            int id = go.GetInstanceID();
            Vector3 p = go.transform.position;

            if (target != null)
            {
                float dist = Vector3.Distance(p, target.position);
                float hd = p.y - target.position.y;
                string state = $"({p.x:F1},{p.y:F1},{p.z:F1})->({target.position.x:F1},{target.position.y:F1},{target.position.z:F1}) d={dist:F2} h={hd:F2}";

                if (!_states.ContainsKey(id) || _states[id] != state)
                {
                    sb.AppendLine($"[P:{id}] {state}");
                    _states[id] = state;
                }
            }
            else if (!_states.ContainsKey(id) || _states[id] != "NO_TARGET")
            {
                sb.AppendLine($"[P:{id}] at ({p.x:F1},{p.y:F1},{p.z:F1}) NO_TARGET");
                _states[id] = "NO_TARGET";
            }
        }

        if (sb.Length > 0)
            Debug.Log(sb.ToString().TrimEnd());
    }
}
