using Assets.Code;
using System.Collections.Generic;
using System.Linq;

namespace Duelist
{
    /* LEGACY CLASS
     * This class is maintained solely to maintain save compatibility with earlier versions.
     * Broad portions of it's functionality have been replaced with cleanup logic.
     */
    public class T_Champion : Trait
    {
        public Person person = null;

        public List<Rt_ChampionDuel> duels;

        public override string getName()
        {
            return "Grand Champion";
        }

        public override string getDesc()
        {
            return "As a renowned champion, you may stand in for others in combat. When in the same location as a hero who is on their way to attack another agent, you may choose to act as the champion for their target. This lowers their target's profile and menace (not below minimum). Whether the target appreciates your actions, is another matter entirely.";
        }

        public override void onAcquire(Person person)
        {
            this.person = person;
            duels = new List<Rt_ChampionDuel>();

            //ModCore.Get().champions.Add(this);

            populateDuels();
        }

        public override void onMove(Location current, Location dest)
        {
            populateDuels(dest);
        }

        public override void turnTick(Person p)
        {
            populateDuels();
        }

        public Location getLocation()
        {
            if (person == null || person.unit == null)
            {
                return null;
            }
            return person.unit.location;
        }

        public void populateDuels(Location loc = null)
        {
            if (person == null || person.unit == null)
            {
                return;
            }

            // Cleanup logic.
            if (ModCore.Get().champions != null)
            {
                ModCore.Get().champions.Remove(this);
            }

            for (int i = person.unit.rituals.Count - 1; i >= 0; i--)
            {
                if (person.unit.rituals[i] is Rt_ChampionDuel)
                {
                    person.unit.rituals.RemoveAt(i);
                }
            }

            if (!(person.unit is UAE_Duelist dualist))
            {
                return;
            }

            // TO-DO: Fire "Replace Depreciated Trait" event here.



            /* LEGACY CODE
            if (loc == null)
            {
                loc = person.unit.location;
            }

            HashSet<UA> validTargets = new HashSet<UA>();
            foreach (Unit u in loc.units)
            {
                if (!(u is UA ua) || u is UAEN || ua.isDead || u == person.unit || (person.unit.isCommandable() && u.isCommandable()))
                {
                    continue;
                }

                if ((ua.task is Task_AttackUnit att && att.target is UA) || (ua.task is Task_AttackUnitWithEscort attEscort && attEscort.target is UA))
                {
                    Rt_ChampionDuel duel = (Rt_ChampionDuel)person.unit.rituals.FirstOrDefault(rt => rt is Rt_ChampionDuel cd && cd.target == u);
                    if (duel == null)
                    {
                        duel = new Rt_ChampionDuel(person.unit.location, ua);
                        person.unit.rituals.Add(duel);
                        duels.Add(duel);
                    }

                    validTargets.Add(ua);
                }
            }

            for (int i = duels.Count - 1; i >= 0; i--)
            {
                Rt_ChampionDuel duel = duels[i];
                if (!validTargets.Contains(duel.target))
                {
                    person.unit.rituals.Remove(duel);
                    duels.RemoveAt(i);
                }
            }
            */
        }
    }
}
