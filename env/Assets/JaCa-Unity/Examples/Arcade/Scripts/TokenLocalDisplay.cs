using UnityEngine;
using TMPro;

/// <summary>
/// Local token counter shown on a TextMeshPro text, updated by UI or XR events without going through JaCaMo.
/// </summary>
public class TokenLocalDisplay : MonoBehaviour
{
    [Header("UI Reference")]
    public TextMeshProUGUI displayTesto;

    [Header("Settings")]
    [SerializeField] private int multiplier = 1;
    [SerializeField] private string text = "Tokens: ";

    private int currentTokens = 0;

    // Shows the starting value.
    void Start()
    {
        UpdateScreen();
    }

    // Adds multiplier tokens.
    public void IncrementLocal()
    {
        currentTokens += multiplier;
        UpdateScreen();
    }

    // Removes multiplier tokens.
    public void DecrementLocal()
    {
        if (currentTokens >= multiplier)
        {
            currentTokens -= multiplier;
        }
        else
        {
            currentTokens = 0;
        }
        UpdateScreen();
    }

    // Back to 0 tokens.
    public void ResetLocal()
    {
        currentTokens = 0;
        UpdateScreen();
    }

    // Writes text + tokens on the display.
    private void UpdateScreen()
    {
        if (displayTesto != null)
        {
            displayTesto.text = text + currentTokens.ToString();
        }
    }
}
