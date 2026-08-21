namespace CoffeeTown.Core
{
    public enum WorkItemKind
    {
        WholeBeans,
        GroundCoffee,
        LoadedPortafilter,
        TampedPortafilter,
        EspressoShot,
        HotCupWithEspresso,
        HotAmericano,
        Served
    }

    public enum StationId
    {
        Grinder,
        Portafilter,
        Tamper,
        EspressoMachine,
        HotCupShelf,
        HotWaterDispenser,
        ServeCounter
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

        public static WorkItemState NewOrder => new WorkItemState(WorkItemKind.WholeBeans, 1f, 0);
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
