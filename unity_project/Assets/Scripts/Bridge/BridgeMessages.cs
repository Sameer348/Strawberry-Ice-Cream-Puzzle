// Wire format shared with Flutter. See docs/EVENT_PROTOCOL.md.
using System;

namespace IceCreamWorld.Bridge
{
    /// <summary>Incoming Flutter -> Unity command (flat; unused fields keep defaults).</summary>
    [Serializable]
    public class FlutterCommand
    {
        public int v;
        public int seq;
        public string @event;
        public string gameMode;
        public int level;
        public bool enabled;
        public string optionId;
        public string[] ownedItems;
    }

    [Serializable]
    internal class OptionDto
    {
        public string id;
        public string label;
        public string emoji;
    }

    [Serializable]
    internal class StepChangedEvent
    {
        public string @event = "stepChanged";
        public string eventId;
        public int stepIndex;
        public int totalSteps;
        public string prompt;
        public OptionDto[] options;
    }

    [Serializable]
    internal class SimpleEvent
    {
        public string @event;
        public string eventId;
    }

    [Serializable]
    internal class LevelCompletedEvent
    {
        public string @event = "levelCompleted";
        public string eventId;
        public string gameMode;
        public int level;
        public int stars;
    }

    [Serializable]
    internal class RecipeCompletedEvent
    {
        public string @event = "recipeCompleted";
        public string eventId;
        public string gameMode;
        public string recipeId;
    }

    [Serializable]
    internal class RewardUnlockedEvent
    {
        public string @event = "rewardUnlocked";
        public string eventId;
        public string rewardId;
    }

    [Serializable]
    internal class GameErrorEvent
    {
        public string @event = "gameError";
        public string eventId;
        public string message;
    }

    public static class GameModes
    {
        public const string StrawberryLab = "strawberry_lab";
        public const string ConeStudio = "cone_studio";
        public const string CupStudio = "cup_studio";
        public const string SundaeStudio = "sundae_studio";
        public const string PopsicleFactory = "popsicle_factory";
        public const string GelatoTruck = "gelato_truck";

        public static readonly string[] All =
        {
            StrawberryLab, ConeStudio, CupStudio, SundaeStudio, PopsicleFactory, GelatoTruck,
        };

        public static bool IsValid(string id) => Array.IndexOf(All, id) >= 0;
    }
}
