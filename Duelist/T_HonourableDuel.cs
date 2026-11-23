using Assets.Code;

namespace Duelist
{
    public class T_HonourableDuel : Trait
    {
        public T_HonourableDuel()
        {

        }

        public override string getName()
        {
            return "Honourable Duelist";
        }

        public override string getDesc()
        {
            return "Through a call to honour and a silver tongue, the duelist is able to convince would be asailants to settle their differences over a duel, rather than all out combat. All heroes that attack this agent will do so as a duel, rather than as ordinary combat. A duel is a unique form of combat where minions cannot take part, and which ends at the end of the round during which first blood was spilled.";
        }
    }
}
