/// <summary>
/// Interface for all manager classes in the game.
/// Provides a consistent lifecycle for initialization and status tracking.
/// </summary>
public interface IGameManager
{
    /// <summary> Gets the current initialization status of the manager. </summary>
    ManagerStatus status { get; }

    /// <summary>
    /// Triggers the manager's startup sequence.
    /// </summary>
    void Startup();
}