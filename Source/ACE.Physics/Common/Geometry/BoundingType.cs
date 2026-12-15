namespace ACE.Physics.Common
{
    /// <summary>
    /// How much of something lies inside a cell.
    /// </summary>
    public enum BoundingType
    {
        Outside = 0x0,
        PartiallyInside = 0x1,
        EntirelyInside = 0x2
    }
}
