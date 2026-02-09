/// <summary>
/// Defines the possible initialization states of a game manager.
/// </summary>
public enum ManagerStatus {
    /// <summary> The manager is not active. </summary>
    Shutdown,
    /// <summary> The manager is currently in the process of starting up. </summary>
    Initializing,
    /// <summary> The manager has successfully finished initialization. </summary>
    Started
}