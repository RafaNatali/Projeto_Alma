using UnityEngine;

namespace TesteFPS
{
    public enum UpgradeKind { Calibre, Cadencia, Radiador, Perfuracao, Marcacao, Ogiva, Capacitor, Propulsor, Coletor, Blindagem, Torreta }

    // Uma carta. O que cada tipo faz com os valores está no RunProgress.
    [CreateAssetMenu(menuName = "TesteFPS/Upgrade", fileName = "Upgrade")]
    public class UpgradeData : ScriptableObject
    {
        public UpgradeKind kind;
        public string title;
        [TextArea] public string description;
        public Sprite icon;
        public int maxLevel = 5;
        [Tooltip("Primeiro valor, por nível. 0,15 = 15%.")]
        public float amount = 0.15f;
        [Tooltip("Segundo valor, por nível, se houver.")]
        public float amount2;
        [Tooltip("Chance de aparecer em relação às outras.")]
        public float weight = 1f;
    }
}
