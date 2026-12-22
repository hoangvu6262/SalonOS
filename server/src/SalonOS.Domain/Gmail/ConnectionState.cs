namespace SalonOS.Domain.Gmail;

public enum ConnectionState { Authorizing, Active, Disabled, ReconnectRequired, Disconnected }
public enum ConnectionAction { Enable, Disable, Disconnect }
public enum RunState { Queued, Running, Completed, Failed, Stopped }
public enum MessageState { Pending, Parsed, NeedsReview, Ignored, Failed }

public static class ConnectionLifecycle
{
    public static ConnectionState? Transition(this ConnectionState state, ConnectionAction action) =>
        (state, action) switch
        {
            (ConnectionState.Disabled, ConnectionAction.Enable) => ConnectionState.Active,
            (ConnectionState.Active, ConnectionAction.Disable) => ConnectionState.Disabled,
            (ConnectionState.Active or ConnectionState.Disabled or ConnectionState.ReconnectRequired,
                ConnectionAction.Disconnect) => ConnectionState.Disconnected,
            _ => null
        };
}
