using System;
using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using JaCa_Unity.Core.Types;

/// <summary>
/// Facial expressions of the avatar, built from FACS action units (AU) on the blend shapes of the face mesh:
/// one expression per emotion (Set, from the "emotion" of the agent) and one per Big Five trait (from
/// PersonalityProfile). Each expression starts from the neutral face.
/// </summary>
public class AvatarFACS : MonoBehaviour
{
    public SkinnedMeshRenderer faceMesh;    // face renderer with the blend shapes
    private Dictionary<string, int> blendShapeIndices = new Dictionary<string, int>();  // blend shape name -> index

    // Expression of each emotion.
    private Dictionary<string, Action> _emotionActions;

    // Maps each emotion to its expression.
    void Awake()
    {
        _emotionActions = new Dictionary<string, Action>(StringComparer.OrdinalIgnoreCase)
        {
            { BaseEmotionTypes.Happiness, SetHappiness },
            { BaseEmotionTypes.Sadness, SetSadness },
            { BaseEmotionTypes.Surprise, SetSurprise },
            { BaseEmotionTypes.Anger, SetAnger },
            { BaseEmotionTypes.Disgust, SetDisgust },
            { BaseEmotionTypes.Fear, SetFear },
            { BaseEmotionTypes.Neutrality, SetNeutral }
        };
    }
    
    // Reads the blend shapes and starts with the neutral face.
    void Start()
    {
        CacheBlendShapeIndices();
        SetNeutral();
    }

    // Index of each blend shape by name.
    void CacheBlendShapeIndices()
    {
        int count = faceMesh.sharedMesh.blendShapeCount;
        for (int i = 0; i < count; i++)
        {
            string name = faceMesh.sharedMesh.GetBlendShapeName(i);
            blendShapeIndices[name] = i;
        }
    }

    // Sets the weight of one blend shape (a warning if the mesh does not have it).
    void SetBlendShape(string name, float value)
    {
        if (blendShapeIndices.TryGetValue(name, out int index))
        {
            faceMesh.SetBlendShapeWeight(index, value);
        }
        else
        {
            Debug.LogWarning($"Blendshape '{name}' not found!");
        }
    }

    // Neutral face: every blend shape to 0.
    public void SetNeutral()
    {
        foreach (var kvp in blendShapeIndices)
            faceMesh.SetBlendShapeWeight(kvp.Value, 0f);
    }
    
    // Action units of the Big Five traits.
    public void SetNeuroticism()
    {
        SetNeutral();
        SetBlendShape("browDownLeft", 30f); // AU4
        SetBlendShape("browDownRight", 30f);
        SetBlendShape("browOuterUpLeft", 40f); // AU2
        SetBlendShape("browOuterUpRight", 40f);
        SetBlendShape("mouthStretchLeft", 50f); // AU20
        SetBlendShape("mouthStretchRight", 50f);
        Debug.Log($"The agent {transform.parent.name} is neurotic");
    }

    public void SetExtraversion()
    {
        SetNeutral();
        SetBlendShape("cheekSquintLeft", 30f); // AU6
        SetBlendShape("cheekSquintRight", 30f);
        SetBlendShape("mouthSmile", 40f); // AU12
        SetBlendShape("mouthFunnel", 10f); // AU25
        Debug.Log($"The agent {transform.parent.name} is extroverted");
    }

    public void SetConscientiousness()
    {
        SetNeutral();
        SetBlendShape("browDownLeft", 30f); // AU4
        SetBlendShape("browDownRight", 30f);
        SetBlendShape("mouthFrownLeft", 40f); // AU15
        SetBlendShape("mouthFrownRight", 40f);
        SetBlendShape("cheekSquintLeft", 80f); // AU11
        SetBlendShape("cheekSquintRight", 80f);
        SetBlendShape("mouthDimpleLeft", 50f);
        SetBlendShape("mouthDimpleRight", 50f);
        Debug.Log($"The agent {transform.parent.name} is conscientious");
    }

    public void SetAgreeableness()
    {
        SetNeutral();
        SetBlendShape("cheekSquintLeft", 30f); // AU6
        SetBlendShape("cheekSquintRight", 30f);
        SetBlendShape("jawOpen", 5f); // AU25
        SetBlendShape("mouthSmileLeft", 20f); // AU12
        SetBlendShape("mouthSmileRight", 20f);

        // Wink
        StartCoroutine(WinkOnce("eyeBlinkRight", 1f, 0.25f, 0.5f));
    }

    // Coroutine: closes one eye, holds it and opens it again.
    private IEnumerator WinkOnce(string blendShapeName, float amount, float closeDuration, float holdTime)
    {
        float t = 0f;
        while (t < closeDuration)
        {
            t += Time.deltaTime;
            float a = Mathf.Lerp(0f, amount, t / closeDuration);
            SetBlendShape(blendShapeName, a);
            yield return null;
        }

        yield return new WaitForSeconds(holdTime);

        t = 0f;
        while (t < closeDuration)
        {
            t += Time.deltaTime;
            float a = Mathf.Lerp(amount, 0f, t / closeDuration);
            SetBlendShape(blendShapeName, a);
            yield return null;
        }

        SetBlendShape(blendShapeName, 0f);
    }

    public void SetHighOpenness()
    {
        SetNeutral();
        SetBlendShape("noseSneerLeft", 40f); // AU9
        SetBlendShape("noseSneerRight", 40f);
        SetBlendShape("eyeWideLeft", 40f); // AU5
        SetBlendShape("eyeWideRight", 40f);
        SetBlendShape("jawOpen", 20f); // AU26
    }

    public void SetLowOpenness()
    {
        SetNeutral();
        SetBlendShape("eyeLookUpLeft", 50f);
        SetBlendShape("eyeLookUpRight", 50f);
        SetBlendShape("eyeLookInRight", 50f); 
        SetBlendShape("eyeLookOutLeft", 100f);
        SetBlendShape("mouthClose", 10f);
    }
    
    
    // Action units of the emotions.
    public void SetHappiness()
    {
        SetNeutral();
        SetBlendShape("mouthSmile", 40f); //AU12
        SetBlendShape("cheekSquintLeft", 50f); //AU6
        SetBlendShape("cheekSquintRight", 50f);
        SetBlendShape("mouthOpen", 10f); //for a more realistic smile
        Debug.Log($"The agent {transform.parent.name} is happy");
    }

    public void SetSadness()
    {
        SetNeutral();
        SetBlendShape("browInnerUp", 30f); //AU1
        SetBlendShape("browDownLeft", 30f); //AU4
        SetBlendShape("browDownRight", 30f);
        SetBlendShape("mouthShrugLower", 70f); //AU15
        SetBlendShape("mouthFrownLeft", 40f); //for a more realistic frown smile
        SetBlendShape("mouthFrownRight", 40f);
    }

    public void SetSurprise()
    {
        SetNeutral();
        SetBlendShape("browInnerUp", 40f); //AU1
        SetBlendShape("browOuterUpLeft", 30f); //AU2
        SetBlendShape("browOuterUpRight", 30f);
        SetBlendShape("eyeWideLeft", 20f); //AU5
        SetBlendShape("eyeWideRight", 20f); 
        SetBlendShape("jawOpen", 50f); //A26
    }

    public void SetFear()
    {
        SetNeutral();
        SetBlendShape("browInnerUp", 30f); //AU1
        SetBlendShape("browOuterUpLeft", 30f); //AU2
        SetBlendShape("browOuterUpRight", 30f);
        SetBlendShape("eyeWideLeft", 40f); //AU5
        SetBlendShape("eyeWideRight", 40f);
        SetBlendShape("eyeSquintLeft", 30f); //AU7
        SetBlendShape("eyeSquintRight", 30f);         
        SetBlendShape("mouthStretchLeft", 70f); //AU20
        SetBlendShape("mouthStretchRight", 70f);
        SetBlendShape("jawOpen", 20f); //A26
    }

    public void SetAnger() {
        
        SetNeutral();
        SetBlendShape("browDownLeft", 30f); //AU4
        SetBlendShape("browDownRight", 30f);
        SetBlendShape("eyeWideLeft", 20f); //AU2
        SetBlendShape("eyeWideRight", 20f);
        SetBlendShape("eyeSquintLeft", 30f); //AU7
        SetBlendShape("eyeSquintRight", 30f);
        SetBlendShape("mouthShrugLower", 70f); //for more realistic tightened lips
    }

    public void SetDisgust() {
        
        SetNeutral();
        SetBlendShape("noseSneerLeft", 50f); //AU9
        SetBlendShape("noseSneerRight", 50f);
        SetBlendShape("mouthUpperUpLeft", 40f); //AU10
        SetBlendShape("mouthUpperUpRight", 40f);
        SetBlendShape("eyeSquintLeft", 20f); //to squint the eyes
        SetBlendShape("eyeSquintRight", 20f);
        SetBlendShape("browDownLeft", 10f); //for lowerer eyebrows
        SetBlendShape("browDownRight", 10f);
    }

    // Expression of the emotion with this name (case ignored); neutral if the emotion is unknown.
    public void Set(string emotion)
    {
        if (string.IsNullOrEmpty(emotion) || !_emotionActions.TryGetValue(emotion, out Action action) || action == null)
        {
            SetNeutral();
            Debug.LogWarning($"[AvatarFACS] Emotion {emotion} not found, setting neutral");
            return;
        }
        action.Invoke();
        Debug.Log($"[AvatarFACS] The agent {transform.parent.name} is experiencing {emotion}");
    }
    
    // Add a new emotion to base ones at Start
    protected void RegisterEmotion(string emotionName, Action action)
    {
        if (_emotionActions.ContainsKey(emotionName))
            Debug.LogWarning($"Emotion '{emotionName}' is being overridden.");
        _emotionActions[emotionName] = action;
    }
}
