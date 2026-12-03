using UnityEngine;

[System.Serializable]
/// <summary>
/// Big Five personality of an agent, set in the Inspector (0 = low, 1 = high). Validate adjusts the traits by
/// their known correlations and shows them on the face through AvatarFACS.
/// </summary>
public class PersonalityProfile
{
    [Header("Big Five Traits (0 = Low, 1 = High)")]
    [Range(0f, 1f)] public float Neuroticism;
    [Range(0f, 1f)] public float Extraversion;
    [Range(0f, 1f)] public float Conscientiousness;
    [Range(0f, 1f)] public float Agreeableness;
    [Range(0f, 1f)] public float Openness;

    [Header("Avatar Animation Controller")]
    public AvatarFACS avatarFACS;

   
    // Validates and adjusts trait values based on soft correlations found in meta-analytic data.
    public void Validate()
    {
        ApplySoftCorrelations();
        ClampValues();
        UpdateAvatarExpressions();
    }

    // Applies soft correlation adjustments between traits without enforcing deterministic coupling.
    private void ApplySoftCorrelations()
    {
        //Strong negative correlation
        //Conscientiousness ↔ Neuroticism (ρ ≈ -0.43)
        // If C is very high and N is very high, slightly reduce N
        // And if N is very high and C is very high, slightly reduce C
        LowerNegativelyCorrelatedValues(ref Conscientiousness, ref Neuroticism);

        // Strong positive correlation
        // Openness ↔ Extraversion (ρ ≈ +0.43)
        // If E is very high, slightly raise O 
        // And if O is very high, slightly raise E
        RaisePositivelyCorrelatedValues(ref Extraversion, ref Openness);

        // Conscientiousness ↔ Agreeableness (ρ ≈ +0.43)
        // If C is very high, slightly raise A 
        // And if A is very high, slightly raise C 
        RaisePositivelyCorrelatedValues(ref Conscientiousness, ref Agreeableness);

    }

    // If both traits are above 0.7, lowers each one a little.
    private void LowerNegativelyCorrelatedValues(ref float value1, ref float value2)
    {
        if (value1 > 0.7f && value2 > 0.7f)
        {
            value2 -= 0.10f * (value1 - 0.7f);
        }

        if (value2 > 0.7f && value1 > 0.7f)
        {
            value1 -= 0.10f * (value2 - 0.7f);
        }
    }

    // A trait above 0.7 raises the other one a little.
    private void RaisePositivelyCorrelatedValues(ref float value1, ref float value2)
    {
        if (value1 > 0.7f && value2 < 1.0f)
        {
            value2 += 0.08f * (value1 - 0.7f);
        }
        if (value2 > 0.7f && value1 < 1.0f)
        {
            value1 += 0.08f * (value2 - 0.7f);
        }
    }

    // Ensures all trait values remain within the [0, 1] range.
    private void ClampValues()
    {
        Neuroticism = Mathf.Clamp01(Neuroticism);
        Extraversion = Mathf.Clamp01(Extraversion);
        Conscientiousness = Mathf.Clamp01(Conscientiousness);
        Agreeableness = Mathf.Clamp01(Agreeableness);
        Openness = Mathf.Clamp01(Openness);
    }

    // Updates avatar facial expressions based on dominant personality traits.
    private void UpdateAvatarExpressions()
    {
        if (avatarFACS == null) return;

        // Emotional tone / activation
        if (Extraversion >= 0.6f)
            avatarFACS.SetExtraversion();
        else if (Neuroticism >= 0.6f)
            avatarFACS.SetNeuroticism();

        // Social orientation
        if (Agreeableness >= 0.6f)
            avatarFACS.SetAgreeableness();

        // Self-regulation
        if (Conscientiousness >= 0.6f)
            avatarFACS.SetConscientiousness();

        // Cognitive openness
        if (Openness >= 0.6f)
            avatarFACS.SetHighOpenness();
        else
            avatarFACS.SetLowOpenness();
    }

    // Resets all traits to neutral defaults (midpoint = 0.5).
    public void DefaultValues()
    {
        Neuroticism = 0.5f;
        Extraversion = 0.5f;
        Conscientiousness = 0.5f;
        Agreeableness = 0.5f;
        Openness = 0.5f;
    }
}
