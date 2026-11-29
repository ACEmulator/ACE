namespace ACE.Networking.Common.Sequence
{
    public interface ISequence
    {
        byte[] NextBytes { get; }
        byte[] CurrentBytes { get; }
    }
}
