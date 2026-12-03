using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

/// <summary>
/// Initial beliefs of an agent, written by Unity in the .jcm file: friends, neutral agents and personality.
/// Each agent type extends it with its own beliefs (PlayerBeliefs, ShopperBeliefs, OperatorBeliefs) and goes
/// on the avatar as a component.
/// </summary>
public abstract class AgentBeliefs : MonoBehaviour
{
    // Friends and neutral agents chosen in the Inspector; Awake indexes them by name.
    public List<GameObject> FriendList = new List<GameObject>();
    public List<GameObject> NeutralList = new List<GameObject>();
    

    public Dictionary<string, GameObject> friends = new Dictionary<string, GameObject>();
    
    public Dictionary<string, GameObject> neutrals = new Dictionary<string, GameObject>();
    
    public Dictionary<string, GameObject> Friends
    {
        get
        {
            return friends;
        }
    }
    
    public Dictionary<string, GameObject> Neutrals
    {
        get
        {
            return neutrals;
        }
    }

    [Header("Personality")]
    public PersonalityProfile personalityProfile = new PersonalityProfile();


    // Fills friends and neutrals from the lists of the Inspector.
    void Awake()
    {
        foreach (GameObject friend in FriendList)
        {
            Friends.Add(friend.name, friend);
        }

        foreach (GameObject neutral in NeutralList)
        {
            Neutrals.Add(neutral.name, neutral);
        }
    }
    
    // Beliefs for the .jcm file, each one preceded by a comma: friends([...]), neutrals([...]) and
    // personality([...]) with the five traits from 0 to 100. Subclasses add their own beliefs.
    public virtual string GetBeliefsAsLiterals()
    {
        StringBuilder beliefs = new StringBuilder();
        personalityProfile.Validate();
        if (friends != null && friends.Count != 0)
        {
            string temp = "[" + string.Join(", ", friends.Keys) + "]";
            beliefs.Append($", friends({temp})");
        }
        else
        {
            beliefs.Append($", friends([])");
        }

        if (neutrals != null && neutrals.Count != 0)
        {
            string temp = "[" + string.Join(", ", neutrals.Keys) + "]";
            beliefs.Append($", neutrals({temp})");
        }
        else
        {
            beliefs.Append($", neutrals([])");
        }

        beliefs.Append($", personality([" +
                       $"neuroticism({(int)(personalityProfile.Neuroticism * 100)}), " + 
                       $"extraversion({(int)(personalityProfile.Extraversion * 100)}), " +
                       $"conscientiousness({(int)(personalityProfile.Conscientiousness * 100)}), " +
                       $"agreeableness({(int)(personalityProfile.Agreeableness * 100)}), " +
                       $"openness({(int)(personalityProfile.Openness * 100)})" +
                       "])");

        return beliefs.ToString();
    }

}