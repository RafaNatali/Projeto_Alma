using System.Collections.Generic;
using UnityEngine;

namespace TesteFPS
{
    // Veste no mecha as peças equipadas. A peça padrão de um espaço some quando outra entra.
    // Usado na partida, na tela inicial e no Hangar.
    [DefaultExecutionOrder(-20)]
    public class MechaBody : MonoBehaviour
    {
        [Tooltip("Partes do mecha original, na ordem Sensores, Núcleo, Asas, Pernas.")]
        [SerializeField] private Renderer[] standardParts;
        [Tooltip("Raiz do esqueleto: as peças se prendem nos ossos dela, pelo nome.")]
        [SerializeField] private Transform skeleton;
        [Tooltip("Material das peças: comum, incomum, raro e lendário.")]
        [SerializeField] private Material[] rarityMaterials;
        [Tooltip("Arma na mão. No menu também.")]
        [SerializeField] private WeaponModel weapon;

        private readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
        private readonly List<GameObject>[] worn = { new List<GameObject>(), new List<GameObject>(), new List<GameObject>(), new List<GameObject>() };

        private void Awake()
        {
            foreach (Transform bone in skeleton.GetComponentsInChildren<Transform>(true)) if (!bones.ContainsKey(bone.name)) bones.Add(bone.name, bone);
            Show();
        }

        // preview: mostra como ficaria com este item, sem equipar.
        public void Show(ItemInstance preview = null)
        {
            SaveData save = SaveSystem.Current;
            for (int i = 0; i < standardParts.Length; i++)
            {
                ItemInstance item = save.Part((PartSlot)i);
                if (preview != null && !preview.weapon && ItemCatalog.Instance.Part(preview.id).slot == (PartSlot)i) item = preview;
                Wear(i, item);
            }
            if (weapon != null) weapon.Show(preview != null && preview.weapon ? preview : GameSession.InTraining ? null : save.Weapon);
        }

        private void Wear(int slot, ItemInstance item)
        {
            foreach (GameObject piece in worn[slot]) Destroy(piece);
            worn[slot].Clear();
            standardParts[slot].enabled = item == null;
            if (item == null) return;
            GameObject model = ItemCatalog.Instance.Part(item.id).model;
            foreach (Transform source in model.transform)
            {
                GameObject piece = Instantiate(source.gameObject, bones[source.name]);
                piece.transform.localPosition = Vector3.zero;
                piece.transform.localRotation = Quaternion.identity;
                piece.transform.localScale = Vector3.one;
                Renderer look = piece.GetComponent<Renderer>();
                look.sharedMaterial = rarityMaterials[(int)item.rarity];
                look.renderingLayerMask |= FilmFeature.ActorLayer; // ganha o contorno
                worn[slot].Add(piece);
            }
        }
    }
}
