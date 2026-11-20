namespace Game.Core.Map;

public sealed class MapFormatException : Exception
{
    public MapFormatException(string message) : base(message) { }
    public MapFormatException(string message, Exception inner) : base(message, inner) { }
}
