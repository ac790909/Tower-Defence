using UnityEngine;
using System.Collections;

namespace TowerDefense.UI.Codex
{
    /// <summary>场景启动时自动打开图鉴（运行时组件）</summary>
    public class CodexAutoOpener : MonoBehaviour
    {
        private void Start()
        {
            StartCoroutine(DelayedOpen());
        }

        private IEnumerator DelayedOpen()
        {
            yield return null;
            var cp = GetComponent<CodexPanel>();
            if (cp != null)
            {
                Debug.Log("[CodexAutoOpener] Opening codex...");
                cp.Show();
            }
        }
    }
}
