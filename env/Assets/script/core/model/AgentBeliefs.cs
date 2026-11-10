using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public abstract class AgentBeliefs
{

    public List<string> friends = new List<string>();
    
    public List<string> neutrals = new List<string>();


    public List<string> Friends
    {
        get
        {
            return friends;
        }
    }
    
    public List<string> Neutrals
    {
        get
        {
            return neutrals;
        }
    }

    [Header("Personality")]
    public PersonalityProfile personalityProfile = new PersonalityProfile();
    

    // Method to generate beliefs as string to fill .jcm file
    public virtual string GetBeliefsAsLiterals()
    {
        StringBuilder beliefs = new StringBuilder();
        personalityProfile.Validate();
        if (friends != null && friends.Count != 0)
        {
            string temp = "[" + string.Join(", ", friends.Select(item => item.ToString())) + "]";
            beliefs.Append($", friends({temp})");
        }
        else
        {
            beliefs.Append($", friends([])");
        }

        if (neutrals != null && neutrals.Count != 0)
        {
            string temp = "[" + string.Join(", ", neutrals.Select(item => item.ToString())) + "]";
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