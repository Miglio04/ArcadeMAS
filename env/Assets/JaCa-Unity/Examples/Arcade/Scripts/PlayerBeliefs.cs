using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace script.core.model
{
    [System.Serializable]
    /// <summary>
    /// Initial beliefs of an arcade player: budget, tokens and token price, set in the Inspector.
    /// </summary>
    public class PlayerBeliefs : AgentBeliefs
    {
        public float budget;
        public float tokens;
        public float tokenPrice;

        // Player with a budget and no tokens.
        public PlayerBeliefs(float budget, float tokenPrice)
        {
            Tokens = 0.0f;
            Budget = budget;
            TokenPrice = tokenPrice;
        }

        // No budget, no tokens, token price 2.
        public PlayerBeliefs()
        {
            Budget = 0.0f;
            Tokens = 0.0f;
            TokenPrice = 2.0f;
        }

        public float Budget
        {
            get
            {
                return budget;
            }
            set
            {
                budget = value;
            }
        }

        public float Tokens
        {
            get
            {
                return tokens;
            }
            set
            {
                tokens = value;
            }
        }

        public float TokenPrice
        {
            get
            {
                return tokenPrice;
            }
            set
            {
                tokenPrice = value;
            }
        }

        // budget(B), tokens(T), token_price(P), then the beliefs of the base class.
        public override string GetBeliefsAsLiterals()
        {
            StringBuilder beliefs = new StringBuilder();
            beliefs.Append($"budget({Budget})");
            beliefs.Append($", tokens({Tokens})");
            beliefs.Append($", token_price({TokenPrice})");

            beliefs.Append(base.GetBeliefsAsLiterals());        

            return beliefs.ToString();
        }
    }
}