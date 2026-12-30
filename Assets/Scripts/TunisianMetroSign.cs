using UnityEngine;

namespace SubwayRunner
{
    /// <summary>
    /// Assigns an authentic Tunisian Metro Léger (Transtu) line number and destination sign
    /// (LED front board, classic windshield number plaque, and side destination banners).
    /// Supports both random assignment on spawn and fixed showcase lines (e.g. Main Menu).
    /// </summary>
    public class TunisianMetroSign : MonoBehaviour
    {
        [Header("Sign Renderers")]
        public Renderer[] frontLedRenderers;
        public Renderer[] numberPlaqueRenderers;
        public Renderer[] sideBannerRenderers;

        [Header("Line Materials (1..6)")]
        public Material[] ledMaterials;
        public Material[] plaqueMaterials;
        public Material[] sideMaterials;

        [Tooltip("If >= 0, forces this specific line index (0=Line 1 ... 5=Line 6). Set -1 for random.")]
        public int fixedLineIndex = -1;

        private void Start()
        {
            if (fixedLineIndex >= 0)
                ApplyLine(fixedLineIndex);
            else
                ApplyRandomLine();
        }

        public void ApplyRandomLine()
        {
            if (ledMaterials == null || ledMaterials.Length == 0) return;
            int idx = Random.Range(0, ledMaterials.Length);
            ApplyLine(idx);
        }

        public void ApplyLine(int index)
        {
            if (ledMaterials != null && ledMaterials.Length > 0 && frontLedRenderers != null)
            {
                int i = Mathf.Clamp(index, 0, ledMaterials.Length - 1);
                Material mat = ledMaterials[i];
                if (mat != null)
                {
                    foreach (Renderer r in frontLedRenderers)
                        if (r != null) r.sharedMaterial = mat;
                }
            }

            if (plaqueMaterials != null && plaqueMaterials.Length > 0 && numberPlaqueRenderers != null)
            {
                int i = Mathf.Clamp(index, 0, plaqueMaterials.Length - 1);
                Material mat = plaqueMaterials[i];
                if (mat != null)
                {
                    foreach (Renderer r in numberPlaqueRenderers)
                        if (r != null) r.sharedMaterial = mat;
                }
            }

            if (sideMaterials != null && sideMaterials.Length > 0 && sideBannerRenderers != null)
            {
                int i = Mathf.Clamp(index, 0, sideMaterials.Length - 1);
                Material mat = sideMaterials[i];
                if (mat != null)
                {
                    foreach (Renderer r in sideBannerRenderers)
                        if (r != null) r.sharedMaterial = mat;
                }
            }
        }
    }
}
