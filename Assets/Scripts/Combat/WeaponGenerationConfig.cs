using UnityEngine;

namespace ProjectHell
{
    [CreateAssetMenu(menuName = "HEAVENxHELL/Weapon Generation Config")]
    public sealed class WeaponGenerationConfig : ScriptableObject
    {
        [SerializeField] private WeaponGenerationSettings settings = new WeaponGenerationSettings();
        [SerializeField] private WeaponRarityWeights rarities = new WeaponRarityWeights();

        internal WeaponGenerationSettings Settings => settings ??= new WeaponGenerationSettings();
        internal WeaponRarityWeights Rarities => rarities ??= new WeaponRarityWeights();
    }
}
