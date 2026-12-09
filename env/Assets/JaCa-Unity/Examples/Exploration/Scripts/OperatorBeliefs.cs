using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
/// <summary>
/// Initial beliefs of the operator of the exploration example: none of its own.
/// </summary>
public class OperatorBeliefs : AgentBeliefs
{
    // No beliefs.
    public override string GetBeliefsAsLiterals()
    {
        return "";
    }
}