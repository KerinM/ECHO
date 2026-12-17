using UnityEngine;

namespace Echo.Portals
{
    /// <summary>Animación puramente visual: no modifica destino, colisiones ni activación.</summary>
    public class PortalVisualMotion : MonoBehaviour
    {
        [SerializeField] private Transform outerRunes;
        [SerializeField] private Transform innerRunes;
        [SerializeField] private Transform vortex;
        [SerializeField] private Renderer surface;
        private MaterialPropertyBlock properties;
        private void Awake()
        {
            if (outerRunes == null || innerRunes == null || vortex == null || surface == null)
            {
                Debug.LogError("PortalVisualMotion: faltan anillos o superficie.", this);
                enabled = false;
                return;
            }
            properties = new MaterialPropertyBlock();
        }
        private void Update()
        {
            outerRunes.localRotation = Quaternion.Euler(0f, 0f, Time.time * 7f);
            innerRunes.localRotation = Quaternion.Euler(0f, 0f, -Time.time * 13f);
            vortex.localRotation = Quaternion.Euler(0f, 0f, Time.time * 17f);
            surface.GetPropertyBlock(properties);
            properties.SetColor("_EmissionColor", new Color(0.015f, 0.16f, 0.22f) * (1f + 0.12f * Mathf.Sin(Time.time * 1.7f)));
            surface.SetPropertyBlock(properties);
        }
    }
}
