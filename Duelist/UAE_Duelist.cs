using Assets.Code;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Duelist
{
    public class UAE_Duelist : UAE
    {
        public List<Rt_Duel> duels = new List<Rt_Duel>();

        public UAE_Duelist(Location loc, Society sg)
            : base(loc, sg)
        {
            if (loc.settlement is Set_ElvenCity)
            {
                person.species = map.species_elf;
            }
            else if (loc.settlement is Set_DwarvenCity)
            {
                person.species = map.species_dwarf;
            }
            else
            {
                person.species = map.species_human;
            }

            person.stat_might = 4;
            person.stat_lore = 1;
            person.stat_intrigue = 4;
            person.stat_command = 1;
            person.isMale = true;
            person.age = 21;
            person.hasSoul = true;
            person.gold = 0;
            person.embedIntoSociety();

            corrupted = true;
        }

        public override bool definesName()
        {
            return true;
        }

        public override string getName()
        {
            if (person.overrideName != null && person.overrideName.Length != 0)
            {
                return person.overrideName;
            }

            return "Duelist " + person.firstName;
        }

        public override bool isCommandable()
        {
            return corrupted;
        }

        public override bool hasStartingTraits()
        {
            return true;
        }

        public override List<Trait> getStartingTraits()
        {
            return new List<Trait>
            { 
                new T_Famous(),
                //new T_HonourableDuel(),
                new T_Champion()
            };
        }

        public override Sprite getPortraitBackground()
        {
            return map.world.iconStore.standardBack;
        }

        public override Sprite getPortraitForeground()
        {
            if (person.species == map.species_elf)
            {
                if (ModCore.opt_oldBrightPortraits)
                {
                    return EventManager.getImg("Duelist.duelist_oldbright_elf.png");
                }

                if (ModCore.opt_oldPortraits)
                {
                    return EventManager.getImg("Duelist.duelist_old_elf.png");
                }

                return EventManager.getImg("Duelist.duelist_elf.png");
            }

            if (person.species == map.species_dwarf)
            {
                if (ModCore.opt_oldBrightPortraits)
                {
                    return EventManager.getImg("Duelist.duelist_oldbright_dwarf.png");
                }

                if (ModCore.opt_oldPortraits)
                {
                    return EventManager.getImg("Duelist.duelist_old_dwarf.png");
                }

                return EventManager.getImg("Duelist.duelist_dwarf.png");
            }

            if (ModCore.opt_oldBrightPortraits)
            {
                return EventManager.getImg("Duelist.duelist_oldbright_human.png");
            }

            if (ModCore.opt_oldPortraits)
            {
                return EventManager.getImg("Duelist.duelist_old_human.png");
            }

            return EventManager.getImg("Duelist.duelist_human.png");
        }

        public virtual void repopulateDuels()
        {
            if (duels == null)
            {
                duels = new List<Rt_Duel>();
            }

            if (isDead || !location.units.Contains(this))
            {
                duels.Clear();
                if(ModCore.Get().tryGetDualistsAtLocation(location, out List<UAE_Duelist> duelists) && duelists.Remove(this) && duelists.Count == 0)
                {
                    ModCore.Get().duelistsByLocation.Remove(location);
                }
                return;
            }

            HashSet<UA> validTargets = new HashSet<UA>();
            foreach (Unit otherU in location.units)
            {
                if (!(otherU is UA otherUa) || otherU is UAEN || otherU.isDead || otherU == this || (otherU.isCommandable() && isCommandable()))
                {
                    continue;
                }

                Rt_Duel duel = (Rt_Duel)rituals.FirstOrDefault(rt => rt is Rt_Duel cd && cd.target == otherU);
                if (duel == null)
                {
                    duel = new Rt_Duel(location, otherUa);
                    rituals.Add(duel);
                    duels.Add(duel);
                }

                validTargets.Add(otherUa);
            }

            for (int j = duels.Count - 1; j >= 0; j--)
            {
                Rt_Duel duel = duels[j];
                if (!validTargets.Contains(duel.target))
                {
                    rituals.Remove(duel);
                    duels.RemoveAt(j);
                }
            }
        }
    }
}
