using System;
using JaCa_Unity.Examples.Arcade.Scripts;
using UnityEngine;

/// <summary>
/// Unity body of a game table of the arcade (Java MultiPlayerGameArtifact: foosball, billiards), used by several
/// players together. Its QueueSocket has one use socket per seat, around the table: their number is sent to Java
/// as the seats of the artifact (multiPlayerGameProperties). On "startMatch" and "endMatch" the label of the queue
/// shows the state of the match; while it is not running it shows how many players are seated.
/// </summary>
public class MultiPlayerGameScript : Artifact
{
    // Properties sent to the Java artifact as the third init argument: {"seats": N}.
    [Serializable]
    public class MultiPlayerGameProperties
    {
        public int seats;
    }

    [Tooltip("Seats of the table; at Play they are set to the number of use sockets of the QueueSocket.")]
    public MultiPlayerGameProperties multiPlayerGameProperties = new MultiPlayerGameProperties { seats = 2 };

    private QueueSocket queue;
    // Whether a match is running.
    private bool playing;

    // Takes the seats from the use sockets before Artifact.Awake writes the properties for the .jcm file.
    protected override void Awake()
    {
        artifactType = string.IsNullOrEmpty(ArtifactType) ? ArcadeArtifactTypes.MultiPlayerGame : ArtifactType;
        queue = GetComponentInChildren<QueueSocket>();
        if (queue != null && queue.useSockets.Length > 0)
            multiPlayerGameProperties.seats = queue.useSockets.Length;
        base.Awake();
    }

    // Actions of the Java artifact: startMatch and endMatch. queueChanged is handled by Artifact (QueueSocket); the
    // label is updated after every action.
    protected override void HandleTriggeredEvent(ArtifactMessage message)
    {
        base.HandleTriggeredEvent(message);
        switch (message.AgentEvent)
        {
            case "startMatch":
                playing = true;
                Debug.Log($"[{name}] Match started");
                break;
            case "endMatch":
                playing = false;
                Debug.Log($"[{name}] Match ended");
                break;
            case "queueChanged":
                break;
            default:
                Debug.LogWarning($"Unknown agent event: {message.AgentEvent}");
                break;
        }
        UpdateMatchStatus();
    }

    // "Match in progress", or "Waiting for players (taken/seats)" while some seats are taken and some free. With
    // all the seats taken and no match, the match is about to start or has just ended (the seats are freed right
    // after endMatch): nothing is shown.
    private void UpdateMatchStatus()
    {
        if (queue == null) return;

        if (playing)
            queue.SetArtifactStatus("Match in progress");
        else if (queue.TakenSeats > 0 && queue.TakenSeats < queue.SeatCount)
            queue.SetArtifactStatus($"Waiting for players ({queue.TakenSeats}/{queue.SeatCount})");
        else
            queue.SetArtifactStatus("");
    }
}
