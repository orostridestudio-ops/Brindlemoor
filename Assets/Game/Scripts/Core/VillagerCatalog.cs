using UnityEngine;

namespace Gloomdelve
{
    /// <summary>The people of Brindlemoor (Villagers.All): who they are, what they say and what they sell. Kept in
    /// Resources so every script reads the same asset; the order is the order of their pictures and houses.</summary>
    [CreateAssetMenu(menuName = "Brindlemoor/Villager Catalog", fileName = "Villagers")]
    public class VillagerCatalog : ScriptableObject
    {
        public const string ResourceName = "Villagers";
        public VillagerDef[] villagers = new VillagerDef[0];
    }
}
