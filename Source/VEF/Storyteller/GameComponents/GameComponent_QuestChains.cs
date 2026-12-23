using RimWorld;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace VEF.Storyteller
{
    public class GameComponent_QuestChains : GameComponent
    {
        public List<QuestInfo> quests = new List<QuestInfo>();
        public List<FutureQuestInfo> futureQuests = new List<FutureQuestInfo>();
        public static GameComponent_QuestChains Instance;

        private List<QuestScriptDef> questsInChains;
        public List<QuestScriptDef> QuestsInChains => questsInChains ??= DefDatabase<QuestScriptDef>.AllDefsListForReading.Where(x => x.GetModExtension<QuestChainExtension>() != null).ToList();

        public Dictionary<QuestChainDef, QuestChainState> questChainStates = new Dictionary<QuestChainDef, QuestChainState>();

        public GameComponent_QuestChains(Game game)
        {
            Instance = this;
        }

        public override void GameComponentTick()
        {
            base.GameComponentTick();
            if (Find.TickManager.TicksGame % 60 == 0)
            {
                for (int i = futureQuests.Count - 1; i >= 0; i--)
                {
                    FutureQuestInfo futureQuest = futureQuests[i];
                    if (futureQuest.TryFire())
                    {
                        futureQuests.RemoveAt(i);
                    }
                }
            }
        }

        public override void LoadedGame()
        {
            base.LoadedGame();
            EnsureAllQuestChainUniquePawns();
            TryScheduleQuests();
        }

        public override void StartedNewGame()
        {
            base.StartedNewGame();
            EnsureAllQuestChainUniquePawns();
            TryScheduleQuests();
        }

        private void EnsureAllQuestChainUniquePawns()
        {
            foreach (var questChainDef in DefDatabase<QuestChainDef>.AllDefs)
            {
                questChainDef.Worker.EnsureAllUniquePawnsCreated();
            }
        }

        public void TryScheduleQuests()
        {
            foreach (var questDef in QuestsInChains)
            {
                TryScheduleQuest(questDef);
            }
        }

		public override void ExposeData()
		{
			base.ExposeData();
			Scribe_Collections.Look(ref quests, "finishedQuests", LookMode.Deep);
			Scribe_Collections.Look(ref futureQuests, "futureQuests", LookMode.Deep);
			Scribe_Collections.Look(ref questChainStates, "questChainStates", LookMode.Def, LookMode.Deep);
			if (Scribe.mode == LoadSaveMode.PostLoadInit)
			{
				quests ??= new List<QuestInfo>();
				futureQuests ??= new List<FutureQuestInfo>();
				questChainStates ??= new Dictionary<QuestChainDef, QuestChainState>();
				var removed = futureQuests.RemoveAll(x => x.questDef is null);
				if (removed > 0)
				{
					Log.Warning($"[VEF] Removed {removed} future quests with null questDef, perhaps a mod with quest lines was removed.");
				}
			}
			Instance = this;
		}

        public QuestChainState GetStateFor(QuestChainDef def)
        {
            if (!questChainStates.TryGetValue(def, out var state))
            {
                state = new QuestChainState();
                questChainStates[def] = state;
            }
            return state;
        }

        public void QuestCompleted(Quest quest, QuestEndOutcome outcome)
        {
            var entry = quests.LastOrDefault(x => x.Quest == quest);
            if (entry != null)
            {
                entry.outcome = outcome;
                entry.tickCompleted = Find.TickManager.TicksGame;
            }

            if (outcome == QuestEndOutcome.Fail)
            {
                TryGrantAgainOnFailure(quest.root);
            }
            else if (outcome == QuestEndOutcome.Success)
            {
                TryGrantAgainOnSuccess(quest.root);
            }

            TryScheduleQuests();
        }

        public void QuestExpired(Quest quest)
        {
            var entry = quests.FirstOrDefault(x => x.Quest == quest);
            if (entry != null)
            {
                entry.tickExpired = Find.TickManager.TicksGame;
            }

            TryGrantAgainOnExpiry(quest.root);
            TryScheduleQuests();
        }

        public bool QuestIsCompletedAndSucceeded(QuestScriptDef quest)
        {
            return quests.Any(x => x.questDef == quest && x.outcome == QuestEndOutcome.Success);
        }

        public bool QuestIsCompletedAndFailed(QuestScriptDef quest)
        {
            return quests.Any(x => x.questDef == quest && x.outcome == QuestEndOutcome.Fail);
        }

        public bool TryScheduleQuest(QuestScriptDef quest)
        {
            var ext = quest.GetModExtension<QuestChainExtension>();
            if (ext.requiredResearch != null && !ext.requiredResearch.IsFinished)
            {
                return false;
            }
            if (futureQuests.Any(x => x.questDef == quest))
            {
                return false;
            }
            if (Find.QuestManager.QuestsListForReading.Any(x => x.root == quest && (x.State == QuestState.Ongoing || x.State == QuestState.NotYetAccepted)))
            {
                return false;
            }
            if (!ext.isRepeatable && quests.Any(x => x.questDef == quest))
            {
                return false;
            }

            if (ext.conditionEither != null && quests.Any(x => x.questDef == ext.conditionEither && x.tickAccepted > 0))
            {
                return false;
            }

            if (ext.conditionSucceedQuestsCount != null && ext.conditionSucceedQuestsCount.Count > 0)
            {
                foreach (var cond in ext.conditionSucceedQuestsCount)
                {
                    int successCount = quests.Count(x => x.questDef == cond.questDef && x.outcome == QuestEndOutcome.Success);
                    if (successCount < cond.count)
                        return false;
                }
            }

            if (ext.conditionSucceedQuests != null && ext.conditionSucceedQuests.NullOrEmpty() is false)
            {
                if (ext.conditionSucceedQuests.All(QuestIsCompletedAndSucceeded) is false)
                {
                    return false;
                }
                else
                {
                    ScheduleQuestInTicks(quest, ext.ticksSinceSucceed.RandomInRange);
                    return true;
                }
            }

            if (ext.conditionFailQuests != null && ext.conditionFailQuests.NullOrEmpty() is false)
            {
                if (ext.conditionFailQuests.All(QuestIsCompletedAndFailed) is false)
                {
                    return false;
                }
                else
                {
                    ScheduleQuestInTicks(quest, ext.ticksSinceFail.RandomInRange);
                    return true;
                }
            }

            int ticksFromMinDays = 0;
            if (ext.conditionMinDaysSinceStart.min > 0 && !quests.Any(x => x.questDef == quest))
            {
                var days = ext.conditionMinDaysSinceStart.RandomInRange - GenDate.DaysPassed;
                if (days > 0)
                {
                    ticksFromMinDays = (int)(days * GenDate.TicksPerDay);
                    ScheduleQuestInTicks(quest, ticksFromMinDays);
                    return true;
                }
            }

            if (ext.isRepeatable && ext.mtbDaysRepeat > 0)
            {
                ScheduleQuestMTB(quest, ext.mtbDaysRepeat);
                return true;
            }

            if (ext.delayTicksAfterTriggering.HasValue)
            {
                ScheduleQuestInTicks(quest, ext.delayTicksAfterTriggering.Value.RandomInRange);
            }
            else
            {
                if (quest.CanCreateQuest())
                {
                    quest.CreateQuest();
                }
                else
                {
                    ScheduleQuestInTicks(quest, GenDate.TicksPerDay);
                }
            }
            return true;
        }

        public bool TryGrantAgainOnFailure(QuestScriptDef quest)
        {
            var extension = quest.GetModExtension<QuestChainExtension>();
            if (!extension.grantAgainOnFailure)
            {
                return false;
            }
            ScheduleQuestInTicks(quest, (int)(GenDate.TicksPerDay * extension.daysUntilGrantAgainOnFailure.RandomInRange));
            return true;
        }

        public bool TryGrantAgainOnSuccess(QuestScriptDef quest)
        {
            var extension = quest.GetModExtension<QuestChainExtension>();
            if (!extension.grantAgainOnSuccess)
            {
                return false;
            }
            ScheduleQuestInTicks(quest, (int)(GenDate.TicksPerDay * extension.daysUntilGrantAgainOnSuccess.RandomInRange));
            return true;
        }

        public bool TryGrantAgainOnExpiry(QuestScriptDef quest)
        {
            var extension = quest.GetModExtension<QuestChainExtension>();
            if (!extension.grantAgainOnExpiry)
            {
                return false;
            }
            ScheduleQuestInTicks(quest, (int)(GenDate.TicksPerDay * extension.daysUntilGrantAgainOnExpiry.RandomInRange));
            return true;
        }

        public void ScheduleQuestInTicks(QuestScriptDef quest, int ticksInFuture)
        {
            futureQuests.Add(new FutureQuestInfo
            {
                questDef = quest,
                tickToFire = Find.TickManager.TicksGame + ticksInFuture
            });
        }

        public void ScheduleQuestMTB(QuestScriptDef quest, float mtbDays)
        {
            futureQuests.Add(new FutureQuestInfo
            {
                questDef = quest,
                mtbDays = mtbDays,
            });
        }
    }
}
