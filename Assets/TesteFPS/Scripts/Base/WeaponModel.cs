using UnityEngine;

namespace TesteFPS
{
    // Troca o modelo da arma na mão do mecha ou no cockpit. O rifle padrão é o que já estava na cena.
    public class WeaponModel : MonoBehaviour
    {
        [SerializeField] private GameObject standard;
        [Tooltip("Ponta do cano: anda para a ponta da arma nova.")]
        [SerializeField] private Transform muzzle;
        [Tooltip("Brilho do calor. Vazio no menu.")]
        [SerializeField] private WeaponView view;
        [SerializeField] private Material[] rarityMaterials;
        [Tooltip("Tamanho e lugar da arma nova em relação a este objeto.")]
        [SerializeField] private float size = 1f;
        [SerializeField] private bool cockpit;
        [SerializeField] private Vector3 offset = new Vector3(0f, -0.105f, -0.255f);

        private GameObject current;
        private Vector3 standardMuzzle;
        private bool ready;

        private void Start()
        {
            // No cockpit ninguém manda: ele mesmo veste a arma equipada.
            if (!ready) Show(GameSession.InTraining ? null : SaveSystem.Current.Weapon);
        }

        public void Show(ItemInstance item)
        {
            if (!ready && muzzle != null) standardMuzzle = muzzle.localPosition;
            ready = true;
            if (current != null) Destroy(current);
            current = null;
            bool useStandard = item == null || item.id == ItemCatalog.Instance.starter.id;
            standard.SetActive(useStandard);
            if (useStandard)
            {
                if (muzzle != null) muzzle.localPosition = standardMuzzle;
                if (view != null) view.SetRenderers(standard.GetComponentsInChildren<Renderer>(true));
                return;
            }

            WeaponData weapon = ItemCatalog.Instance.Weapon(item.id);
            float scale = cockpit ? size * weapon.cockpitScale : size;
            current = Instantiate(weapon.model, transform);
            current.transform.localPosition = offset * scale;
            current.transform.localRotation = Quaternion.identity;
            current.transform.localScale = Vector3.one * scale;
            Renderer[] renderers = current.GetComponentsInChildren<Renderer>();
            foreach (Renderer r in renderers)
            {
                r.sharedMaterial = rarityMaterials[(int)item.rarity];
                r.gameObject.layer = gameObject.layer;
                if (!cockpit) r.renderingLayerMask |= FilmFeature.ActorLayer; // ganha o contorno
                r.shadowCastingMode = standard.GetComponentInChildren<Renderer>(true).shadowCastingMode;
            }
            if (muzzle != null)
                foreach (Transform child in current.GetComponentsInChildren<Transform>())
                    if (child.name == "Cano") muzzle.position = child.position;
            if (view != null) view.SetRenderers(renderers);
        }
    }
}
