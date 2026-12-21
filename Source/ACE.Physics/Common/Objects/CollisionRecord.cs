namespace ACE.Physics.Common
{
    /// <summary>
    /// An object that another object is touching: when it was last touched, and whether it could be passed through.
    /// </summary>
    public struct CollisionRecord
    {
        public double TouchedTime;
        public bool Ethereal;

        public CollisionRecord(double touchedTime, bool ethereal)
        {
            TouchedTime = touchedTime;
            Ethereal = ethereal;
        }
    }
}
