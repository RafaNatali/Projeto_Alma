using UnityEngine;

namespace TesteFPS
{
    // Todas as peças e armas que existem. Fica em Resources para as duas cenas usarem a mesma lista.
    [CreateAssetMenu(menuName = "TesteFPS/Catálogo de itens", fileName = "CatalogoDeItens")]
    public class ItemCatalog : ScriptableObject
    {
        public PartData[] parts;
        public WeaponData[] weapons;
        [Tooltip("A arma com que todo mundo começa. É a primeira e não pode ser desmontada.")]
        public WeaponData starter;
        [Tooltip("Um desenho por habilidade dos mísseis, na ordem do enum MissileMode.")]
        public Sprite[] missileIcons;

        private static ItemCatalog instance;
        public static ItemCatalog Instance
        {
            get
            {
                if (instance == null) instance = Resources.Load<ItemCatalog>("CatalogoDeItens");
                return instance;
            }
        }

        public PartData Part(string id) => System.Array.Find(parts, part => part.id == id);
        public WeaponData Weapon(string id) => System.Array.Find(weapons, weapon => weapon.id == id);

        // Um item salvo por uma versão antiga pode não existir mais.
        public bool Exists(ItemInstance item) => item.weapon ? Weapon(item.id) != null : Part(item.id) != null;
        public string TitleOf(ItemInstance item) => item.weapon ? Weapon(item.id).title : Part(item.id).title;
        public Sprite IconOf(ItemInstance item) => item.weapon ? Weapon(item.id).icon : Part(item.id).icon;
    }
}
