namespace ACE.Physics.Common
{
    /// <summary>
    /// How much a character can carry, and what its load does to it.
    /// </summary>
    public static class EncumbranceSystem
    {
        /// <summary>
        /// The burden a character carries without penalty: 150 for each point of strength, and 30 more for each of at most five
        /// augmentations.
        /// </summary>
        public static int EncumbranceCapacity(int strength, int numAugs)
        {
            if (strength <= 0)
                return 0;

            var bonusBurden = 30 * numAugs;

            if (bonusBurden < 0)
                return 150 * strength;

            if (bonusBurden > 150)
                bonusBurden = 150;

            return 150 * strength + strength * bonusBurden;
        }

        /// <summary>
        /// The load as a part of the capacity: 1 is the most that is carried without penalty. Without a capacity it is 3.
        /// </summary>
        public static float GetBurden(int capacity, int encumbrance)
        {
            if (capacity <= 0)
                return 3.0f;

            if (encumbrance < 0)
                return 0.0f;

            return (float)encumbrance / capacity;
        }

        /// <summary>
        /// What a load leaves of a character's speed: all of it up to a load of 1, nothing from a load of 2.
        /// </summary>
        public static float GetBurdenMod(float burden)
        {
            if (burden < 1.0f)
                return 1.0f;

            if (burden < 2.0f)
                return 2.0f - burden;

            return 0.0f;
        }
    }
}
