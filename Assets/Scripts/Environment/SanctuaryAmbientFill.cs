using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.World
{
    /// <summary>Low-cost diffuse fill follows the existing day/night ambient colors.</summary>
    public sealed class SanctuaryAmbientFill : MonoBehaviour
    {
        [SerializeField] private Light fillLight;
        private float nextRefresh;
        private SphericalHarmonicsL2 previous;
        private void OnEnable()
        {
            previous = RenderSettings.ambientProbe; nextRefresh = 0f;
            // Saved scenes made before the fill reference was added remain functional.
            if (fillLight == null)
            {
                Transform child = transform.Find("DiffuseSkyFill");
                if (child == null)
                {
                    var root = new GameObject("DiffuseSkyFill"); root.transform.SetParent(transform,false); child = root.transform;
                }
                fillLight = child.GetComponent<Light>();
                if (fillLight == null) fillLight = child.gameObject.AddComponent<Light>();
                fillLight.type = LightType.Directional; fillLight.shadows = LightShadows.None; fillLight.intensity = 0.4f;
            }
            fillLight.enabled = true;
        }
        private void LateUpdate()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + 0.5f;
            Color fill = (RenderSettings.ambientSkyColor * 0.35f + RenderSettings.ambientEquatorColor * 0.65f) * 0.45f;
            var probe = new SphericalHarmonicsL2();
            probe.AddAmbientLight(fill);
            RenderSettings.ambientProbe = probe;
            if (fillLight != null && RenderSettings.sun != null)
            {
                Light sun = RenderSettings.sun;
                fillLight.intensity = 0.18f + sun.intensity * 0.55f;
                fillLight.color = Color.Lerp(new Color(0.48f,0.56f,0.74f),RenderSettings.ambientSkyColor,0.4f);
                fillLight.transform.rotation = Quaternion.Euler(42f,sun.transform.eulerAngles.y+180f,0f);
            }
        }
        private void OnDisable()
        {
            RenderSettings.ambientProbe = previous;
            if (fillLight != null) fillLight.enabled = false;
        }
    }
}
