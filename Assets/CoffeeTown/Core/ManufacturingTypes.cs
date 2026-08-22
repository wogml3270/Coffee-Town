namespace CoffeeTown.Core
{
    public enum WorkItemKind
    {
        GroundCoffee,
        EspressoShot,
        EmptyHotCup,
        HotCupWithEspresso,
        HotAmericano,
        Milk,
        SteamedMilk,
        CafeLatte,
        Ice,
        EmptyColdCup,
        LemonSyrup,
        GrapefruitSyrup,
        SparklingWater,
        ColdWater,
        ColdCupWithIce,
        IcedEspressoBase,
        LemonadeBase,
        GrapefruitAdeBase,
        IcedAmericano,
        IcedCafeLatte,
        GrapefruitAde,
        Lemonade,
        Served
    }

    public enum StationId
    {
        Grinder,
        EspressoMachine,
        HotCupShelf,
        HotWaterDispenser,
        MilkFridge,
        SteamWand,
        IceMaker,
        ColdCupShelf,
        LemonSyrupDispenser,
        GrapefruitSyrupDispenser,
        SparklingWaterDispenser,
        ColdWaterDispenser,
        ServeCounter
    }

    public enum MenuKind
    {
        HotAmericano,
        CafeLatte,
        Lemonade,
        IcedAmericano,
        IcedCafeLatte,
        GrapefruitAde
    }

    public readonly struct WorkItemState
    {
        public WorkItemKind Kind { get; }
        public float Quality { get; }
        public int Mistakes { get; }

        public WorkItemState(WorkItemKind kind, float quality, int mistakes)
        {
            Kind = kind;
            Quality = quality;
            Mistakes = mistakes;
        }

        public static WorkItemState NewOrder => new WorkItemState(WorkItemKind.GroundCoffee, 1f, 0);
    }

    public readonly struct StationResult
    {
        public bool IsAccepted { get; }
        public WorkItemState NextState { get; }
        public float DurationSeconds { get; }
        public string Message { get; }

        public StationResult(bool isAccepted, WorkItemState nextState, float durationSeconds, string message)
        {
            IsAccepted = isAccepted;
            NextState = nextState;
            DurationSeconds = durationSeconds;
            Message = message;
        }
    }
}
