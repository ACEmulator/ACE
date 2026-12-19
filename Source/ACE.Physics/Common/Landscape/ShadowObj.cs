namespace ACE.Physics.Common
{
    /// <summary>
    /// The entry of an object in one of the cells it reaches into.
    /// </summary>
    public sealed class ShadowObj
    {
        public readonly PhysicsObj PhysicsObj;
        public ObjCell Cell;

        public ShadowObj(PhysicsObj physicsObj, ObjCell cell)
        {
            PhysicsObj = physicsObj;
            Cell = cell;
        }
    }
}
