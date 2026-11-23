using Assets.Code;
using CommunityLib;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Duelist
{
    public class Ch_ChallengeToDuel : Challenge
    {
        public UA target;

        public Ch_ChallengeToDuel(Location loc, UA target)
            : base (loc)
        {
            this.target = target;
        }

        public override string getName()
        {
            return "Duel " + target.getName();
        }

        public override string getDesc()
        {
            return $"Declare a challenge to a duel against {target.getName()}, and wait for them to arrive. They will immediately drop what they are doing and rush over to meet the challenge. If your agent abandons this challenge while they are on their way, they will assume that you have fled the duel. A duel is a unique form of combat where minions cannot take part, and which ends at the end of the round during which first blood was spilled.";
        }

        public override string getRestriction()
        {
            return "Can only be performed by A DUalist. Requires > 0 % Infiltration. Target hero must not currently be in, or on their way to, battle.";
        }

        public override string getCastFlavour()
        {
            return "A noble house approached. A fine white glove thrown to the ground. An insult exchanged. A challenge decreed.";
        }

        public override Sprite getSprite()
        {
            return target.getPortraitForeground();
        }

        public override double getProfile()
        {
            return map.param.ch_poisonhero_aiProfile;
        }

        public override double getMenace()
        {
            return map.param.ch_poisonhero_aiMenace;
        }

        public override Challenge.challengeStat getChallengeType()
        {
            return Challenge.challengeStat.OTHER;
        }

        public override bool valid()
        {
            return !target.isDead && target.location.units.Contains(target) && !target.isCommandable() && !(target.task is Task_AttackUnitWithEscort) && target != target.map.awarenessManager.chosenOne && location.settlement is SettlementHuman && (!location.settlement.subs.Any(sub => sub.canBeInfiltrated()) || location.settlement.infiltration > 0.0) && (target.engagedBy == null || target.engagedBy.engaging != target) && (target.engaging == null || target.engaging.engagedBy != target);
        }

        public override bool validFor(UA ua)
        {
            return ua is UAE_Duelist && Pathfinding.getPathTo(target.location, ua.location, target) != null && (!(target.task is Task_AttackUnit) || (target.task is Task_AttendDuel duel && duel.target == ua));
        }

        public override int isGoodTernary()
        {
            return -1;
        }

        public override double getProgressPerTurnInner(UA unit, List<ReasonMsg> msgs)
        {
            msgs?.Add(new ReasonMsg("Base", 1.0));
            return 1.0;
        }

        public override void onBegin(Unit unit)
        {
            Task_AttendDuel duel = new Task_AttendDuel(target, unit);
            target.task = duel;
            target.task.turnTick(target);
            msgString = target.getName() + " is on their way to duel " + unit.getName() + ". If" + unit.getName() + "  stos awaiting their arrival, they will condider them to have fled the duel, causing menace gain and " + target.getName() + " may gain a disliking towards them.";

            unit.addProfile(map.param.ua_profileFromAttacking * 2 / 3);
            unit.addMenace(map.param.ua_menaceFromAttacking / 3);
        }

        public override void turnTick(UA ua)
        {
            if (!(target.task is Task_AttendDuel duel))
            {
                cancel(ua);
            }
        }

        public void cancel(UA ua, string reason = null)
        {
            if (ua == null)
            {
                return;
            }

            if (reason == null)
            {
                reason = $"{target.getName()} is no longer able to attend the duel.";
            }

            ua.task = null;
            map.addMessage($"Task Cancelled: {reason}", 1.0, false);
        }

        public override void complete(UA u)
        {
            return;
        }

        public override bool isIndefinite()
        {
            return true;
        }

        public override double getComplexity()
        {
            return 1;
        }

        public override int getCompletionProfile()
        {
            return map.param.ua_profileFromAttacking * 2 / 3;
        }

        public override int getCompletionMenace()
        {
            return map.param.ua_menaceFromAttacking / 3;
        }

        public override int[] buildPositiveTags()
        {
            return new int[]
                {
                    Tags.CRUEL,
                    Tags.MIGHT
                };
        }

        public override int[] buildNegativeTags()
        {
            if (target?.person != null)
            {
                return new int[]
                {
                    Tags.COOPERATION,
                    target.personID + 10000
                };
            }

            return new int[]
            {
                Tags.COOPERATION
            };
        }
    }
}
