using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace script.core.model
{
    [System.Serializable]
    /// <summary>
    /// Initial beliefs of a shopper: shopping list and budget, set in the Inspector.
    /// </summary>
    public class ShopperBeliefs : AgentBeliefs
    {
        public List<ItemToBuy> itemsToBuy;
        public float budget;

        // Constructor to initialize the properties
        public ShopperBeliefs(List<ItemToBuy> itemsToBuy, float budget)
        {
            ItemsToBuy = itemsToBuy;
            Budget = budget;
        }

        // Default constructor
        public ShopperBeliefs()
        {
            ItemsToBuy = new List<ItemToBuy>();
            Budget = 0.0f;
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
        public List<ItemToBuy> ItemsToBuy
        {
            get { return itemsToBuy; }
            set { itemsToBuy = value; }
        }

        // Beliefs as literals for the .jcm file: budget, shoppingList (if any), then those of the base class.
        public override string GetBeliefsAsLiterals()
        {
            StringBuilder beliefs = new StringBuilder();
            // Add the budget belief
            beliefs.Append($"budget({Budget})");

            if (itemsToBuy != null && itemsToBuy.Count != 0)
            {
                string temp = "[" + string.Join(", ", itemsToBuy.Select(item => item.GetItemAsLiteral())) + "]";
                beliefs.Append($", shoppingList({temp})");
            }

            beliefs.Append(base.GetBeliefsAsLiterals());        

            return beliefs.ToString();
        }
    }
}