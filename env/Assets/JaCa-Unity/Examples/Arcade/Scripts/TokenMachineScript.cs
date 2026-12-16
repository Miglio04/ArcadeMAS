using JaCa_Unity.Examples.Arcade.Scripts;
using UnityEngine;
using TMPro;

/// <summary>
/// Unity body of the token machine (Java TokenMachineArtifact). It shows the tokens and their price
/// on TokensScreen and PriceScreen, reading the "tokens" parameter of the actions sent by JaCaMo.
/// </summary>
public class TokenMachineScript : Artifact
{
    private TextMeshProUGUI tokenScreenText;
    private TextMeshProUGUI priceScreenText;

    protected override void Awake()
    {
        artifactType = string.IsNullOrEmpty(ArtifactType) ? ArcadeArtifactTypes.TokenMachine : ArtifactType;
        base.Awake();
    }

    // Actions of the Java artifact: pay, increment, decrement and clear. queueChanged is handled by Artifact
    // (QueueSocket).
    protected override void HandleTriggeredEvent(ArtifactMessage message)
    {
        base.HandleTriggeredEvent(message);
        switch (message.AgentEvent)
        {
            case "queueChanged":
                break;
            case "pay":
                HandlePayAction();
                break;
            case "incrementTokens":
                HandleIncrementTokens();
                break;
            case "decrementTokens":
                HandleDecrementTokens();
                break;
            case "clearTokenMachine":
                HandleClearTokenMachine();
                break;
            default:
                Debug.LogWarning($"Unknown agent event: {message.AgentEvent}");
                break;
        }
    }

    // The payment has no visual effect yet.
    private void HandlePayAction()
    {
        Debug.Log($"[{gameObject.name}] Pay action triggered");
    }

    // Tokens changed: the screens show the new value.
    private void HandleIncrementTokens()
    {
        Debug.Log($"[{gameObject.name}] Increment tokens triggered");
        UpdateTokenMachineDisplayFromMessage();
    }

    // Tokens changed: the screens show the new value.
    private void HandleDecrementTokens()
    {
        Debug.Log($"[{gameObject.name}] Decrement tokens triggered");
        UpdateTokenMachineDisplayFromMessage();
    }

    // Machine cleared: 0 tokens.
    private void HandleClearTokenMachine()
    {
        Debug.Log($"[{gameObject.name}] Clear token machine triggered");
        SetTokenMachineDisplay(0);
    }

    // Updates the screens with the "tokens" parameter of the last message.
    private void UpdateTokenMachineDisplayFromMessage()
    {
        if (TryReadMessageParam<int>("tokens", out var tokens))
        {
            SetTokenMachineDisplay(tokens);
        }
        else
        {
            Debug.LogWarning($"[{gameObject.name}] Token count missing or invalid in artifact message.");
        }
    }

    // Writes the tokens and their price (2 per token).
    private void SetTokenMachineDisplay(int tokens)
    {
        EnsureTokenMachineTextReferences();

        if (tokenScreenText != null)
        {
            tokenScreenText.text = $"Tokens: {tokens}";
        }

        if (priceScreenText != null)
        {
            priceScreenText.text = $"Price: {(tokens * 2)}";
        }
    }

    // Finds the two texts again when missing or destroyed (Unity's == null, not ??=).
    private void EnsureTokenMachineTextReferences()
    {
        if (tokenScreenText == null)
        {
            tokenScreenText = FindDeepChildComponent<TextMeshProUGUI>("TokensScreen");
        }

        if (priceScreenText == null)
        {
            priceScreenText = FindDeepChildComponent<TextMeshProUGUI>("PriceScreen");
        }
    }
}
