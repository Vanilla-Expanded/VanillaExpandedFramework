using Verse;
using Waylith.Injection;


namespace VEF.AnimalBehaviours
{
    public static class InjectedFields
    {
        extension(Pawn p)
        {
            [InjectedField]
            public bool draftableAnimal
            {
                get => throw new System.InvalidOperationException("not injected");
                set => throw new System.InvalidOperationException("not injected");
            }
        }
    }
}