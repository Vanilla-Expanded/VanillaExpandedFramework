using Verse;
using Waylith.Injection;

namespace VEF.Monsters
{
    public static class InjectedFields
    {
        extension(Thing thing)
        {
            [InjectedField]
            public CompMonsterWithAttributes MonsterAttributes
            {
                get => throw new System.InvalidOperationException("not injected");
                set => throw new System.InvalidOperationException("not injected");
            }
        }
    }
}