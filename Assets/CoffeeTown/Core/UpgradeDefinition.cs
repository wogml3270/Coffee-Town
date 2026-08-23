using System;

namespace CoffeeTown.Core
{
    [Serializable]
    public sealed class UpgradeDefinition
    {
        public string id;
        public string station_id;
        public string name;
        public string description;
        public string effect_type;
        public float effect_value;
        public int max_level;
        public int base_cost;
        public float cost_multiplier;
        public int unlock_level;
    }
}
