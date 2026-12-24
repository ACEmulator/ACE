namespace ACE.Physics.Common
{
    /// <summary>
    /// What the host of a world is. Most of the physics is the same for both. Where the retail client's code was changed for the server,
    /// the role says which of the two runs.
    /// </summary>
    public enum PhysicsRole
    {
        /// <summary>
        /// The world decides where things are: it keeps who sees whom (<see cref="ObjectMaint"/>), steps objects as ACE.Server does, and
        /// tells the host when a move ends.
        /// </summary>
        Server,

        /// <summary>
        /// The world follows a server: objects are stepped as the retail client steps them, and the ones far from the player's rest.
        /// </summary>
        Client,
    }
}
