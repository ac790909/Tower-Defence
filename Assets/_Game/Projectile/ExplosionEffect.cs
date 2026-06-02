using System.Collections;
using UnityEngine;

namespace TowerDefense.Projectile
{
    public class ExplosionEffect : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private float lifetime = 1f;
        [SerializeField] private AnimationCurve scaleCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        [SerializeField] private AnimationCurve alphaCurve = AnimationCurve.EaseInOut(0, 1, 1, 0);

        [Header("References")]
        [SerializeField] private ParticleSystem particleEffect;
        [SerializeField] private Light flashLight;
        [SerializeField] private Renderer[] renderers;

        private MaterialPropertyBlock propBlock;
        private Color baseColor;

        private void Start()
        {
            propBlock = new MaterialPropertyBlock();
            if (renderers.Length > 0)
                baseColor = renderers[0].sharedMaterial.color;
            StartCoroutine(AnimateExplosion());
        }

        private IEnumerator AnimateExplosion()
        {
            float elapsed = 0f;
            Vector3 startScale = Vector3.one * 0.1f;
            Vector3 targetScale = Vector3.one;

            while (elapsed < lifetime)
            {
                float t = elapsed / lifetime;
                float scale = scaleCurve.Evaluate(t);
                float alpha = alphaCurve.Evaluate(t);

                transform.localScale = startScale + (targetScale - startScale) * scale;

                foreach (var r in renderers)
                {
                    if (r == null) continue;
                    r.GetPropertyBlock(propBlock);
                    Color color = baseColor;
                    color.a = alpha;
                    propBlock.SetColor("_Color", color);
                    r.SetPropertyBlock(propBlock);
                }

                if (flashLight != null)
                    flashLight.intensity = alpha * 2f;

                elapsed += Time.deltaTime;
                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
